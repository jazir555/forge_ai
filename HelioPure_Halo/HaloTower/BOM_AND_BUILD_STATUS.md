# HelioPure Tower — concept build status

**Superseded working concept:** see the current
[P2 build status](P2_BOM_AND_BUILD_STATUS.md) and P2 native assembly. This
file records the earlier 25-design concept and its checks.

**This is an incomplete engineering concept. It is not a desalination device,
is not ready to fabricate, and must not be used to produce drinking water.**
It does not yet contain a complete gravity cascade, a verified salt barrier,
a heat source, terminal cooling, a sealed product path or drinking-water
post-treatment. No yield, water quality or cost advantage has been established.

## Files and current CAD

- [Native tower concept](HelioPure_Tower_CONCEPT.SLDASM), containing eight
  instances of [the stage assembly](HelioPure_Tower_Stage.SLDASM).
- [Open stage detail](HelioPure_Tower_Stage_Detail.SLDASM),
  [tower image](views/tower_concept_iso.png),
  [stage image](views/stage_detail_iso.png), and
  [actual microchannel detail](views/microcell_top.png).
- [AP214 STEP concept](HelioPure_Tower_CONCEPT_AP214.step),
  [live component inventory](TOWER_INVENTORY.json),
  [sizing screen](tower_sizing_screen.json), and
  [build plan](../../docs/PLAN-helio-tower.md).
- Prior design: [independent Halo80 checkpoint](../checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md).

The concept is approximately 340 mm in diameter at the foot and 1,005 mm tall.
Its top vessel is a **raw feed vessel**; its single intended product-collection
vessel is at the bottom. At each layer, seven 72 mm-across hexagonal cells sit
on 0–12 mm stepped supports. Each cell has four physical 1.2 × 0.8 × 45 mm
grooves, headers and 2 mm ports. The membrane, wick, clamp and edge seal are
distinct simplified CAD bodies. A sloping condenser, annular gutter and small
downcomer illustrate an intended route for condensate.

The nominal eight-layer CAD contains **384 part instances from 25 distinct part
files**, plus eight stage-subassembly instances. The previous 80-distinct-part
goal remains open for the new tower. All components are fixed in position;
there are no mechanical mates or fastener designs establishing assembly loads.
The visual colors, densities and transparent pieces are placeholders, not
validated material or food-contact specifications.

## Current bill of material

| Part file | Quantity | Role / qualification |
|---|---:|---|
| T-FOOTPRINT-BASE | 1 | Footprint; stability not assessed |
| T-PRODUCT-TANK; T-PRODUCT-TANK-LID | 1 each | Bottom tank and cover; outlet and sanitary sealing absent |
| T-THERMAL-BASE-ENVELOPE; T-THERMAL-BASE-DECK | 1 each | Space and support only; no heater or electrical design |
| T-CLEAN-TANK-DOWNCOMER | 1 | Unsealed 1 mm bore layout placeholder |
| T-FEED-TANK; T-FEED-TANK-LID | 1 each | Top raw-feed tank; supply, fill and pretreatment absent |
| T-STAGE-BED; T-STAGE-RIM | 8 each | Stage support and transparent wall; joints not sealed |
| T-HEX-MICROCELL | 56 | Cell with real grooves, headers and ports |
| T-STEP-SUPPORT-2MM / 4MM / 6MM / 8MM / 10MM / 12MM | 8 of each | Cell height steps; retainers and strength not designed |
| T-WICK-ENVELOPE; T-MEMBRANE-ENVELOPE | 56 each | Solid envelopes; real porous materials not specified |
| T-EDGE-SEAL; T-MEMBRANE-CLAMP | 56 each | Geometric edge interfaces; compression/fastening unproven |
| T-CONDENSER-PLATE; T-CONDENSATE-GUTTER; T-THERMAL-RING | 8 each | Heat-transfer and collection concept; performance unproven |
| T-CONDENSATE-DOWNCOMER | 8 | Unsealed 1 mm bore and unprotected interstage falls |

## Checks completed

1. SolidWorks rebuilt the concept, and its interference tool reported zero
   overlapping solid pairs for the reusable stage and for the tower's
   top-level components. The tool treats subassemblies as components in the
   top-level run; the stage was also checked separately. Face contact does not
   count as overlap and no test establishes seals, structural support or flow.
2. The live native inventory found 384 part instances, 25 distinct part files,
   eight stage instances, no suppressed or missing references, and all
   references inside this tower project.
3. The STEP header identifies AP214. A SolidWorks reimport returned 16
   top-level components, a 340 × 1,005 × 340 mm bounding box, and no detected
   top-level solid overlap. This is not validation of fluid or thermal behavior.
4. [Lean 4 coordinate checks](tower_layout_certificate.lean) were compiled
   with Lean 4.34.1 and no theorem axioms. They check seven supplied center
   coordinates, a minimum center separation of 79.999 mm, and a maximum
   center radius of 80 mm. If each actual cell fits the specified 36 mm radius,
   this implies at least 7.999 mm of circle clearance. The theorem does not
   prove that the CAD matches these coordinates or establish water performance.
5. All 83 files in the independent Halo80 checkpoint's SHA-256 manifest matched
   after the checkpoint was created.

## Required design closure

- Route parallel feed and reject manifolds to all 14 cell ports per stage,
  then physically connect the stages in a downward brine cascade. Currently
  the holes are unconnected, and stepped cell positions alone do not create
  a waterfall. Seals at each opening, air handling, fouling and cleaning
  must be designed and tested. The top feed outlet does not yet connect to
  the cells.
- Replace the current downcomer sketch with a sealed, vented, cleanable
  condensate manifold. Its 1 mm bore, clearance around the tube, and open
  falls between stages are design risks. There is no established separation
  between saline and product pathways.
- Specify and test the wick and hydrophobic vapor barrier, including liquid
  entry pressure, salt carryover, volatilized contaminants, integrity after
  cleaning, and effective membrane area. The stage bed is presently a polymer
  placeholder, and the aluminum-density condenser/ring are material envelopes;
  their seawater compatibility and heat-transfer capacity are not established.
- Engineer source and waste connections, pretreatment, heat delivery and
  heat recovery, a terminal heat sink, controls, pressure relief,
  over-temperature and electrical protection, structure and maintenance access.
- Design off-spec diversion, storage, disinfection, remineralization and a
  monitoring/verification program appropriate to the actual source and local
  drinking-water requirements. Obtain independent laboratory results and
  professional review before any potable use.
- Establish measured production, heat consumption, rejection, fouling and
  lifetime cost against a specified comparable system. Neither the 10 L/day
  screening target nor a cheaper cost per liter is demonstrated.
