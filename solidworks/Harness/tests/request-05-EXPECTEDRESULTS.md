# EXPECTED RESULTS — request-05 (statsOnly baseline)

Fixture: `request-05-statsonly.json` — stat-extraction branch
(`Harness.cs:557-561`): opens the model, records the independent `run0`
baseline, runs NO handler, takes NO screenshots.

## Pass criterion (all must hold; every field is computed by the harness itself)

1. `ok == true`, `statsOnly == true`, neither `error` nor `exception` is set.
2. `run0GroundTruth` present (with `skipRebuild: true` — `Harness.cs:532` —
   the open-time rebuild two lines above already ran, so the first measure
   skips its redundant internal rebuild).
3. No `run1GroundTruth` / `run1Result` / `run2GroundTruth` / `screenshots` keys
   — the branch returns before dispatch and skips the screenshot block
   (`Harness.cs:560`, `631`).

Honesty note: `handlerIntent` is read (`Harness.cs:473`, defaults to
`"mate all the bolts"`) but never dispatched on this path — its value is
irrelevant here; it is included only to keep the request shape identical to
fixtures 01/02. `gtOnly` (a string array of GT block keys — `Harness.cs:525-526`,
e.g. `["redWave", "rebuildErrorList"]`) may be added to narrow the baseline on
heavy models; absent (as here) means measure everything.

Status: **RUNNED 2026-11-30 — PASS.** Observed in
`runs/result-05-statsonly_fixture-2026-11-30.json` (live harness run on
`%TEMP%\forge-harness\req-03\out\harness-fixture-block.SLDPRT`, SolidWorks 2026
running, `FORGE_HARNESS=1`): `ok == true`, `statsOnly == true`, no `error` /
`exception`; `run0GroundTruth` present (`addBoss.volumeMm3` 50000, `hasForgeBoss`
false, `rebuildErrors` 0); no `run1GroundTruth` / `run1Result` /
`run2GroundTruth` / `screenshots` keys.
