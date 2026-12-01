# EXPECTED RESULTS — run 20 (20-part tower crane)

Recipe: `recipe-20-crane.json` — `kind: assembly`
`crane20-tower-crane`: base frame 1200×800×40 on 4 outrigger pads,
slew ring Ø400×60, pedestal, cab + roof, 2 tower sections (250×250×800),
3-piece boom reaching x=4200, counter-jib with hanging counterweight,
hook block + cable + 2 sheaves at the tip. 20 parts, 15 coincident
mates (stack joints only; rigging positioned, unmated).

## Pass criterion

`Built/RebuildClean/NativeTree/DimsMatch/Verified` all true, `Error` and
`FailedOp` empty, every nested `component` step `ok:true` (each part
verifies on its own before insertion), all 15 `mate` steps `ok:true`
with `addMateErr=1`, saved `.SLDASM` + 20 `.SLDPRT` files present.

## Observed (live SolidWorks 2026 run, 2026-11-30)

Result: `runs/result-20-crane_assembly-2026-11-30.json` — all five flags
true, `FeatureCount=36`, 20/20 nested builds ok, 15/15 mates
`addMateErr=1` (clean, none over-defined). Stable copy opened in the
user's session: `Documents\Forge Assemblies\crane20-tower-crane\`.

Status: **RUNNED 2026-11-30 — PASS.**
