# EXPECTED RESULTS — run 11 (4-part assembly)

Recipe: `recipe-11-assembly-4part.json` — `kind: assembly`
`asm11-standoff-stack`: base plate 100×60×8 + 2 standoff posts Ø20×30
at (±25, 0, 8) + lid plate 60×40×6 at z=38, joined by 4 coincident mates
(post1↔base, post2↔base, lid↔post1, lid↔post2). Each part is a nested
recipe that must verify on its own or the component insert fails closed.

## Pass criterion

`Built/RebuildClean/NativeTree/DimsMatch/Verified` all true, `Error` and
`FailedOp` empty, every `component` + `mate` ApiTrail step `ok:true`,
`addMateErr=1` (`swAddMateError_NoError`) on all four mates.

## Observed (live SolidWorks 2026 run, 2026-11-30)

Result: `runs/result-11-assembly_4part-2026-11-30.json` — all five flags
true, `FeatureCount=20`, all 8 component steps + all 4 mate steps ok with
`addMateErr=1` (clean mates, none over-defined). Saved
`asm11-standoff-stack.SLDASM` + 4 part files under `asm11/out/`
(`components/`). No failure-corpus entry implied.

Status: **RUNNED 2026-11-30 — PASS.**

## Independent verification (same day, separate harness runs)

Challenge "only a single extruded prism was built" disproven by measurement:
- `asm11-base-plate.SLDPRT`: 48000 mm³, 6 faces, 0 cyl, rebuild 0 (= 100×60×8).
- `asm11-post-left.SLDPRT`: 9424.78 mm³ (= π·10²·30), 3 faces, 1 cyl, rebuild 0.
- `asm11-post-right.SLDPRT`: identical 9424.78 mm³, 3 faces, 1 cyl, rebuild 0.
- `asm11-lid-plate.SLDPRT`: 14400 mm³, 6 faces, 0 cyl, rebuild 0 (= 60×40×6).
- Assembly inspect (`result-11-assembly_inspect-2026-11-30.json`):
  `docType=2`, `openErrors=0`, `rebuildErrors=0`, `totalComponents=4`,
  `suppressed/unresolved/missingFile=0`, `featureCount=20`.
  (Note: `openWarnings=32` observed; rebuild-relevant errors are zero.)
