# EXPECTED RESULTS — request-04 (inspect baseline)

Fixture: `request-04-inspect.json` — inspect-only branch (`Harness.cs:154-248`):
opens `inspect.assemblyPath`, reports failure state, closes. No handler runs,
no GT, no screenshots.

## Pass criterion (all must hold; every field is computed by the harness itself)

1. `ok == true` and neither `error` nor `exception` is set.
2. `openErrors` / `openWarnings` present (the `OpenDoc6` return codes —
   `Harness.cs:170`); on this build a missing reference is visible ONLY here
   (`Harness.cs:510-514`), so these two numbers are the breakage signal.
3. `rebuildErrors`, `featureCount`, `docType` present (`Harness.cs:173-176`).
4. For an assembly: `totalComponents`, `unresolvedComponents`,
   `suppressedComponents`, `missingFileComponents` present (`Harness.cs:196`).
   A healthy model reads `unresolvedComponents == 0` and
   `missingFileComponents == 0`; nonzero values are the documented proof a
   file-operation (rename/move) actually broke the model before it is trusted
   as a fixture (`Harness.cs:150-153`, `184-189`).
5. No `run0GroundTruth` / `run1Result` / `chainSteps` keys — the branch returns
   before any of them (`Harness.cs:245-247`).

Use: establishes the trusted baseline a later handler fixture diffs against.
For drawings the branch additionally reports `drawingSheets`, `drawingViews`,
`missingViewModels` (`Harness.cs:209-244`); for parts `solidBodies`,
`surfaceBodies`, `isSheetMetal` (`Harness.cs:198-208`).

Status: **RUNNED 2026-11-30 — PASS.** Observed in
`runs/result-04-inspect_fixture-2026-11-30.json` (live harness run on
`%TEMP%\forge-harness\req-03\out\harness-fixture-block.SLDPRT`, SolidWorks 2026
running, `FORGE_HARNESS=1`): `ok == true`, no `error` / `exception`;
`openErrors == 0`, `openWarnings == 0`, `docType == 1` (part), `rebuildErrors
== 0`, `featureCount == 19`, `solidBodies == 1`, `surfaceBodies == 0`,
`isSheetMetal == false`; no `run0GroundTruth` / `run1Result` / `chainSteps` keys.
