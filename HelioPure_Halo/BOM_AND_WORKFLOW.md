# HelioPure Halo — BOM & Design Workflow (final: skid-based connected machine)

Sculptural solar atmospheric-water harvester. 22 unique parts in assembly (25 files;
BASE-PLINTH, RING, MOTOR-MOUNT superseded), organic lofts + curved revolves + spiral-swept
condenser + S-bend masts + canopy shade. Native SOLIDWORKS 2026, built via SolidWorks MCP.

## Hierarchy (flat; EVERY part supported — tower on skid, modules on skid, masts on skid)
```
HelioPure_Halo.sldasm   (0 interference; bbox 523 × 416 × 480 mm)
├── BASE-SKID (fixed, 500×30×400) + FOOT ×4
├── Tower (center, touching stack): COLUMN → BOWL → REFLECTOR → NOZZLE
│   ├── CONDENSER (spiral coil around column), DISTILLATE-TUBE, HANDLE (trim)
└── Modules (all on skid top y=30):
    ├── PUMP + PUMP-HEAD, MOTOR + COUPLING
    ├── FEED-TANK + FLOAT-VALVE + FEED-TUBE
    ├── CTRL + CTRL-LID, BATTERY, CONDUIT
    └── MAST ×2 + CANOPY (rear shade, on skid)
```

## Bill of Materials (in assembly)
| # | PN | Part | Qty | Material | Volume (mm³) | Mass (kg) |
|---|----|------|-----|----------|-------------:|----------:|
| 1 | BASE-SKID | skid 500×30×400 + bolts | 1 | 6061 Alloy | 5,990,000 | 16.2 |
| 2 | COLUMN | slim post (rebuilt) | 1 | AISI 304 | 384,556 | 3.08 |
| 3 | REFLECTOR | parabolic shell (faces up) | 1 | Aluminum Bronze | 160,850 | 1.42 |
| 4 | CONDENSER | spiral-swept Ø8 coil | 1 | Copper | 75,967 | 0.68 |
| 5 | BOWL | organic loft bowl | 1 | AISI 304 | 93,541 | 0.75 |
| 6 | CANOPY | teardrop shade | 1 | 6061 Alloy | 61,376 | 0.17 |
| 7 | MAST | S-bend tube | 2 | 6061 Alloy | 52,140 ea | 0.14 ea |
| 8 | PUMP | revolved body | 1 | ABS | 313,667 | 0.32 |
| 9 | PUMP-HEAD | revolved head | 1 | ABS | 8,563 | 0.01 |
| 10 | MOTOR | can + shaft | 1 | Alloy Steel | 65,219 | 0.50 |
| 11 | COUPLING | pump→motor sleeve | 1 | 6061 Alloy | 4,108 | 0.04 |
| 12 | CTRL | rounded loft + shell | 1 | ABS | 158,558 | 0.16 |
| 13 | CTRL-LID | control lid | 1 | ABS | 6,032 | 0.01 |
| 14 | BATTERY | rounded loft case | 1 | Alloy Steel | 1,953,900 | 15.05 |
| 15 | FOOT | revolved foot | 4 | TPU 95A | 111,868 ea | 0.13 ea |
| 16 | NOZZLE | revolved nozzle | 1 | AISI 304 | 7,827 | 0.06 |
| 17 | DISTILLATE-TUBE | dish drain | 1 | AISI 304 | 1,571 | 0.02 |
| 18 | FEED-TUBE | tank jumper | 1 | Silicone | 2,513 | 0.07 |
| 19 | FEED-TANK | feed reservoir | 1 | ABS | 25,918 | 0.03 |
| 20 | FLOAT-VALVE | level valve | 1 | ABS | 1,885 | 0.00 |
| 21 | CONDUIT | wiring whip | 1 | ABS | 1,696 | 0.00 |
| 22 | HANDLE | trim ring | 1 | 6061 Alloy | 12,868 | 0.12 |

Superseded (files kept, not in assembly): BASE-PLINTH, RING, MOTOR-MOUNT.

## Workflow
1. Each part: `new_part` → loft/revolve/sweep + fillets → `set_material` → `save_part`.
2. Lofted parts + coil are +Z-up → rotated −90° about X; coupling −90° about Z.
3. Assembly: `insert_component` at plan coords, `set_component_transform` for exact
   placement/rotation, `check_interference` = 0, `measure_distance` = 0 on the tower stack.
4. Export STEP + native; verify reopen.

## Verification
- 0 interference; tower stack contacts = 0 mm (skid→column→bowl).
- Reflector confirmed horizontal (320×108×320, thin in Y — faces up, not a vertical radar).
- Short nested tower (342 mm) replaces the 578 mm "rocket"; everything bolts to one skid.
- STEP re-imports; native files reopen editable.

## Scope
Concept geometry, not pressure/flow/UV validated. Parts positioned to touch but not mate-locked
(add coincident/concentric mates interactively for a fully constrained model).