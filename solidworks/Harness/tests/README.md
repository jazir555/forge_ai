# Harness behavioral-equivalence fixtures (UNRUNNED)

Fixtures for the SolidWorks in-process test harness (`solidworks/Harness/Harness.cs`,
triggered by the `ForgePanel` poll timer in `solidworks/ForgePanel.cs`).
They are **committed but unrunned**: no SolidWorks box has executed them, so nothing
below claims any fixture passes.

## What the harness actually does

1. You drop a file named exactly `request.json` into `%TEMP%\forge-harness\`
   (fixed name — `ForgePanel.cs:397`; the timer claims it by moving it to
   `request.running.<guid>.json`, runs it, deletes the claim).
2. `Harness.RunFromRequest` (`Harness.cs:96`) validates, then branches on the
   request shape:
   - `inspect` object present → open + report failure state only (`Harness.cs:154`).
   - `recipe` object present → `RecipeExecutor.Execute` (`Harness.cs:252`).
   - `createIntent` string present → from-scratch create handler (`Harness.cs:281`).
   - otherwise → open `assemblyPath`, GT baseline `run0`, run handler (`run1`),
     harvest failures, re-run handler (`run2`), screenshot, close without saving.
3. Result JSON is written to the `resultPath` given **inside** the request
   (atomic write via temp+move — `Harness.cs:2412`). A `result.json.trace.log`
   sibling records stage timings (`Harness.cs:488`).

## How `FailureMode` proves / disproves equivalence

`FailureMode` (`Harness.cs:693-706`) is computed **in-process and is NOT written
into the result JSON**. It returns `null` when the run looks clean, otherwise one of:

| return | meaning (`Harness.cs`) |
|---|---|
| `null` | clean — no failure recorded |
| `no_result` | handler returned null (`Harness.cs:695`) |
| `handler_error` | `run1Result.Error` non-empty (`Harness.cs:696-697`) |
| `rebuild_errors` | `rebuildErrors` rose run0→run1 and > 0 (`Harness.cs:698-699`) |
| `over_defined` | `overDefined[Components]` rose run0→run1 and > 0 (`Harness.cs:700-702`) |
| `not_verified` | `run1Result.Verified == false` (`Harness.cs:703-705`) |

A non-null return triggers `ForgeData.LogFailure` into the local failure corpus
(`Harness.cs:602-616`); a null return records nothing. So:

- **Disproof** = a new failure-corpus entry for the run (or `Error`/`exception`
  fields set in the result JSON itself).
- **Equivalence (provisional)** = `ok:true`, no `Error`, no new corpus entry,
  PLUS the per-fixture GT-delta criterion in its `EXPECTEDRESULTS.md`
  (e.g. run2 GT deep-equals run1 GT — a comparison the harness does *not* do
  itself; you diff the two sub-objects in the result JSON).

`Verified` (capital V) is a handler-result field the harness reads
(`Harness.cs:610`); `verified` (lowercase) is what create-handlers report
(`Harness.cs:419-424`). Recipe runs report `Verified` via `RecipeResult`
(`solidworks/RecipeModels.cs:52`: `Built && RebuildClean && NativeTree && DimsMatch`).

## Running a fixture (on a SolidWorks box only — do NOT run here)

0. Prerequisites: Windows + SolidWorks, repo built, add-in registered.

   ```powershell
   # build (SolidWorks CLOSED — the DLL is locked while SW runs)
   dotnet build solidworks/Forge.SolidWorks.csproj -c Release -p:Platform=x64
   # register (elevated prompt) — docs/BUILD.md
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe /codebase "<repo>\solidworks\bin\x64\Release\Forge.SolidWorks.dll"
   ```

1. Enable the harness **before starting SolidWorks** (the check reads the
   process environment — `Harness.cs:54-64`, `ForgePanel.cs:140`):

   ```powershell
   setx FORGE_HARNESS "1"
   # then start SolidWorks, Tools -> Add-Ins -> tick Forge
   ```

   Anything else (`0`, unset, other strings) = harness disabled; every request
   then yields `{"ok":false,"error":"harness disabled"}` (`Harness.cs:105`).

2. Stage files under the harness dir (ALL of `assemblyPath`, `resultPath`,
   `screenshotPath`, `outDir`, `inspect.assemblyPath` must be under
   `%TEMP%\forge-harness\` or the request is rejected — `Harness.cs:128-140`):

   ```powershell
   $T = Join-Path $env:TEMP "forge-harness"
   New-Item -ItemType Directory -Force $T | Out-Null
   # expand the __FORGE_TEMP__ token in the fixture to your $env:TEMP:
   (Get-Content <fixture>.json -Raw) -replace '__FORGE_TEMP__', $env:TEMP `
     | Set-Content "$T\request-src.json"   # keep the tokenized original intact
   # copy YOUR model into the harness dir and fix the assemblyPath line to match:
   Copy-Item "<your-model>.SLDASM" (Join-Path $T "models\")
   ```

3. Drop it as the exact watched filename and wait (10-minute run cap —
   `ForgePanel.cs:478`; stale `request.running.*.json` older than 30 min are
   reaped — `ForgePanel.cs:372`):

   ```powershell
   Copy-Item "$T\request-src.json" "$T\request.json"
   # poll timer ticks every 2s (ForgePanel.cs:123); result lands at <resultPath>
   ```

4. Read the result JSON at the fixture's `resultPath`, then judge it against
   that fixture's `*-EXPECTEDRESULTS.md`. Result JSONs land next to the
   request (e.g. `%TEMP%\forge-harness\req-01\result.json`); screenshots land
   next to `screenshotPath` as `<stem>-iso|front|top|right.bmp`
   (`Harness.cs:635-662`).

Constraints enforced before anything opens SolidWorks: request ≤ 64 KB
(`Harness.cs:111`, panel re-checks `ForgePanel.cs:402`), model file must exist
with `.sldprt`/`.sldasm`/`.slddrw` extension (`Harness.cs:42-52`).

## Fixtures

| file | mode | asserts |
|---|---|---|
| `request-01-single-intent-gt-delta.json` | single `handlerIntent` + full GT | GT delta run0→run1, clean `FailureMode` (no corpus entry) |
| `request-02-idempotency.json` | same intent, rerun on same doc | `run2GroundTruth` deep-equals `run1GroundTruth` |
| `request-03-recipe.json` | `recipe` execution | `Verified == true` (`Built && RebuildClean && NativeTree && DimsMatch`) |
| `request-04-inspect.json` | `inspect` baseline | `ok:true` + failure-state facts, no handler run |
| `request-05-statsonly.json` | `statsOnly` baseline | `ok:true` + `run0GroundTruth` only, no handler/screenshots |

Each has a sibling `*-EXPECTEDRESULTS.md` with its exact pass criterion.
`createIntent` and `chain`/`rehearse`/`useIntent` modes are intentionally NOT
covered — no fixture claims them; see `Harness.cs:281` (`createIntent`),
`Harness.cs:535-538` (`useIntent`/`statsOnly`/`rehearse`/`chain`).

Status: **UNRUNNED** — no result JSON exists for any fixture.
