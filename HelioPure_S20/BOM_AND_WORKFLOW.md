# HelioPure S20 — Bill of Materials & Design Workflow

Conceptual sustainable technology product: **solar-powered water-purification skid**.
Built natively in SOLIDWORKS 2026 via the SolidWorks MCP server. All 20 parts are
parametric `.sldprt`; the assembly is `HelioPure_S20.sldasm` (+ `HelioPure_S20.step`).

## Assembly hierarchy
```
HelioPure_S20.sldasm            (top, 0 interference)
├── SKID-BASE-1                 (fixed)
├── ISO-FOOT-1..4               (×4, butted to skid underside)
├── Fluid_Sub.sldasm
│   ├── TANK-RES, GSK-RES, LID-RES
│   ├── HSG-FILT, CAP-FILT, CART-CER
│   ├── HSG-UV, MAN-IN, MAN-OUT, TUBE-FLEX
└── Power_Sub.sldasm
    ├── HSG-PUMP, MOT-DC, COUPLING
    ├── BOX-CTRL, BOX-BATT, BATT-LFP
    └── MNT-SOLAR ×2, PV-PNL
```
Assembly bounding box: **X 0–800, Y −35–570, Z 0–500 mm** (800 × 605 × 500).

## Bill of Materials (20 line items)
| # | PN | Part | Qty | Material | Volume (mm³) | Mass (kg) |
|---|----|------|-----|----------|-------------:|----------:|
| 1 | SKID-BASE | Base skid 800×40×500 | 1 | 6061-T6 Al | 12,498,752 | 33.75 |
| 2 | TANK-RES | Reservoir Ø300×400, 3 mm | 1 | HDPE | 1,317,995 | 1.32 |
| 3 | LID-RES | Lid Ø320×10 | 1 | HDPE | 654,331 | 0.65 |
| 4 | GSK-RES | Gasket ring Ø300×6 | 1 | Silicone | 34,608 | 0.04 |
| 5 | HSG-FILT | Filter housing Ø90×260 | 1 | PP | 235,007 | 0.24 |
| 6 | CAP-FILT | Cap M30×1.5 | 1 | PP | 145,328 | 0.15 |
| 7 | CART-CER | Ceramic cartridge Ø70×200 | 1 | Ceramic | 337,552 | 0.81 |
| 8 | HSG-UV | UV-C chamber Ø70×220 | 1 | AISI 316 | 124,291 | 0.12 |
| 9 | MAN-IN | Inlet manifold | 1 | Acetal | 49,263 | 0.05 |
| 10 | MAN-OUT | Outlet + tap | 1 | Acetal | 63,099 | 0.06 |
| 11 | TUBE-FLEX | Flexible jumper Ø16×300 | 1 | Silicone | 60,319 | 0.07 |
| 12 | HSG-PUMP | Diaphragm pump body | 1 | POM | 471,051 | 0.48 |
| 13 | MOT-DC | 12 V gear motor | 1 | Alloy Steel | 65,219 | 0.50 |
| 14 | COUPLING | Coupling Ø30×25 | 1 | 6061 Al | 16,415 | 0.04 |
| 15 | BOX-CTRL | Control enclosure | 1 | ABS | 230,661 | 0.24 |
| 16 | BOX-BATT | Battery enclosure | 1 | ABS | 299,761 | 0.31 |
| 17 | BATT-LFP | 12 V 12 Ah LiFePO4 | 1 | Alloy Steel | 1,754,440 | 13.51 |
| 18 | MNT-SOLAR | Panel mast ×2 | 2 | 6061-T6 Al | 500,364 ea | 1.35 ea |
| 19 | PV-PNL | 100 W panel 540×35×360 | 1 | 6061 Al | 6,804,000 | 18.37 |
| 20 | ISO-FOOT | Isolation foot ×4 | 4 | TPU 95A | 48,125 ea | 0.06 ea |

Purchased hardware (not modelled): M4×10 SHCS ×8, M5×16 SHCS ×4, M30×1.5 cap,
O-rings, QC fittings.

## Design workflow (per part)
1. `new_part` → feature calls (see `docs/PLAN-helio-pure-s20.md` §3 for exact call
   sequences and coordinates) → `set_material` → `save_part`.
2. Verify each step against the returned `volume_mm3`/`mass_kg`; stop on mismatch.
3. Cross-check with `solidworks-alt` `get_mass_properties` / `get_feature_tree`.

## Assembly & mating
- Two subassemblies (Fluid, Power) + top assembly, each `insert_component` at the
  verified coordinates in the plan, first component fixed.
- **Interference: 0** (`check_interference`) at top level and in each subassembly.
- Parts are **positioned** at their design coordinates. Mate faces were left for
  in-SolidWorks detailing: the MCP `add_mate` face-by-direction selector grabbed
  ambiguous faces on the revolved/swept parts and pulled components together, so
  the delivered assembly is a clean positioned stack (add coincident/concentric
  mates interactively where required).
- Post-mate re-check is mandatory after any mate edits (`check_interference` +
  `get_assembly_bounding_box`).

## Verification
- Per-part volumes hand-checked in Python (all within 0.04%).
- Layout pre-checked (AABB) and confirmed in SolidWorks: 0 interference.
- STEP re-imports as a single assembly; native files reopen editable.

## Honest scope
Structurally valid, clash-free concept. The fluid path is represented (tanks,
filter, UV, manifolds, jumper) but not a validated 3D plumbed run; the coupling
bridges motor→pump with a running gap. Skid is heavy (33.7 kg solid Al) — lighten
for production. Dimensions are concept defaults, not pressure/UV-dose/flow validated.