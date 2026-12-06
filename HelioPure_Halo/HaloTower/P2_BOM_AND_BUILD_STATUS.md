# HelioPure Tower P2 — build status and bill of material

**Earlier working revision:** the current assembly and progress are in
[P3 build status](P3_BOM_AND_BUILD_STATUS.md). This file records P2.

**P2 is an incomplete engineering concept, not a finished desalination device.**
It must not be fabricated for drinking-water production or represented as
potable, safe, cheaper or able to deliver a specified quantity. The interstage
brine cascade, actual seals, heat and cooling system, and drinking-water
post-treatment remain to be designed and independently tested.

## Working files

- [P2 native assembly](HelioPure_Tower_P2_CONCEPT.SLDASM) and
  [P2 stage](HelioPure_Tower_Stage_P2.SLDASM).
- [P2 AP214 export](HelioPure_Tower_P2_CONCEPT_AP214.step),
  [tower view](views/tower_P2_iso.png), [stage view](views/stage_P2_iso.png),
  [feed manifold view](views/T-FEED-MANIFOLD-P2.png), and
  [reject manifold view](views/T-REJECT-MANIFOLD-P2.png).
- [Build plan](../../docs/PLAN-helio-tower.md),
  [native component inventory](TOWER_INVENTORY_P2.json),
  [preliminary mass/heat/channel screen](tower_sizing_screen.json),
  [P2 network screen](hydraulic_network_screen.json),
  [modeled flow chart](views/p2_flow_screen.png),
  [manifold geometry screen](parallel_manifold_screen.json), and
  [Lean coordinate certificate](tower_layout_certificate.lean).
- [Earlier tower concept status](BOM_AND_BUILD_STATUS.md) and
  [independent Halo80 checkpoint](../checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md).

P2 has a nominal 340 mm footprint diameter and 1,069 mm height. The top vessel
is raw seawater feed; the single intended product reservoir is at the bottom.
The model has 528 part instances from 36 distinct native part files, plus eight
stage-subassembly instances. All components are fixed; there are no mechanical
mates. The inherited 80-distinct-design goal remains open. Color, densities,
wick and membrane are conceptual envelopes and are not qualified materials.

## Modeled paths and their limits

Within each stage the **intended** path is: feed main opening → upper feed
manifold → seven inlet tubes → cell grooves and wick → seven outlet tubes →
lower reject manifold → reject main opening. The two nominal manifold networks
are actual 6 mm-wide, 2 mm-deep cuts in separate plates. The upper plate has
through-holes for the outlets, and the lower plate has a separate feed bypass.
These are open geometry at nominal contacts, not proven watertight channels.

The 14 cell tubes have 1.2 mm nominal bores; the holes in the cells are 2 mm
and the tube outside diameter is 1.9 mm. The resulting 0.05 mm radial gap at
each cell bore is **unsealed**. A 1 mm-thick perforated gasket-sheet envelope
is present at the bed, but material, compression, retainers, plate-to-plate
seals and tolerances have not been designed. The modeled channel comes within
about 0.8 mm of the plate edge and the groove leaves a 1 mm bottom web; strength,
manufacturing, corrosion and leaks need verification or redesign.

The condensate column has a 1 mm bore, nominally aligned tube ends and a side
window at each gutter. Clearance around the column in plate holes, tube-end
joints, venting, scaling, flow capacity and separation from brine are not
resolved. It is not a verified clean-water line. The top feed tank, the eight
brine outlets and the eight stage-feed ports are **not connected into a
downward cascade**; no water path from the raw feed to a brine drain exists yet.
The currently located ports sit near the thermal ring of the adjacent layer,
so simply drawing straight connectors would intersect or bypass other parts.

## Current bill of material

| Part file | Quantity | Role / current qualification |
|---|---:|---|
| T-FOOTPRINT-BASE | 1 | Footprint, stability untested |
| T-PRODUCT-TANK; T-PRODUCT-TANK-LID | 1 each | Bottom tank and lid; outlet and sanitary sealing absent |
| T-THERMAL-BASE-ENVELOPE; T-THERMAL-BASE-DECK | 1 each | Heat equipment envelope and deck; no heater inside |
| T-CLEAN-TANK-DOWNCOMER | 1 | 1 mm bore connection concept, not sealed |
| T-FEED-TANK; T-FEED-TANK-LID | 1 each | Raw-water vessel and cover; source lift and pretreatment absent |
| T-STAGE-BED; T-STAGE-RIM | 8 each | Stage support and wall, connections unsealed |
| T-FEED-MANIFOLD-P2; T-REJECT-MANIFOLD-P2; T-MANIFOLD-BACK-COVER-P2 | 8 each | Real parallel manifolds; sealing and process routing unverified |
| T-PORT-GASKET-PLATE-P2 | 8 | Perforated gasket envelope, no compression design |
| T-PORT-TUBE-1-P2 through T-PORT-TUBE-7-P2 | 16 of each design | Two nominally hollow cell tubes per cell |
| T-HEX-MICROCELL | 56 | Actual grooves, headers and ports |
| T-STEP-SUPPORT-2MM / 4MM / 6MM / 8MM / 10MM / 12MM | 8 of each | Cell height steps |
| T-WICK-ENVELOPE; T-MEMBRANE-ENVELOPE; T-EDGE-SEAL; T-MEMBRANE-CLAMP | 56 each | Unvalidated porous and sealing envelopes |
| T-CONDENSER-PLATE; T-CONDENSATE-GUTTER; T-THERMAL-RING; T-CONDENSATE-DOWNCOMER-P2 | 8 each | Heat-transfer and product-column concepts |

## Engineering and verification evidence

- SolidWorks rebuilt the native tower and reported zero overlapping solid
  pairs at the stage level and among top-level tower components. Top-level
  checks treat subassemblies as components; stage internals were checked
  separately. Touching faces are not treated as interferences.
- The native inventory reports 528 part instances, 36 distinct part files,
  eight stage instances, no suppressed or missing references, and no external
  references. SolidWorks initially reopened components lightweight; they were
  resolved before the final inventory and geometry check. These checks establish
  file and geometry status, not a seal or functional water path.
- The STEP header identifies AP214. A SolidWorks reimport showed 16 top-level
  components and the expected 340 × 1,069 × 340 mm bounding box, with zero
  reported top-level solid overlaps. This is a geometry/export check only.
- For a constant 5 L/hour feed in one idealized stage, the laminar network
  screen predicts about 220 Pa (21.8 mm seawater head) and 0.52–0.93 L/hour
  across individual cells. It omits entry and exit losses, leakage, air,
  changes in salinity/temperature, evaporation, wick bypass and scaling.
  A hypothetical passive restriction could equalize the ideal flows at about
  28 mm head, but it is **not in the CAD** and the small passages may clog.
  The 73 mm stage pitch is not evidence of sufficient available head in the
  real device.
- At the provisional 10 L/day product and 25% recovery assumptions, 40 L/day
  feed and 30 L/day brine follow from mass balance. A hypothetical 500 W heater
  for eight hours requires gain-output ratio at least 1.70 before sensible
  heat and losses. P2 has no validated heat-recovery path, heater or cooling
  sink. The manifold stack may impede interstage heat transfer.
- The Lean certificate checks supplied cell-center coordinates only; it does
  not prove CAD conformance, water transport, separation, yield or safety.

## Next required work

1. Develop sealed, serviceable interstage feed and reject connectors around
   the thermal ring, a top-feed connection, controlled overflow and a separate
   brine outlet. Solve the complete hydraulic network including unequal stage
   flow, entry/exit losses, air and fouling; prototype and pressure-test it.
2. Redesign plate and cell-port seals and product piping. Select actual wick
   and hydrophobic membrane materials, specify pore and liquid-entry properties,
   retainers and cleanable modules, and validate wetting and salt carryover.
3. Engineer continuous heat-transfer interfaces, heating and terminal cooling,
   corrosion-resistant materials, thermal insulation and controls. Test energy
   consumption, yield and fouling. No gain-output or cost claim is established.
4. Add raw-water pretreatment, reject disposal, off-spec diversion, product
   tank outlet, level controls, disinfection, remineralization and a
   source-specific testing plan, then obtain independent water-quality and
   electrical/structural reviews before any drinking-water use.
