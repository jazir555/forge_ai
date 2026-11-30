# Forge — Architecture

Forge is a SolidWorks add-in (net48 C#, COM interop, WebView2 panel) that takes a plain-English CAD intent and executes it as verified SolidWorks actions. The codebase is split into six modules with strict boundaries, so each layer can be reasoned about, tested, and replaced independently.

## Module boundaries

| Module | Owns | Never does |
|---|---|---|
| `shared/Forge.Cad` | canonical CAD interfaces (`ICadAdapter`, op contracts), host/capability types | SolidWorks- or provider-specific code |
| `shared/Forge.Providers` | `IProviderClient` adapters, key storage (DPAPI) | knows about SolidWorks |
| `solidworks/*.cs` (flat) + `Harness/`, `AgentTools/`, `Cad/`, `prompts/`, `Properties/` | one static handler class per capability (exposing `IsIntent`/`Run`, routed via `ForgeCommands` + the `Harness.Dispatch` chain), `SwAddin`/COM registration, intent pipeline, telemetry, WebView2 panel host | static state, direct `SldWorks` refs in handlers (use the adapter); async-over-sync deadlocks |
| `installer/` | WiX v4 MSI (`Product.wxs`), build/sign scripts | ships binaries (harvest output is gitignored) |
| `inventor/` | Inventor adapter #2 scaffold: `InventorAddin`, `InventorPanel`, stub `Cad/` ops, shared `panel.html` via WebView2 | claims shipped Inventor capability (all ops are `Pending` until ported) |
| `onshape/` | TypeScript adapter #3 scaffold: BYOK REST client, mass-props adapter, `panel/bridge.ts` postMessage shim | claims token auth/idempotency (origin-check only) or ships in the MSI |
| `winget/`, `lib/` | winget manifest, vendored SolidWorks interop DLLs for CI | runtime user data or generated output |
| `docs/` | this architecture, build/install/gotcha notes | code (no behavior lives here) |

Shared sources are compiled into `Forge.SolidWorks.csproj` via `..\shared\**\*.cs`, not referenced DLLs — a second regasm/manifest add-in (Inventor) can't rely on a sibling assembly resolving.

The dependency direction runs downward: panel host → handlers → CAD adapter/`Providers`, with the intent pipeline coordinating. `Providers` never touches SolidWorks; the adapter never reasons about intent; `Telemetry` is opt-in and its uploader is never even instantiated when consent is `off`.

## Intent pipeline

Every user intent flows through one pipeline: **parse** (turn the raw request into a structured action + targets), **resolve** (match the action to a handler via the route table, choosing the LLM, keyless regex, or local path), **confirm-or-ask** (if the intent is ambiguous or the handler needs a choice, ask rather than guess), **execute** (run the handler against the model), and **verify** (re-measure the result with an independent check that is separate from the code that performed the mutation — the same truth the GroundTruth regression suite uses). Any failure at any stage surfaces as an honest message and a fallback, never as a fabricated action.

## Handler catalog

The catalog holds **~260 static handler classes**, each a single self-contained class exposing `IsIntent`/`Run` and routed via `ForgeCommands` + the `Harness.Dispatch` chain — one per atomic CAD capability (fastener mating, explode, isolate, material, resize, simplify, dimension edits, pattern operations, and many more). Adding a capability means adding one handler class, one route-table row, and one test; the rest of the pipeline is untouched.

## GroundTruth doctrine

Every mutation Forge makes is independently re-measured before it is reported as done: the verification never reuses the code path that performed the edit, and the expected result is derived by a separate `GroundTruth.*` pass from the raw model state — never from Forge's own claims. If the independent measurement does not match the claim, Forge fails closed: it says so, rolls back or leaves the model untouched, and never presents an unverified change as a success.
