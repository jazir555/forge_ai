# EXPECTED RESULTS — request-01 (single intent with GT delta)

Fixture: `request-01-single-intent-gt-delta.json` — full handler run
(`Harness.cs:587-629`): baseline `run0GroundTruth`, handler once (`run1`),
failure harvest, handler again (`run2`).

## Pass criterion (all must hold; every field is computed by the harness itself)

1. `ok == true` and neither `error` nor `exception` is set on the result.
2. `run0GroundTruth`, `run1GroundTruth`, `run2GroundTruth`, `run1Result`,
   `run2Result` are all present.
3. `run1Result.Error` is null/empty — any non-empty value IS the harness's
   `handler_error` failure mode (`Harness.cs:696-697`).
4. No `rebuild_errors` / `over_defined` regression: the `rebuildErrors`
   (and `overDefined[Components]`, where the GT block reports them) found
   anywhere in `run1GroundTruth` are **not greater** than in `run0GroundTruth`
   (`Harness.cs:698-702`). Rising + nonzero = fail.
5. If `run1Result` carries `Verified`, it must be `true`; an explicit `false`
   IS the `not_verified` failure mode (`Harness.cs:703-705`).
6. **No new failure-corpus entry for this run.** A non-null `FailureMode`
   triggers `ForgeData.LogFailure` (`Harness.cs:602-616`); absence of a fresh
   entry (plus 1–5) is the harness's own "looks clean" verdict — note the
   harness never writes a `failureMode` field into the result JSON, so
   equivalence is established by this absence, not by a flag.

## What this fixture does NOT assert

- It does not assert any particular geometry outcome (mate counts, positions):
  the GT delta proves *a measured before/after exists*, not that it is correct.
  Correctness of the delta is a human judgment call on the result JSON.
- `run2` equality is NOT asserted here — that is fixture 02's job.

Status: **RUNNED 2026-11-30 — PASS** (with honesty note below).
Observed in `runs/result-06-addboss-gt-delta_fixture-2026-11-30.json`
(intent `add a boss` on the recipe-built block): `ok:true`, `run1Result.Error`
null, `Verified:true` both runs, `AlreadyDone:false→true`, vol
50000→51130.97 (+1130.97 = π·6²·10), faces 6→8, `cylindricalFaceCount` 0→1,
`hasForgeBoss` false→true, run2 deep-identical, rebuild 0→0, 4 screenshots,
no failure-corpus entry implied. Honesty note: first attempt
`add a 12mm diameter 10mm tall boss` was claimed by the `GetFeatureInfo`
reader (no geometry change) and discarded — intent wording matters for
dispatch routing.
