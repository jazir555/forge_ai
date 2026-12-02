# Convergence Wave Log

Tracks fix-verifier convergence waves toward a clean verifier run.
Prior wave history lives only in `docs/KILO-PARITY.md` § `Implemented this cycle`
(all items listed there verified in current source at time of writing).

## Wave entry schema

Each wave entry records:

| Field | Meaning |
|---|---|
| wave number | Sequential wave id (`wave-1`, `wave-2`, …) |
| date | UTC date of the wave (`YYYY-MM-DD`) |
| scope | Subsystems touched this wave (e.g. writers/reflection/queue-maps/telemetry) |
| findings count by severity | `critical / major / minor` counts from the verifier + manual review |
| fixes applied | Concrete fixes landed (symbol/file names, not line numbers) |
| verifier verdict | `ALL-CLEAR` or `OPEN` + residual finding list |
| regressions introduced | New failures caused by this wave's fixes (count + description) |
| open-carryover count | Unresolved items carried to the next wave (count + list) |

## Recurrence table (known recurring themes)

Seeded from recent waves. Update `last seen` / `hits` each wave a theme recurs.

| Theme | Description | Status at wave-1 | Last seen | Hits |
|---|---|---|---|---|
| persist-result ignored at call sites | Writer call sites drop/ignore persist results | `allowTool` / `toolPolicySet` / `renameHistory` / `denyTool` fixed this wave | wave-1 | 1 |
| atomic-write fallback gaps | `McpBuild` / `KeyStore` / `ForgeConfig` / `ForgeData` missing atomic-write fallback | Fixed across waves | wave-1 | 1 |
| queue-map leaks on delete/evict/reset | Queue maps leak entries on delete / evict / reset paths | Fixed this wave | wave-1 | 1 |
| telemetry TOCTOU / race windows | Telemetry time-of-check-time-of-use and race windows | Fixed across waves | wave-1 | 1 |
| reflection dispatch staleness | Reflection dispatch tables go stale after catalog changes | Fixed this wave | wave-1 | 1 |
| docs-vs-code label drift | Doc labels drift from code symbols (known instance: telemetry label) | Fixed — panel label/footnote match docs, verified wave-1 | wave-1 | 1 |
| fix-agent overclaim on scan caps | Fix agent claimed capped scan; blind validation proved in-memory scans uncapped | Fixed — 200-session guards added to both in-memory scans | wave-2 | 1 |

## Waves

### wave-1 — 2026-11-30

- **Scope:** writers / reflection / queue-maps / telemetry.
- **Findings by severity:** critical 0 / major 3 / minor 0 — 3 residual
  persist-result call sites caught by the verifier after agents claimed done.
- **Fixes applied:** manual fix of the 3 residual persist-result call sites
  (`allowTool` / `toolPolicySet` / `renameHistory` / `denyTool` family);
  queue-map delete/evict/reset leak fixes; reflection dispatch staleness fix;
  telemetry TOCTOU/race fixes; atomic-write fallback gaps
  (`McpBuild` / `KeyStore` / `ForgeConfig` / `ForgeData`) closed across waves.
- **Verifier verdict:** ALL-CLEAR after manual fix.
- **Regressions introduced:** 0.
- **Open carryover (2):**
  1. Ledger source refs still UNPINNED.
  2. No committed harness fixtures.

### wave-2 — 2026-11-30

- **Scope:** process infrastructure — parity ledger, blind validation,
  regression gate, convergence tracking; plus blind-validation finding fix.
- **Findings by severity:** critical 0 / major 0 / minor 1 — blind validator
  caught a fix-agent overclaim (`QueueSidForItem` in-memory scans uncapped
  while the fix claimed capped scans).
- **Fixes applied:** 200-session scan guards on both in-memory scans
  (`scanGuard1` / `scanGuard2`); `WAVE-LOG.md` label-drift row corrected to
  fixed; ledger `docs/PARITY-LEDGER.json` created (80 rows, all `claimed`,
  all source refs `UNPINNED`, zero executable evidence); `tools/regression-gate.ps1`
  created (9 gates: 6 builds + panel syntax + hash sweep + tsc).
- **Verifier verdict:** ALL-CLEAR — ledger JSON independently re-parsed and
  field-checked (80 rows, unique ids); regression gate re-run independently:
  9/9 PASS after the scan-guard fix.
- **Regressions introduced:** 0.
- **Open carryover (3):**
  1. Ledger source refs still UNPINNED (no Kilo repo vendored).
  2. No committed harness fixtures — behavioural equivalence still unproven.
  3. Zero ledger rows `behaviourally-verified`; per-row evidence not yet linked.

### wave-3 — 2026-11-30

- **Scope:** blind re-validation (writers + reflection/telemetry), ledger
  evidence linking, harness fixtures; assumed all prior claims incomplete.
- **Findings by severity:** critical 0 / major 0 / minor 1 — blind validator
  proved `SweepTmpOrphans` (`ForgePanel.cs`) unbounded while sibling sweeps
  (`McpBuild`, `KeyStore`) are capped; everything else re-proven PASS from
  source (all writers via helper, all call sites honor persist bools,
  4/4 `GetMethod` sites pinned, scan guards present, telemetry gates hold).
- **Fixes applied:** 200-scan/100-delete caps in `SweepTmpOrphans`;
  evidence strings on all 80 ledger rows (79 gate-grounded + dated,
  1 explicit no-coverage); `solidworks/Harness/tests/` fixtures (5 request
  JSONs + EXPECTEDRESULTS + README, schema-checked against `Harness.cs`
  parsing lines, declared unrunned).
- **Verifier verdict:** ALL-CLEAR — ledger re-parsed (80 rows, all `claimed`,
  0 pinned, 0 `behaviourally-verified`); fixture JSONs re-parsed (5/5);
  `GetMethod` re-grepped (4 hits, all pinned); regression gate re-run: 9/9.
- **Regressions introduced:** 0.
- **Open carryover (3):**
  1. Ledger source refs still UNPINNED (no Kilo repo vendored).
  2. Fixtures unrunned — no SolidWorks execution yet; zero rows
     `behaviourally-verified`.
  3. `delta-scheduled-goals-cron` row has no executable coverage at all.

### wave-4 — 2026-11-30

- **Scope:** Kilo upstream clone + source-ref pinning; first live SolidWorks
  harness runs; ledger promotion on recorded evidence.
- **Findings by severity:** critical 0 / major 0 / minor 2 —
  (a) first SW instance never loaded Forge (stale pre-registration process
  conflicted; clean restart loads the add-in — mechanism itself proven);
  (b) run-08 compound refusal rationale misstates the top-face shorter side
  as 8 mm on a 100×60 top (fail-closed direction is correct, measurement or
  message is suspect — fix queued, not yet dispatched).
- **Fixes applied:** cloned `Kilo-Org/kilocode` to
  `C:\Users\mmeadow\Documents\kilo-upstream` @ `286c1cc`
  (full SHA `286c1cc5963b8c36c1888c6145d5b07bfbb04375`); all 69 pinnable
  ledger rows verified file+anchor against the clone and merged
  (`kilo@286c1cc:<path#anchor>`, 0 UNPINNED remain, 11 honest
  NO-COUNTERPART); archived 5 result JSONs to
  `solidworks/Harness/tests/runs/`; request-03 marked RUNNED/PASS;
  appended 4 Forge-only CAD rows as `behaviourally-verified`.
- **Verifier verdict:** ALL-CLEAR on process — pin map re-verified 69/69
  file+anchor, 0 bad; ledger re-parsed (84 rows: 80 claimed, 4 verified);
  no source edits since the last 9/9 gate, so no rebuild needed. CAD
  behavior itself is proven by the runs, not by compilation.
- **Recorded behavioral evidence (SolidWorks 2026 SP5.2, live harness):**
  plate 50×50×10 verified 25000 mm³ exact; sphere d=20 verified 4188.79 mm³
  (= 4/3·π·10³); compound plate+boss fully verified (secondary +71 mm³);
  recipe fixture-03 all five flags true with exact 100×50×10 bbox.
- **Regressions introduced:** 0.
- **Open carryover (3):**
  1. Fixtures 01/02/04/05 still unrunned (need an existing model file;
     03 runned PASS).
  2. Run-08 refusal size rationale needs a fix wave (suspect 8 mm claim).
  3. `delta-scheduled-goals-cron` row still has no executable coverage.

### wave-5 — 2026-11-30

- **Scope:** full-parity push on already-ported features — gap analysis of
  all 80 claimed rows vs `kilo@286c1cc`, then panel/host/ledger fix waves.
- **Findings by severity:** critical 0 / major 0 / minor 2 —
  (a) wave-5a implementer left the provider-switch approve resync at
  null→true while the fresh-load default went null→false (caught by blind
  validator, fixed same wave); (b) run-08 compound refusal rationale
  confirmed as a gauge face-pick bug (side face tying top on max-normal
  won; message quoted wrong shorter side).
- **Fixes applied:** 10 panel parity fixes (IME guard, stop-morph hasInput
  gate, history dedup/10k/selection guard, find wholeWord+regex live,
  slash hints + `:skill` disambiguation, mention request-id stale guard,
  per-sid draft persist/restore, notification dedup + focused suppression,
  context-pill reserved/hot/skeleton, Esc truth table, approve-master
  default false incl. provider-switch resync); 6 host parity fixes
  (ApproveMaster default false, compaction tail 0 = disabled end-to-end,
  /continue reverted/pending guards, subagent default depth 1 with
  ceilings, compound gauge area tie-break + quoted dims, approval drain
  on master flip + work-style); 21 ledger/docs rows corrected
  (re-scopes, Close marks, NO-COUNTERPART ref fixes, subset docs).
- **Verifier verdict:** ALL-CLEAR — two independent blind validators
  re-proved all 16 fixes from source (17/17 PASS incl. node --check and a
  temp-output 0/0 build); full regression gate re-run on real bins: 9/9;
  gauge fix proven LIVE (run-10: same 20 mm-boss intent refused in run-08
  now secondary created+verified, +3142 mm³).
- **Regressions introduced:** 0.
- **Behavioral deltas vs Kilo now closed:** IME commit, stop-morph gating,
  history semantics, find parity, slash disambiguation, mention staleness,
  draft persistence, attention dedup, pill segments, Esc ordering,
  approval default/drain, compaction tail-0, continue guards, depth
  default, compound gauge.
- **Open carryover (3):**
  1. Panel wave-5a fixes are source-proven + gate-proven, not yet
     UI-observed in a live panel session (statuses stay `claimed`).
  2. Fixtures 01/02/04/05 still unrunned (need a model file).
  3. `delta-scheduled-goals-cron` row still has no executable coverage.

### wave-6 — 2026-11-30

- **Scope:** regression protection — re-prove waves 1-5 still hold;
  cross-wave conflict hunt; live-run fixtures 01/04/05 on the
  recipe-built part.
- **Findings by severity:** critical 0 / major 0 / minor 2, both caught by
  the wave-6b sweep (not by the original validators):
  (a) REGRESSION — panel tail clamps (`tt<1→1` at 4 sites) made the
  wave-5 host tail-0 unreachable from UI; fixed same wave (all four to
  `tt<0→0`, input already `min=0`);
  (b) approve-toggle markup shipped `checked`, flashing ON before JS
  applied the false default — shipped unchecked.
  Wave-6a sweep: waves 1-4 fully green, no drift.
- **Fixes applied:** 4 tail-clamp sites admit 0; `apprtgl` markup unchecked;
  real-bin rebuild + gate 9/9 (a mid-wave 8/9 hash-sweep FAIL correctly
  fired while SW was running on stale bins — process working as designed).
- **Live behavioral runs (SW 2026, recipe part harness-fixture-block):**
  statsOnly baseline PASS (run0 vol 50000, faces 6, cyl 0, no forge boss);
  inspect PASS (openErrors 0, part, 19 features, 1 solid, not sheetmetal);
  single-intent `add a boss` PASS (vol +1130.97 = π·6²·10, faces 6→8,
  cyl 0→1, forge boss true, run2 identical + AlreadyDone, verified both
  runs, 4 screenshots). Honesty note: a dimensioned boss phrasing was
  stolen by the GetFeatureInfo reader — bare `add a boss` used instead.
- **Verifier verdict:** ALL-CLEAR — sweeps 100% PASS mod the two fixed
  minors; gate 9/9 on real bins; three new result JSONs archived;
  fixture 01/04/05 EXPECTEDRESULTS marked RUNNED/PASS with observed
  numbers.
- **Regressions introduced:** 0 (one pre-existing panel-vs-host
  regression found and fixed).
- **Open carryover (3):**
  1. Fixture 02 (idempotency) still unrunned — needs a dedicated run2
     comparison run (run-2 equality data already exists inside the
     fixture-01 result, but the fixture-02 file itself unrunned).
  2. Panel wave-5a/6 fixes still `claimed` (no UI-observed session).
  3. `delta-scheduled-goals-cron` row still has no executable coverage.

### wave-7 — 2026-12-01

- **Scope:** SolidWorks low-memory warnings — 26 open docs / 1.77 GB after
  recipe + create runs (fresh instance: 592 MB).
- **Root cause:** harness leak — recipe branch never closed nested part
  docs, component-load docs, or the assembly doc; createIntent branch
  left its created (unsaved) doc open. Jail rule kept user docs safe
  throughout (only `%TEMP%\forge-harness` paths are ever closed).
- **Fixes applied (`solidworks/Harness/Harness.cs` only):** pre-run
  title snapshot + post-run sweep closing only new jail-path docs
  (recipe branch, in `finally`); createIntent branch saves the fresh doc
  beside the result (`created-<ticks>.SLDPRT`, `savedPath`) then closes;
  `res["docsClosed"]` / `res["openDocs"]` reported on both paths.
  Live debugging caught a second bug in the fix itself: `CloseDoc` used
  the pre-`SaveAs` title (unsaved docs are titled e.g. `Part1`), so the
  close silently missed — title is now re-fetched after save.
- **Verifier verdict:** ALL-CLEAR — temp build 0/0, gate 9/9 on real
  bins; live: recipe rerun `Verified=true`, `docsClosed=0, openDocs=0`;
  create rerun `verified=true`, `savedPath` set, `openDocs=0`, no doc
  window left open.
- **Regressions introduced:** 0. Rehearse/keepOpen leave-open paths and
  the pre-existing clean-slate close-all untouched.
- **Immediate relief already applied:** pre-fix session restarted (26
  docs closed); user's crane assembly saved (`Save2` silent ok) before
  restart and reopenable from `Documents\Forge Assemblies\`.
- **Open carryover (3):** unchanged from wave-6 (fixture-02 file,
  panel UI-observed session, cron row).

### wave-11 — 2026-12-01

- **Scope:** finish all remaining — fixture-02, cron-row coverage,
  regression sweep waves 7-10, blind follow-ups.
- **Findings by severity:** critical 0 / major 0 / minor 2, both
  spec-side, both resolved by verification (not code):
  (a) sweep flagged create-path `docsClosed` missing — real asymmetry,
  fixed in code (`HarnessSaveAndCloseNew` now returns the closed count,
  both paths report; gate 9/9);
  (b) sweep flagged provider-switch approve resync as missing — looked
  in `ForgePanel.cs`, but the resync lives panel-side
  (`panel.html:5155` re-posts `master === "1"` on switch); verified
  present, no gap. `keepOpen` term has no code counterpart (report
  wording only) — noted, harmless.
- **Fixture-02 CLOSED:** `mate all the bolts` on a jail copy of the
  20-part crane (no bolts present): run1/run2 identical stable message,
  GT deep-equal, ok:true, 0 open errors, no failure-corpus entry.
  RUNNED/PASS with documented deviation (informational Error string vs
  null; flag false since nothing was ever assembled). First staging
  (bare part) correctly fail-closed — recorded in the fixture file.
- **Cron row CLOSED:** honest negative proof recorded in ledger
  evidence (zero slash/intent surface; `/goal` hits unknown-command
  path; free text falls through). Status stays `claimed`.
- **Sweep verdict:** waves 7-10 hold; no wave-7/10 change weakens any
  wave-1-6 guarantee; live union still 88+95 tools; disabled sets 5/27
  verified live again.
- **Regressions introduced:** 0.
- **Open carryover (2):**
  1. Panel wave-5a/6 fixes still `claimed` (needs a UI-observed
     session — the one thing no subagent can do headlessly).
  2. Panel MCP start/rescan click (user-side last mile, waves 8-10).

### wave-12 — 2026-12-01

- **Scope:** kill the no-doc dead-end — Forge is a full builder via MCP,
  not a selected-part-only editor.
- **Root cause:** `Generate` fell through to a hard
  "Open a part or assembly first" error whenever no model was open and
  the message wasn't a create-verb (`IsMcpCreate`). The MCP servers run
  their own COM sessions and need no open doc, so the gate was wrong.
- **Fix (`ForgePanel.Pipeline.cs`, `ForgePanel.cs`):** `TryRunMcpBuild`
  gained a `force` param (bypasses the create-verb gate); the no-doc
  fall-through now calls `TryRunMcpBuild(force:true)` — the MCP agent
  loop handles any free-form ask with nothing open. Honest fallback
  message (provider/MCP setup) only if the server can't start.
- **Verifier verdict:** temp build 0/0, gate 9/9 on real bins; the
  specific edit gates (material/simplify/batch/resize/isolate) keep
  their doc-required messages — only the general fall-through changed.
- **Regressions introduced:** 0.

### wave-13 — 2026-12-01

- **Scope:** send/stop morph 1:1 from Kilo — button must flip to ■ while
  generating, back to ➤ on stop.
- **Root cause:** `run()` called `setWorking(true)` (line 3556) BEFORE the
  textarea was cleared (line 3590). `setWorking` computes
  `hasInput = intent.value.trim()`; with the text still present,
  `stopping = working && !hasInput` was false, so the button stayed on
  send (greyed ➤) for the whole run. The wave-5a hasInput gate was
  correct; the ordering was the bug.
- **Fix (`panel.html` only):** re-call `setWorking(true)` immediately
  after the input clear in both `run()` and `beginContinuation()`, so the
  morph recomputes with empty input → red ■. Typing during a run still
  flips back to ➤ (queue), matching Kilo's `showStop = working && !hasInput`.
- **Verifier verdict:** node --check pass, gate 9/9 on real bins (hash
  sweep confirms all 6 panel copies synced).
- **Regressions introduced:** 0.

### wave-14 — 2026-12-01

- **Scope:** thinking block locked to the bottom 1:1 from Kilo —
  new text stays in the viewport, existing content pushed up.
- **Root cause:** the panel's follow used a 60px threshold and no
  self-scroll race guard, so (a) it unpinned too eagerly and (b) its
  own `scrollTop` writes could be misread as a user scroll, dropping
  follow mid-stream. Kilo's `createAutoScroll`
  (`packages/ui/src/hooks/create-auto-scroll.tsx`) is the reference.
- **Fix (`panel.html` only):** ported `createAutoScroll` 1:1 —
  10px threshold, `markAuto`/`isAuto` 1500ms/2px self-scroll guard,
  `overflowAnchor` left at browser default while following, wheel-up-only
  stop (nested `[data-scrollable]` opts out), and a pre-paint re-pin via
  MutationObserver (childList+characterData) so the bottom never
  "jumps up then catches up". `scroll(force)` and `pinned` kept as the
  public surface; force-on-working already wired via `scroll(true)`.
- **Verifier verdict:** node --check pass, gate 9/9 on real bins.
- **Regressions introduced:** 0.

### wave-8 — 2026-12-01

- **Scope:** wire `hjbaard/SolidWorks-MCP` into Forge (user-supplied URL).
- **Findings:** Forge was pre-wired for exactly this server —
  `McpBridge.DefaultServerConfig` is `uvx solidworks-mcp`
  (`McpBridge.cs:523-534`); no `mcp.json` existed, so Forge ran its
  implicit fallback. No code changes needed or made.
- **Actions:** cloned repo to `solidworks-mcp-upstream` @ `8fc4ecc`
  (2026-11-28, v0.21.0, source ref only — runtime uses PyPI);
  `uvx solidworks-mcp --selftest` against live SW 2026: **15/15 PASS**;
  stdio probe over the exact child-process path Forge uses:
  `initialize` ok, **88 tools listed** (parts, assemblies, mates,
  drawings, export, measure); wrote explicit
  `%APPDATA%\Forge\mcp.json` (`servers:[{name:solidworks,
  command:uvx, args:[solidworks-mcp], type:stdio, enabled,
  timeoutMs:300000}]`, schema-checked against `ParseServersObject`).
- **Verifier verdict:** ALL-CLEAR at every level reachable headlessly.
  Remaining last mile needs one click in the live session: Forge panel
  MCP section → start/rescan `solidworks` (expect 88 tools).
- **Regressions introduced:** 0.

### wave-9 — 2026-12-01

- **Scope:** integrate second server `HarrierPigeon/Solidworks-MCP-Server`.
- **Findings:** Python stdio server (run from source: `python server.py`,
  cwd = repo root; deps `mcp`/`pywin32`/`Pillow` all present in system
  Python 3.11). Named `solidworks-alt` to avoid colliding with the
  proven `solidworks` entry. Forge routes ordered failover with no
  namespacing — first enabled server whose `tools/list` succeeds wins
  the run — so `solidworks` (hjbaard, selftest 15/15) stays first,
  `solidworks-alt` is the fallback.
- **Proof (same stdio path Forge uses):** `tools/list` → **95 tools**
  (sketch-level ops, sweep/loft/boundary/draft/wrap, hole wizard,
  screenshots, configurations, batch); live `solidworks_list_documents`
  against running SW → 0 docs, no error (matches fresh session).
- **Config:** `%APPDATA%\Forge\mcp.json` now holds both servers,
  schema-checked (`name/command/args/cwd/type/enabled/timeoutMs` per
  `ParseServersObject`). Runtime uses the clone in place (absolute
  python path); repo cloned to `solidworks-mcp-hp-upstream`.
- **Remaining last mile (same as wave-8):** Forge panel MCP section →
  start/rescan; `solidworks` should list 88 tools, `solidworks-alt` 95.
- **Regressions introduced:** 0.

### wave-10 — 2026-12-01

- **Scope:** Forge-tailored dual-MCP toolkit — no duplicate tools, clear
  which-server-for-what, model knows how/why/what.
- **Key finding (shaped the design):** Forge's union path already merges
  both servers with qualified names (`ListAllToolsAsync`: `server_tool`;
  separator is `_`), and qualified calls route per-server — but the
  agent prompt only carried the single winner's server instructions, so
  the model never learned the other server; and `DisabledTools` was
  parsed/stored/displayed but never enforced.
- **Overlap map (independent mapper, verified):** 43 overlap functions,
  32 decided with reasons (`docs/MCP-TOOLMAP.json`), 11 TIEs kept
  enabled both sides (doc lifecycle, linear-pattern, faces/edges,
  interference). Disabled: 5 on `solidworks`, 27 on `solidworks-alt`;
  every disabled name re-verified live against current 88/95 tool lists.
  Fixed one mapper miss: routing doc used dotted names, but Forge
  qualifies with `_` — converted all to callable catalog names and
  re-verified every token resolves live.
- **Code (`McpBridge.cs`/`McpBuild.cs` only):** `DisabledTools` enforced
  at the `ListToolsOnAsync` choke point (union + winner + panel catalog)
  and fail-closed at call time with winner-hint errors; agent prompt
  now appends all-servers instructions (3000 cap) + Forge routing file
  `%APPDATA%\Forge\mcp-routing.md` (2000 cap, missing = silent empty)
  in both plan and agent-loop paths under existing hide flags.
- **Deployed (no rebuild needed for policy tweaks):** `mcp.json` carries
  both servers + disabled arrays; `mcp-routing.md` is the live routing
  doc (source of truth: `docs/MCP-ROUTING.md`, 91 lines).
- **Verifier verdict:** ALL-CLEAR — independent blind validator re-proved
  all 7 checks from source + live probes + temp 0/0 build; gate 9/9 on
  real bins. Resulting model-facing catalog: 151 unique tools
  (83 + 68) + resources, zero duplicates.
- **Regressions introduced:** 0. Last mile (unchanged): panel MCP
  start/rescan shows the filtered, qualified catalog.

### wave-15 — 2026-12-01/02

- **Scope:** OpenCode Zen free-quota failure — `Bearer public`
  completions rejected (`FreeUsageLimitError` + subscribe link).
  Examine how the installed OpenCode CLI (v2.3.2) authenticates so
  Forge can implement compatibility. No code changes this wave
  (examination only).
- **Findings:**
  1. `Bearer public` covers `GET /models` only (109 ids, verified).
     All completion paths with it fail: zen/v1 chat → 429,
     inference endpoint → 429, Forge runs → `FreeUsageLimitError`.
  2. Kilo has no counterpart: its keyless path is provider `kilo` +
     `anonymous` to the Kilo gateway, and it surfaces this same
     gateway error terminally (not retryable). Ledger row corrected.
  3. The CLI holds NO reusable credential: no `opencode` entry in
     `auth.json`, zero `account`/`control_account` rows, zero stored
     zen tokens. Free works with no login at all.
  4. The gateway therefore attests CLI origin, not user identity
     (`x-opencode-client` + CLI session headers in the binary; ticket
     mechanics deliberately NOT reverse-engineered).
  5. CLI free completions PROVEN live: `opencode run --model
     opencode/big-pickle --format json --archived` → `HI`, cost 0.
     Failure contract also clean: `type:error` JSON + exit 1
     (e.g. `provider.no-route` for a bad model).
  6. Probe litter cleaned (`session delete` on the first probe).
- **Compatibility design (for implementation): CLI-runner transport**
  for provider `opencode` when keyless — spawn
  `opencode run --model opencode/<id> --format json --archived
  [--session <forge-sid>] -- <prompt>`, parse newline JSON
  (`text` parts → answer, `step_finish` → totals, `type:error` →
  existing gateway-error mapping). Guardrails: require the CLI on
  PATH, cwd in the temp jail (never the repo), arg array (no shell
  interpolation), bounded timeout, `--archived` always, model-id
  mapping zen id ↔ `opencode/<id>`. Explicitly OUT: copying
  CLI-store material (none exists), extracting binary secrets,
  faking client headers over raw HTTPS, touching paid paths
  (`opencode-go`, per-slug keys). Deferred: `opencode serve` local
  v2 API (heavier lifecycle, same identity).
- **Ledger:** `keyless-public-provider` criteria/evidence rewritten
  to the proven facts (status stays `claimed` until the transport
  ships).
- **Regressions introduced:** 0 (no code touched).

### wave-16 — 2026-12-02

- **Scope:** implement the wave-15 CLI-runner transport for keyless
  `opencode` (approved). `Bearer public` completions stay rejected
  by the gateway; this routes around it through the installed CLI.
- **Implementation (`shared/Forge.Providers/` only):** new
  `OpenCodeCliClient : IProviderClient` + two additive 5-line
  `ProviderFactory` selection branches (`Resolve`,
  `ResolveFor`). Fires only for slug `opencode` + keyless marker
  (`public`/empty) + zen host; real keys keep HTTP, `opencode-go`
  and all other slugs untouched. Per call: fresh temp-jail workdir,
  argv-array exec of `opencode run --model opencode/<bare> --format
  json --archived` (exe preferred, cmd-shim fallback), `--session`
  only from caller id, CLI-version streaming deltas in arrival
  order, totals from `step_finish`, `type:error` verbatim into
  `ProviderException`, kill-on-cancel/timeout, bounded output.
- **Verification:** blind validator found 5 real gaps (workdir leak,
  nonzero-exit-with-text returned success, cancel window, cmd shim,
  unbounded line); implementer fixed all 5 in-file; confirm pass
  5/5 with file:line proof + temp 0/0; gate 9/9 on real bins.
  (Validator's item-6 "FAIL" was scope accounting, not a defect:
  the extra diffs are this session's own ledger/wave/run-path
  `public` edits, and the client file is new/untracked.)
- **Ledger:** `keyless-public-provider` evidence records the
  shipped transport; status stays `claimed` until a live
  panel run proves it end-to-end.
- **Regressions introduced:** 0.
- **Open carryover:** live panel-run proof with your OpenCode Zen
  selection (spends a sip of free quota) — report what the run
  says and the row flips to `behaviourally-verified` or we fix
  what it shows.
- **Follow-up fix (same day):** Forge sids are not CLI-shaped, so the
  pass-through `--session` was rejected by the CLI
  (`Expected a string starting with "ses"`). The client now drops
  any sid that is not `ses_`-prefixed at intake (archived one-shot
  instead); gate 9/9 re-verified.
