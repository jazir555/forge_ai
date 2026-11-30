# EXPECTED RESULTS — request-03 (recipe execution)

Fixture: `request-03-recipe.json` — feature-recipe branch (`Harness.cs:252-271`):
`Recipe.FromJObject` (`solidworks/RecipeModels.cs:31`), `RecipeExecutor.Execute`
into `outDir`. Recipe shape follows `RecipeModels.cs:17-22`
(`kind`/`name`/`units`/`features`/`verify`) with ops the executor dispatches on
(`solidworks/RecipeExecutor.cs:136-153`): `sketch` (rectangle entity,
`RecipeExecutor.cs:193-198`) → `extrude` (`depthMm`, `RecipeExecutor.cs:231-255`).

## Pass criterion (all must hold; every field is computed by the harness itself)

1. `ok == true`, `FailedOp` is null/empty, `Error` is null/empty.
   Any failed op stops the build and names itself (`RecipeExecutor.cs:93-99`).
2. `Built == true` (ran to completion, no failed op — `RecipeModels.cs:48,607`),
   `RebuildClean == true` (`GetWhatsWrongCount == 0` — `RecipeModels.cs:49,597-598`),
   `NativeTree == true` (real modeling features — `RecipeModels.cs:50,601`),
   `DimsMatch == true` (100×50×10 box measured OK — `RecipeModels.cs:51,610-668`).
3. Therefore `Verified == true` — the computed fail-closed AND of the four
   (`RecipeModels.cs:52`). The harness merges the whole serialized
   `RecipeResult` into the result JSON (`Harness.cs:269`), so all four flags
   plus `Measured` and the per-op `ApiTrail` (`RecipeModels.cs:56,62`) are
   directly inspectable.

Honesty notes: if `Verified` is false, `Measured` may carry a
`boundingBoxNote` (axis-mapping fallback — `RecipeExecutor.cs:629-637`) — that
is still a mismatch, not a pass. `Path` points at the saved `.SLDPRT` under
`outDir`. Recipe runs never touch `run0/run1/run2` GT or `FailureMode`.

Status: **RUNNED 2026-11-30 — PASS.** Observed in
`runs/result-03-recipe_fixture-2026-11-30.json`: `Built/RebuildClean/NativeTree/DimsMatch/Verified`
all true, `FailedOp`/`Error` null, `Measured.boundingBoxMm` exactly 100×50×10,
per-op `ApiTrail` all ok. SolidWorks 2026 SP5.2, real harness run (not a fixture claim).
