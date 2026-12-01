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
