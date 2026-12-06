# HelioPure Tower P3 — build status and bill of material

**P3 is an incomplete engineering concept, not a finished desalination
device.** It must not be fabricated for drinking-water production or
represented as potable, safe, cheaper or able to deliver a specified quantity.
The nominal fluid geometry now traces a gravity cascade, but the joints are
unsealed and its operation has not been demonstrated. Heating, cooling,
post-treatment, controls and independent water-quality verification are absent.

The separate [T4 shared-wall coupon and test plan](T4_COUPON_AND_TEST_PLAN.md)
explores a thinner heat-transfer interface. It is not integrated into P3.

## Working files

- [P3 native assembly](HelioPure_Tower_P3_CONCEPT.SLDASM) and
  [P3 stage](HelioPure_Tower_Stage_P3.SLDASM).
- [P3 AP214 export](HelioPure_Tower_P3_CONCEPT_AP214.step),
  [tower view](views/tower_P3_iso.png), [stage view](views/stage_P3_iso.png),
  [process schematic](views/p3_process_schematic.png),
  [feed manifold](views/T-FEED-MANIFOLD-P3.png),
  [reject manifold](views/T-REJECT-MANIFOLD-P3.png), and
  [concentrate outlet channel](views/p3_waste_outlet.png).
- [Build plan](../../docs/PLAN-helio-tower.md),
  [native component inventory](TOWER_INVENTORY_P3.json),
  [mass/heat/channel screen](tower_sizing_screen.json),
  [interstage thermal screen](thermal_bridge_screen.json),
  [idealized P3 hydraulic network](hydraulic_network_p3_screen.json),
  [modeled flow chart](views/p3_flow_screen.png),
  [manifold geometry screen](parallel_manifold_p3_screen.json),
  [cell layout certificate](tower_layout_certificate.lean), and
  [cascade coordinate certificate](tower_cascade_certificate.lean).
- [P2 build status](P2_BOM_AND_BUILD_STATUS.md) and
  [independent Halo80 checkpoint](../checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md).

P3 has a nominal 340 mm footprint diameter and 1,069 mm height. The top vessel
is raw feed; the single intended product-collection vessel is at the bottom.
It contains 545 part instances from 37 distinct native part files, plus eight
stage-subassembly instances. All components are fixed, with no mechanical
mates. The inherited 80-distinct-design goal remains open. Colors, densities,
wick and membrane are conceptual envelopes, not qualified materials.

## Modeled flow geometry and limitations

```mermaid
flowchart TD
  F[Top raw-feed tank] --> R[Upper stage brine riser]
  R --> M[Feed manifold]
  M --> H[Seven parallel honeycomb cells]
  H --> B[Reject manifold]
  B -->|Downward riser to next stage| M
  B -->|Bottom stage| W[Side concentrate outlet]
  H -. proposed vapor transport .-> C[Condenser and gutter]
  C -. proposed clean path .-> P[Two product columns]
  P -.-> T[Single bottom product tank]
```

This diagram describes intended paths, not operating equipment. Stages
alternate by 180°: each upper reject opening nominally aligns with the lower
stage's vertical brine riser. The top tank hole nominally aligns with the
uppermost riser. At the bottom, a hole through the support deck meets a real
side channel in the thermal-base envelope; an external waste fitting and
disposal system have not been designed.

The risers have 3.2 mm outer diameter in 3.4 mm holes. SolidWorks measured
**0.1 mm clearance** at a sampled interstage joint and at the top-tank joint;
these are open gaps, not seals. Cell-port tubes are 1.9 mm outside diameter in
2 mm cell bores, leaving another unsealed 0.05 mm radial clearance. Manifold
plate contacts, gasket compression, fastening, venting and controlled
overflow are not designed. A leak can contaminate the vapor or product side.

Each stage contains seven cells with four actual 1.2 × 0.8 × 45 mm grooves,
headers and ports. Distinct feed and reject plates have actual 6 × 2 mm
channel cuts. A 2-D screen finds positive nominal clearance from bypass holes
and about 7 mm to the outer plate edge, but the 1 mm plate floor, other local
wall thicknesses, corrosion, manufacturability and cleanability need review.
The porous wick and hydrophobic membrane are solid CAD envelopes: their
materials, pores, wetting, liquid-entry pressure and integrity remain unknown.

Two nominal 1 mm-bore product columns are aligned through the stages and enter
the same bottom tank. Each has a side window at the modeled gutter. Plate-hole
clearance, column joints, air locks, clogging and liquid carryover are not
resolved. The columns are not verified clean-water lines.

## Current bill of material

| Part file | Quantity | Role / current qualification |
|---|---:|---|
| T-FOOTPRINT-BASE | 1 | Footprint, stability untested |
| T-PRODUCT-TANK; T-PRODUCT-TANK-LID-P3 | 1 each | Bottom tank and lid; outlet and sanitary sealing absent |
| T-THERMAL-BASE-ENVELOPE-P3; T-THERMAL-BASE-DECK-P3 | 1 each | Heat envelope, deck and concentrate channel; heater and fitting absent |
| T-CLEAN-TANK-DOWNCOMER | 2 | Unsealed product-column entries |
| T-FEED-TANK-P3; T-FEED-TANK-LID | 1 each | Top raw-feed vessel; source lifting and pretreatment absent |
| T-STAGE-BED-P3; T-STAGE-RIM-P3 | 8 each | Stage supports and walls, connections unsealed |
| T-FEED-MANIFOLD-P3; T-REJECT-MANIFOLD-P3; T-MANIFOLD-BACK-COVER-P3 | 8 each | Parallel manifolds; sealing and hydraulic behavior unverified |
| T-BRINE-RISER-P3; T-PORT-GASKET-PLATE-P3 | 8 each | Vertical brine route and gasket envelope; joints unsealed |
| T-PORT-TUBE-1-P2 through T-PORT-TUBE-7-P2 | 16 of each design | Two hollow cell tubes per cell |
| T-HEX-MICROCELL | 56 | Grooves, headers and ports |
| T-STEP-SUPPORT-2MM / 4MM / 6MM / 8MM / 10MM / 12MM | 8 of each | Cell height steps |
| T-WICK-ENVELOPE; T-MEMBRANE-ENVELOPE; T-EDGE-SEAL; T-MEMBRANE-CLAMP | 56 each | Unvalidated porous and sealing envelopes |
| T-CONDENSER-PLATE; T-CONDENSATE-GUTTER-P3; T-THERMAL-RING | 8 each | Heat-transfer/condensate geometry, not validated |
| T-CONDENSATE-DOWNCOMER-P2 | 16 | Two slotted product-column segments per stage |

## Engineering and verification evidence

- SolidWorks reported zero overlapping solid pairs at the stage level and
  among top-level tower components. Top-level checks treat each subassembly as
  one component; stage internals were checked separately. Face contact does
  not count as interference and does not establish a working seal.
- Live native inventory reported 545 part instances, 37 distinct part files,
  eight stage instances, no suppressed or lightweight components, no missing
  references, and no references outside the tower project. Components were
  resolved after reopening before the final native geometry check.
- The export header identifies AP214. A SolidWorks reimport returned 17
  top-level components, the expected 340 × 1,069 × 340 mm bounding box and
  zero reported top-level solid overlaps. This is an export/geometry check,
  not a hydraulic or water-quality test.
- The two Lean 4.34.1 files compile without theorem axioms. They check the
  declared cell-center distances and seven alternating port/elevation matches.
  The proof inputs are supplied coordinates; they do not formalize CAD solids,
  fluid pressure, sealing, heat, water quality or structural behavior.
- At a hypothetical 5 L/hour feed per stage, the ideal laminar P3 network
  gives approximately 229 Pa (22.8 mm seawater head) and uneven cell flows of
  0.52–0.93 L/hour. One modeled 65 mm × 2.4 mm-bore riser adds about 122 Pa,
  for approximately 34.9 mm head through the modeled stage and riser. This
  omits entry/exit losses, leaks, air, evaporation, wick bypass, fouling and
  temperature/salinity changes; it is not a network validation or a guarantee
  that the 73 mm stage pitch is sufficient.
- At the provisional 10 L/day product and 25% recovery assumptions, ideal
  mass balance gives 40 L/day feed and 30 L/day brine. A hypothetical 500 W
  heater for eight hours requires a gain-output ratio at least 1.70 before
  sensible heat and losses. P3 has no validated heat-recovery path, heater or
  terminal cooling; the manifold stack may impede heat transfer.

## Required design closure

1. Design and compress all manifold, cell, brine-riser, tank and product-path
   seals; add fasteners and structural support. Engineer overflow, a waste
   connector, air handling and cleanable isolation. Pressure-test all paths
   separately and demonstrate that no brine can enter the product circuit.
2. Specify actual wick and hydrophobic membrane materials, retainers, pore and
   liquid-entry properties, and cleaning methods. Test wetting, membrane
   failure, scaling, aerosol/salt carryover and volatile contaminants.
3. Engineer continuous conductive interfaces, heating, terminal cooling,
   seawater-compatible materials, insulation, temperature and level controls,
   pressure relief and electrical safety. Measure heat consumption and yield.
4. Add source-water pretreatment, concentrate handling, off-spec diversion,
   a product-tank outlet, disinfection and remineralization. Obtain independent
   source-specific water-quality, structural and electrical review before any
   drinking-water use. Compare measured lifetime cost per liter against a
   specified alternative before claiming a cost advantage.
