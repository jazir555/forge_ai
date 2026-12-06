# HelioPure Tower T5 — assembly and build status

**T5 is an engineering concept, not a finished or potable desalination
device.** It contains modeled flow paths and nominal joint envelopes. It has
not demonstrated seawater separation, water safety, output or lower cost.
Do not use it to produce drinking water or treat the CAD as fabrication-ready.

## Files and scope

- [T5 native assembly](HelioPure_Tower_T5_CONCEPT.SLDASM),
  [regular stage](HelioPure_Tower_Stage_T5.SLDASM),
  [top-stage variant](HelioPure_Tower_Stage_T5_TOP.SLDASM) and
  [AP214 export](HelioPure_Tower_T5_CONCEPT_AP214.step).
- [Tower isometric view](views/tower_T5_iso.png),
  [front view](views/tower_T5_front.png),
  [stage view](views/stage_T5_iso.png) and
  [top-stage view](views/stage_T5_top_iso.png).
- [Resolved native inventory](TOWER_INVENTORY_T5.json),
  [CAD verification evidence](T5_CAD_VERIFICATION.json),
  [T5 nominal-clearance screen](t5_clearance_screen.json),
  [product-line screen](product_line_t5_screen.json),
  [cascade coordinate certificate](tower_cascade_t5_certificate.lean) and
  [conditional capacity gate](stage_capacity_gate.json).
- [Editable economic assumptions](economics_example.json),
  [discounted-cost calculator](economics_screen.py) and
  [illustrative output](economics_screen_example.json).
- [Build plan](../../docs/PLAN-helio-tower.md),
  [earlier P3 status](P3_BOM_AND_BUILD_STATUS.md),
  [separate T4 shared-wall coupon](T4_COUPON_AND_TEST_PLAN.md),
  [Halo50 checkpoint](../checkpoints/Halo50_2026-12-04/), and
  [Halo80 checkpoint](../checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md).

The tower is nominally 340 mm in footprint diameter and 1,069 mm tall. The
resolved assembly contains **617 part instances from 46 distinct native part
files**, plus eight stage-subassembly instances. There are no suppressed or
lightweight component nodes and no missing or external references in the
captured inventory. All placements are fixed; mechanically meaningful mates,
fastening, tolerances and service clearances are not established. The earlier
goal of 80 distinct part designs remains open; part instances are not distinct
designs.

## What changed from P3

- Seven repeated stages and one top-stage variant form a vertical cascade.
  The seven honeycomb cells **within each stage are parallel**, at stepped
  elevations; the waterfall-like cascade is **between stages**, not an open
  serial waterfall through the seven cells. This distinction matters to the
  hydraulic model. The feed and reject plates have real channel cuts, and each
  cell has real microdistribution grooves. Those grooves do not remove dissolved
  sodium: proposed salt rejection requires evaporation, an intact vapor barrier
  and condensation.
- Three through-hole features at the stage feed entry were suppressed in the
  T5 feed, reject and back-cover parts to close a modeled downward bypass. At
  three sampled points SolidWorks found material through the formerly open
  lower stack, while a separate point in the feed groove was outside the feed
  plate material. This is a local geometry check, not proof of a sealed or
  continuous flow path. The intentional suppression applies to features, not
  assembly components.
- The 3.2 mm outside-diameter brine riser now reaches into the next cover or
  top feed tank. Annular sleeve envelopes fill the nominal 4.4 mm hole around
  it. A bottom tube and sleeve lead toward the modeled side waste channel;
  an external waste fitting and a disposal system remain absent.
- Two slotted product columns have a nominal **2.4 mm bore**, up from 1.0 mm,
  with sleeve/coupling envelopes and a shared bottom reservoir. The top-stage
  columns have modeled end plugs so their upper ends do not open into the raw
  feed tank. Sampled points on each lower-stage tube show the inward side slot
  open and the opposite side solid. Plug retention, column venting and cleanable
  joining remain undesigned.
- These sleeves, couplings and plugs are matching **nominal solid envelopes**,
  not qualified seals: no interference fit, compression, tolerances, adhesive,
  retention, material, pressure or aging behavior is specified. Cell-port
  tubes still have P3's unsealed nominal radial gaps. Zero overlap and coincident
  faces must never be interpreted as proof against brine-to-product leakage.

The narrow calculated radial clearances are approximately 0.9 mm between the
brine riser and gutter, 0.8 mm between a product gland and the thermal ring,
and 1.0 mm from a product opening to a gutter wall. These ideal geometric
values do not include manufacturing variation, thermal expansion or distortion.

## Bill of material, as modeled

| Files / groups | Quantity | Modeled role |
|---|---:|---|
| T-FOOTPRINT-BASE; T-PRODUCT-TANK; T5-PRODUCT-TANK-LID | 1 each | Base and single bottom product vessel |
| T5-THERMAL-BASE-ENVELOPE; T5-THERMAL-BASE-DECK | 1 each | Base cavity and nominal waste exit channel |
| T5-FEED-TANK; T-FEED-TANK-LID | 1 each | Top raw-feed vessel |
| T5-STAGE-BED; T5-PORT-GASKET-PLATE; T5-FEED-MANIFOLD; T5-REJECT-MANIFOLD; T5-MANIFOLD-BACK-COVER | 8 each | Stage beds and parallel feed/reject distribution |
| T-STAGE-RIM-P3; T-THERMAL-RING; T-CONDENSER-PLATE; T5-CONDENSATE-GUTTER-V2 | 8 each | Stage perimeter, conceptual heat interface and collection gutter |
| T-HEX-MICROCELL; T-WICK-ENVELOPE; T-MEMBRANE-ENVELOPE; T-EDGE-SEAL; T-MEMBRANE-CLAMP | 56 each | Seven cells per stage and unqualified layer envelopes |
| T-STEP-SUPPORT-2MM through 12MM, in 2 mm increments | 8 of each of 6 designs | Stepped cell supports |
| T-PORT-TUBE-1-P2 through T-PORT-TUBE-7-P2 | 16 of each of 7 designs | Cell feed and reject tubes |
| T5-BRINE-RISER; T5-PRODUCT-RISER | 8; 16 | Interstage brine and slotted product tubes |
| T5-GLAND-L1; L2; L3; L4; L5; L6; L12 | 16; 24; 2; 2; 8; 1; 16 | Nominal sleeve and coupling envelopes, not seals |
| T5-BRINE-BASE-TUBE; T5-PRODUCT-BASE-TUBE; T5-PRODUCT-END-PLUG | 1; 2; 2 | Bottom tube segments and top end plugs |

The [inventory](TOWER_INVENTORY_T5.json) is the authoritative per-file count.
Appearance and density values are visualization placeholders, not selected or
certified materials.

## Checks and their limits

- SolidWorks reported zero interfering solid pairs in the regular stage, the
  top-stage variant, the resolved native tower and the reimported STEP tower.
  Top-level checking treats subassemblies as components; the separate stage
  checks cover their internals. Surface contact is not interference.
- Sampled assembled points confirm an interstage brine sleeve and a product
  coupling occupy the intended annular region, the adjacent cover hole and
  a product bore are open at their sampled centers, and one top plug occupies
  its intended bore. Samples do not check all positions, mating pressures,
  hydraulic connectivity, or leakage.
- STEP header identifies AP214 / AUTOMOTIVE_DESIGN. Reimport returned 25
  top-level components and the expected 340 × 1,069 × 340 mm envelope. STEP
  import is a geometry exchange check, not a test of native history or process
  function.
- At an assumed 10 L/day over eight hours, equally split between two clean,
  fully filled 0.654 m lines, ideal laminar straight-tube pressure drop is
  about 4,626 Pa at 1.0 mm bore versus 139 Pa at 2.4 mm bore, a ratio of 33.2.
  Entrances, side inlets, venting, fouling, joints and distributed inflow are
  omitted. This is not measured output or a cost saving.
- The Lean cascade certificate checks supplied port/elevation arithmetic;
  the capacity-gate proof checks a simple inequality under declared area and
  flux caps. Neither formalizes the SolidWorks solids, actual transport,
  materials or water safety. See the build plan for the hypothetical inputs.

## Work still required

1. Develop and integrate a real shared-wall thermal stack. The separate T4
   coupon is not in T5; the inherited manifold/bed stack has not demonstrated
   heat reuse. Design the heater, heat sink, insulation, controls and reliefs.
2. Engineer retained, compressed, serviceable seals and joints for every
   brine, vapor and product interface. Resolve the cell-port gaps, plugged
   tops, clean-water vents, waste outlet, tank seams, fasteners and structural
   supports. Verify tolerances and thermal movement, then pressure/leak-test
   each circuit and cross-contamination barriers.
3. Specify seawater-compatible and drinking-water-contact materials, membrane,
   wick and pore properties. Test wetting, salt carryover, volatile contaminants,
   fouling, cleaning and durability. Add pretreatment and source-water lifting.
4. Add validated off-spec diversion, monitoring, post-treatment, product
   outlet, sanitation and appropriate concentrate disposal. Independently test
   water against the applicable local drinking-water requirements before use.
5. Measure yield, recovery and total energy over operating cycles, then compare
   full lifetime cost per liter to a defined alternative. The modeled 10 L/day
   and any commercial cost advantage remain targets, not findings. The economic
   calculator discounts annual production, electricity, entered recurring
   expenses and dated replacements, then computes cost and capital parity for a
   supplied comparator. Its checked-in inputs are illustrative, not quotations
   or measured data; replace them with site-specific evidence.
