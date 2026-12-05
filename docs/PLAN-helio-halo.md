# Plan: HelioPure Halo — Sculptural Solar Atmospheric-Water Harvester

## Current pivot — seawater tower

The current project direction is the all-in-one gravity-fed seawater
distillation tower described in [PLAN-helio-tower.md](PLAN-helio-tower.md).
The preceding 80-part design is independently preserved in the
[Halo80 checkpoint](../HelioPure_Halo/checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md).
The revisions below are retained as historical context.

## Halo80 revision — 2026-12-04

The current concept adds four reusable solar-sorbent panels around the Halo50
core: **80 distinct part designs and 389 part instances**, including four
68-part panel subassemblies. The 50-part version is independently packaged in
the [Halo50 checkpoint](../HelioPure_Halo/checkpoints/Halo50_2026-12-04/CHECKPOINT.md).

- [Halo80 native assembly](../HelioPure_Halo/Halo80/HelioPure_Halo80.SLDASM),
  [AP214 export](../HelioPure_Halo/Halo80/HelioPure_Halo80_AP214.step), and
  [isometric view](../HelioPure_Halo/Halo80/views/halo80_iso.png). A separate
  [capture-state assembly](../HelioPure_Halo/Halo80/HelioPure_Halo80_Capture.SLDASM)
  and [view](../HelioPure_Halo/Halo80/views/halo80_capture_iso.png) show the
  panel covers removed while the central cover remains fitted.
- [Architecture, measured CAD geometry and cost sensitivity](../HelioPure_Halo/Halo80/ARCHITECTURE.md),
  [modeled bill of materials](../HelioPure_Halo/Halo80/BOM_AND_BUILD_STATUS.md),
  [prototype test plan](../HelioPure_Halo/Halo80/PROTOTYPE_TEST_PLAN.md), and
  [finite-layout Lean certificate](../HelioPure_Halo/Halo80/layout_certificate.lean).

The nominal exposed gel area is 0.4033 m², approximately 14.15 times Halo50;
the gross projected aperture is 0.5004 m², approximately 6.22 times Halo50.
The native panel and assembly, and the reimported STEP assembly, reported no
solid overlaps. The eight modeled base mounting inserts contact the skid. These
checks do not establish joint strength, sealing, actual yield or water safety.

An example with equal 20% assumed solar conversion and doubled assumed costs
gives about 68% lower cost per liter than the illustrative Halo50 case. It is a
sensitivity calculation, not a measured or quoted commercial advantage; the
389 instances may add significant labor. Sorbent fabrication, cycle performance,
venting, weather behavior, structural qualification, treatment and matched-cost
comparison remain release gates.

---

## Halo50 checkpoint — 2026-12-04

The preceding design is a **50-distinct-part, 117-instance concept assembly** in
[`HelioPure_Halo/Halo50/`](../HelioPure_Halo/Halo50/). The original plan below is retained
as historical design context; its thermoelectric and photovoltaic recipes are not the
current Halo50 mechanism.

The current concept uses seven removable layered sorbent cartridges on an insulated
platform within a condensate collector. With the clear cover removed, the cartridges
are exposed to ambient air. With the cover and clips fitted, solar heat is intended to
release water vapor, which can condense on the cover and drain to the collection vessel.
The process has no powered cooler, fan, photovoltaic array or drive battery; an optional
humidity/temperature indicator has its own coin cell. The proposed gel material and
condensation behavior are research directions, not verified Halo50 performance.

Current deliverables:

- [Closed native assembly](../HelioPure_Halo/Halo50/HelioPure_Halo50.SLDASM),
  [AP214 STEP](../HelioPure_Halo/Halo50/HelioPure_Halo50_AP214.step), and
  [50-part inventory and build status](../HelioPure_Halo/Halo50/BOM_AND_BUILD_STATUS.md).
- [Closed view](../HelioPure_Halo/Halo50/views/closed_iso.png),
  [capture view](../HelioPure_Halo/Halo50/views/capture_iso.png), and a separate
  [capture-state assembly](../HelioPure_Halo/Halo50/HelioPure_Halo50_Capture.SLDASM)
  showing the cover and clips removed.
- [Research, cost assumptions and outstanding engineering](../HelioPure_Halo/Halo50/RESEARCH_AND_ECONOMICS.md),
  [reproducible analysis](../HelioPure_Halo/Halo50/analyze_design.py), and the
  [Lean layout and conditional-cost certificate](../HelioPure_Halo/Halo50/packing_certificate.lean).
- [Prototype test plan](../HelioPure_Halo/Halo50/PROTOTYPE_TEST_PLAN.md) covering the
  experimental, structural, water-quality and economic gates.

The closed assembly rebuilt and SolidWorks reported zero overlapping solid component
pairs. Its components are fixed at nominal positions, without mates, and several parts
are simplified envelopes. The checked Lean result establishes the stated cartridge and
collar clearances, not thermal performance or the global optimality of this finite layout.
The modeled 5 mm base uses 46.3% less aluminum mass than the preceding modeled base;
structural adequacy and actual cost remain to be established.

The current illustrative cost case also fails a demanding literature screen: matching
half of a reported $0.21/L experimental estimate would require about 0.94 L per operating
day at the assumed $75 initial cost and $10/year maintenance. That exceeds the 0.53 L/day
ideal solar-only example for this aperture; the studies' conditions and cost boundaries
are different, and environmental heat could change the bound. A significant cost advantage
is therefore unproven and requires a revised design or validated, different assumptions.

**Release gate:** This is not yet a physically validated, manufacturable, commercially
proven or potable-water system. Before those claims, engineer the joints, retention,
seals, venting, tolerances and electronics; test structure, wind, weather and cleaning;
fabricate and test the sorbent and complete thermal/condensation cycle; independently
test and treat water; and compare supplier-quoted lifecycle costs against a named system
at equal output and water quality. The assumptions and target yield in the research
document are examples, not demonstrated results.

---

## Historical plan (superseded by Halo50 above)

A significantly more complex, elegant, physically-valid concept device. Complexity comes
from **organic round-section lofts, curved revolves, a spiral-swept condenser, ribs, and
fillets** — not stacked prisms. Built natively in SOLIDWORKS 2026 via the SolidWorks MCP.

Output root: `C:\Users\mmeadow\Documents\Solidworks ForgeAI\HelioPure_Halo\`
(`parts\`, `HelioPure_Halo.sldasm`, `HelioPure_Halo.step`, `BOM_AND_WORKFLOW.md`, `views\`).

## 0. Tool constraints learned (must respect)
- **Axes:** `add_box(w,h,d)` → X=w, **Y=h (vertical)**, Z=d. `add_cylinder/add_revolved_profile`
  axis = **Y**. For a thin horizontal plate the **top face is +Y**, not +Z.
- **Materials that exist:** `6061 Alloy`, `Alloy Steel`, `ABS`, `HDPE`, `PP`, `AISI 304`,
  `AISI 1020`, `Aluminum Bronze`. NOT present: `AISI 316`, `POM`, `Acetal`, `Steel`,
  `Aluminium`, `TPU`, `Silicone`, `Ceramic` → use `set_material(name, density_kg_m3=…)` override
  (e.g. Silicone 1200, Ceramic 2400, TPU 1200, Copper 8900).
- **Lofts:** `add_lofted_solid` needs valid stacked profiles; **round sections**
  `{"center_mm":[x,y],"diameter_mm":d}` are the robust path (polygon lofts with sharp corners
  can fail `InsertProtrusionBlend`). Heights increase along +Z.
- **Threads:** drill ISO minor first (M12×1.25→10.647, M30×1.5→28.376, M10×1.5→8.376).
- **Mates:** `add_mate` direction-selector is unreliable on revolved/swept faces → use
  `set_component_transform` for exact touching and verify with `measure_distance` (=0).
- `Math.cos/sin` are blocked in the sandbox → precompute coordinates (done below).
- `add_counterbore_hole` is +Z only; use `add_hole_wizard(kind="counterbore",face=…)` or
  `add_hole_on_face` on the correct face.

## 1. Part list (14 parts, each non-trivial)
| # | PN | Geometry class | Material |
|---|----|----------------|----------|
| 1 | BASE-PLINTH | round-section loft + 3 ribs + bolt holes | 6061 Alloy |
| 2 | COLUMN | curved revolve (vase) with internal bore | AISI 304 |
| 3 | REFLECTOR | parabolic revolve shell + rim fillet | Aluminum Bronze |
| 4 | CONDENSER | spiral-swept Ø8 tube (2 turns) | Copper (8900) |
| 5 | BOWL | round-section loft (organic bowl) | AISI 304 |
| 6 | CANOPY | thin teardrop loft (PV canopy) | 6061 Alloy |
| 7 | MAST | S-bend swept tube ×2 | 6061 Alloy |
| 8 | PUMP | revolved housing + 2 ports | ABS |
| 9 | MOTOR | revolved can + shaft | Alloy Steel |
| 10 | CTRL | rounded loft enclosure + shell + glands | ABS |
| 11 | BATTERY | rounded loft case | Alloy Steel |
| 12 | FOOT | elegant revolved foot ×3 | TPU (1200) |
| 13 | NOZZLE | revolved misting nozzle | AISI 304 |
| 14 | RING | revolved gasket ring | Silicone (1200) |

## 2. Part recipes (exact calls)
### 1) BASE-PLINTH
`new_part`
`add_lofted_solid(profiles_mm=[{center_mm:[0,0],diameter_mm:200},{center_mm:[0,0],diameter_mm:186},{center_mm:[0,0],diameter_mm:150}], heights_mm=[0,22,45], name="Plinth")`
`add_rib` ×3 (gussets from plinth to column seat) OR `add_extruded_profile` radial ribs
`add_hole_on_face(6.6,"+y",120,0,45,depth=45,"BoltHole")` + `add_circular_pattern(3,0,0,"BoltHole")`
`add_fillet(5,"all","Soft")`; `set_material("6061 Alloy")`; `save_part`

### 2) COLUMN (single revolve with wall)
`add_revolved_profile([[0,0],[70,0],[64,30],[50,90],[46,160],[58,230],[52,300],[40,360],[34,360],[40,300],[46,230],[52,160],[40,90],[58,30],[64,3],[0,3]],360,"Column")`
 (outer curve up, inner curve down = 3 mm wall, vase silhouette); `set_material("AISI 304")`

### 3) REFLECTOR (parabolic shell)
Profile (r,z), thin 2 mm shell, focal ~120: outer z=r²/240 for r=0..160 step 20, then inner back.
`add_revolved_profile([[0,0],[20,1.7],[40,6.7],[60,15],[80,26.7],[100,41.7],[120,60],[140,81.7],[160,106.7],[160,108.7],[140,83.7],[120,62],[100,43.7],[80,28.7],[60,17],[40,8.7],[20,3.7],[0,2]],360,"Reflector")`
`add_fillet(4,"+y:outline","Rim")`; `set_material("Aluminum Bronze",density_kg_m3=8800)`

### 4) CONDENSER (spiral sweep, 2 turns, Ø8)
`add_swept_pipe(path_mm=[[80,0],[43.3,75.1],[-46.7,80.8],[-100,0],[-53.3,-92.4],[56.7,-98.1],[120,0],[63.3,109.7],[-66.7,115.4],[-140,0],[-73.3,-127.0],[76.7,-132.8],[160,0]], diameter_mm=8, bend_radius_mm=6, smooth=true, name="Coil")`
 (inner radius 80 > column r70, so the coil surrounds the column without cutting it)
`set_material("Copper",density_kg_m3=8900)`

### 5) BOWL (organic loft)
`add_lofted_solid([{center_mm:[0,0],diameter_mm:120},{center_mm:[0,0],diameter_mm:170},{center_mm:[0,0],diameter_mm:150}], heights_mm=[0,18,40], name="Bowl")` + `add_shell(2.5,"+y")` + `add_fillet(3,"+y:outline")`; `AISI 304`

### 6) CANOPY (thin teardrop loft)
`add_lofted_solid([{center_mm:[0,0],diameter_mm:60},{center_mm:[0,0],diameter_mm:150},{center_mm:[0,0],diameter_mm:90}], heights_mm=[0,10,22], name="Canopy")` + `add_shell(2,"+y")`; `6061 Alloy`

### 7) MAST (S-bend)
`add_swept_pipe(path_mm=[[0,0],[0,120],[40,200],[40,320]], diameter_mm=14, bend_radius_mm=40, smooth=true, name="Mast")` (×2); `6061 Alloy`

### 8) PUMP (revolved)
`add_revolved_profile([[0,0],[40,0],[44,20],[40,55],[30,70],[0,70]],360,"PumpBody")` + `add_hole_on_face(30,"+y",0,70,0,depth=70,"Bore")` + 2 side ports `add_boss_on_face`; `ABS`

### 9) MOTOR
`add_cylinder(37,60,"Can")` + `add_boss_on_face(6,"+y",0,60,0,25,"Shaft")`; `Alloy Steel`

### 10) CTRL (rounded loft + shell)
`add_lofted_solid([{center_mm:[0,0],diameter_mm:120},{center_mm:[0,0],diameter_mm:130},{center_mm:[0,0],diameter_mm:110}], heights_mm=[0,60,110], name="Shell")` + `add_shell(3,"+y")` + glands; `ABS`

### 11) BATTERY (rounded loft)
`add_lofted_solid([{center_mm:[0,0],diameter_mm:150},{center_mm:[0,0],diameter_mm:150},{center_mm:[0,0],diameter_mm:140}], heights_mm=[0,90,100], name="Case")` + terminals; `Alloy Steel`

### 12) FOOT (revolved, ×3)
`add_revolved_profile([[0,0],[45,0],[40,10],[30,22],[22,26],[0,26]],360,"Foot")`; `TPU` 1200

### 13) NOZZLE
`add_revolved_profile([[0,0],[14,0],[12,10],[6,18],[3,24],[0,24]],360,"Nozzle")`; `AISI 304`

### 14) RING
`add_revolved_profile([[150,0],[156,0],[156,5],[150,5]],360,"Ring")`; `Silicone` 1200

## 3. Assembly (flat, coherent; ground y=0, plinth top y=45)
Tower centered on plinth; ground modules around (all supported, none floating); canopy shade
behind on ground masts. RING omitted (does not fit coherent machine; HANDLE is the trim).
COLUMN is the slim post (r18, h300, 3.1 kg).
| Part | Origin (x,y,z) | rot | contact |
|---|---|---|---|
| FOOT ×3 | (70,-26,0),(-35,-26,61),(-35,-26,-61) | – | under plinth |
| BASE-PLINTH | (0,0,0) fixed | rx−90 | on feet |
| COLUMN (slim) | (0,45,0) | – | flange on plinth |
| HANDLE (trim) | (0,53,0) | – | ring on plinth around column |
| CONDENSER | (0,300,0) | rx−90 | coil around column |
| BOWL | (0,345,0) | rx−90 | base on column top |
| REFLECTOR | (0,385,0) | – | on bowl rim (19 mm module gap) |
| NOZZLE | (0,494,0) | – | above reflector centre |
| DISTILLATE-TUBE | (100,400,0) | – | drains dish to bowl |
| PUMP | (150,0,30) | – | ground |
| PUMP-HEAD | (150,70,30) | – | on pump |
| MOTOR | (220,0,30) | – | ground |
| COUPLING | (194,35,30) | rz−90 | butt pump↔motor |
| MOTOR-MOUNT | (250,0,30) | – | ground |
| FEED-TANK | (180,0,150) | – | ground |
| FLOAT-VALVE | (180,80,150) | – | on tank |
| FEED-TUBE | (200,10,100) | – | ground jumper |
| CTRL | (−180,0,80) | rx−90 | ground |
| CTRL-LID | (−180,110,80) | rx−90 | on ctrl |
| BATTERY | (−180,0,-90) | rx−90 | ground |
| CONDUIT | (−50,20,-120) | – | ground whip |
| MAST ×2 | (−80,0,-180),(80,0,-180) | – | ground |
| CANOPY | (0,324,-180) | rx−90 | on mast tops |
Verify: `check_interference`=0; `measure_distance`=0 on tower stack; `get_assembly_bounding_box`.

## 4. Verification
- Per-part volume hand-checked (loft ≈ Σfrustum; revolve via Pappus; sweep = area×length).
- 0 interference; all contacts 0; STEP re-imports; native files reopen editable.
- Aesthetic: fillets on all exposed edges, organic lofts, spiral coil, parabolic reflector.

## 6. Add-on parts (10) — close gaps, make it functional
| # | PN | Geometry | Material | Origin (x,y,z) | fills |
|---|----|----------|----------|----------------|-------|
| 15 | COUPLING | Ø28×7 sleeve, 8 mm bore | 6061 Alloy | (364,80,0) rz−90 | pump→motor 7.5 mm gap |
| 16 | DISTILLATE-TUBE | Ø10×20 vertical | AISI 304 | (120,426,0) | bowl↔reflector 19 mm |
| 17 | FEED-TUBE | Ø8 swept 3-pt | Silicone 1200 | (250,60,120) | feed tank→pump |
| 18 | PUMP-HEAD | revolved Ø50×15 | ABS | (320,115,0) | pump top port |
| 19 | MOTOR-MOUNT | extruded L 60×40×8 | 6061 Alloy | (390,45,0) | motor to plinth |
| 20 | CTRL-LID | loft Ø120×6 | ABS | (300,155,200) | control enclosure top |
| 21 | CONDUIT | Ø6 swept 3-pt | ABS | (310,150,120) | ctrl→pump wiring |
| 22 | FEED-TANK | revolved Ø80×80 | HDPE | (210,45,180) | feed reservoir |
| 23 | FLOAT-VALVE | revolved Ø20×25 | PP | (210,125,180) | tank level control |
| 24 | HANDLE | revolved torus R60 r8 | 6061 Alloy | (120,300,-120) | carry handle |

All butted/adjacent; `check_interference`=0; `measure_distance`=0 on new contacts.
Lofted/revolved +Z parts rotated −90° about X where needed (PUMP-HEAD, CTRL-LID, FEED-TANK,
FLOAT-VALVE, HANDLE axis Y already for revolves; CTRL-LID loft needs rx−90).

## 5. Risks
- Round-section lofts are robust; polygon lofts avoided.
- Exotic materials via density override.
- Positions may need ±few mm tuning after `measure_distance`; iterate.
- Concept geometry, not pressure/flow validated.
