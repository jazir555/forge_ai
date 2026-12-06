# Plan: HelioPure Tower — gravity-fed seawater distillation

**Status: design and CAD build in progress.** The intended application is
seawater to household drinking water. This plan is not a certified treatment
specification and no tower performance or water quality has been demonstrated.
The current [T5 tower assembly](../HelioPure_Halo/HaloTower/HelioPure_Tower_T5_CONCEPT.SLDASM)
is a concept, not a build-ready or potable device.
The independent [Halo80 checkpoint](../HelioPure_Halo/checkpoints/Halo80_2026-12-04_pre_tower/CHECKPOINT.md)
preserves the preceding atmospheric-water assembly.

## Design objective and physical principle

Build one vertical all-in-one tower with a top raw-seawater feed, a stack of
reusable seven-cell honeycomb modules, and one enclosed product reservoir at the
bottom. Feed water moves down alternating, stepped channels by gravity. Each
stage spreads saline water across fine distribution grooves and a wetting layer;
a vapor-selective barrier and an isolated condenser provide the desalination
barrier. Distillate flows down a **separate** clean-water manifold to the bottom
reservoir. Concentrated brine follows a separate drain to an external, appropriate
disposal point. The salt path must never join the product path.

The grooves distribute flow and can shorten transport distances; they do **not**
by themselves reject dissolved sodium. The proposed salt separation is evaporation
and condensation, with a hydrophobic vapor barrier and droplet control to reduce
liquid carryover. Membrane wetting, leaks, aerosols and volatile contaminants can
defeat that separation. Gravity circulates the feed inside the tower, but feed
must be raised to the top and heat and cooling are still required. A meter of
seawater head is only about 0.10 bar; seawater reverse osmosis typically uses
roughly 55–69 bar, so a gravity-only RO cartridge would not meet this application.
[US DOE desalination overview](https://www.energy.gov/cmei/ito/desalination-basics),
[DOE pressure comparison](https://www.energy.gov/sites/default/files/2019/09/f66/73355-7.pdf).

The geometry is informed by published work on [salt-rejecting passive solar
distillation](https://arxiv.org/abs/2305.09853), [multistage heat reuse](https://www.nature.com/articles/s41467-025-64897-8)
and [multicellular salt-management architecture](https://www.nature.com/articles/s41467-026-75913-w).
These are inspiration and research evidence, not performance specifications for
the tower. The prior Halo80 proof checks projected regions in the previous
assembly; it does not prove this tower's packing or performance. A new,
[machine-checked coordinate certificate](../HelioPure_Halo/HaloTower/tower_layout_certificate.lean)
checks the seven tower cell centers, and a separate
[cascade certificate](../HelioPure_Halo/HaloTower/tower_cascade_certificate.lean)
checks the supplied alternating port positions and elevations. They do not
formalize SolidWorks geometry, seals, fluid paths, heat transfer, sodium
rejection or safety.

The [T5 cascade certificate](../HelioPure_Halo/HaloTower/tower_cascade_t5_certificate.lean)
checks the updated nominal port and coupling coordinates. A separate
[capacity-bound proof](../HelioPure_Halo/HaloTower/stage_capacity_gate.lean)
uses a small primal/dual-style linear bound, with the checked assumptions and
calculation in [stage_capacity_gate.json](../HelioPure_Halo/HaloTower/stage_capacity_gate.json).
This use of checkable optimization certificates is informed by the approach in
OpenAI's [2026 linear-programming research release](https://github.com/openai/math/blob/main/preprints/Strongly-polynomial-linear-programming-November-24-2026/README.md).
The tower's inequality is elementary and independently implemented; it does
not implement or depend on that paper's algorithm or demonstrate that the
research result improves this device. Research releases may require independent
review. Lean 4.34.1 checks the capacity proof using its standard `propext` and
`Quot.sound` axioms. No certificate proves an input flux bound or physical claim.

## Preliminary design case

Use **10 L/day of product** as a provisional household drinking-water design
target, not a claim that this meets all household needs. Screen against feed at
35 g/L total salt and 10,500 mg/L sodium, with 25% water recovery. Under an
assumed 99.9% salt and sodium rejection, the ideal mass balance is:

| Quantity | Conditional value |
|---|---:|
| Raw seawater | 40 L/day |
| Product | 10 L/day |
| Brine reject | 30 L/day |
| Brine total salt | about 46.7 g/L |
| Product sodium | 10.5 mg/L if the sodium target is actually met |

The feed composition, recovery and rejection are assumptions to test. Sodium
alone does not determine whether water is safe. Feed pretreatment, barrier
integrity, microbes, volatile chemicals, boron, product storage, remineralization
and disinfection require a source-specific water-safety design and independent
testing. [WHO desalination safety guidance](https://www.who.int/publications/i/item/WHO-HSE-WSH-11.03).

For an illustrative 500 W heater operating eight hours, the heat input is
14.4 MJ/day. Ten liters of vaporization at an assumed 2.45 MJ/L entails 24.5 MJ
of latent transfer, so an effective gain-output ratio of at least **1.70** is
needed before sensible heat and other losses. This requires measured heat reuse;
an eight-layer drawing is not evidence that the tower achieves it. A hypothetical
1 m² collector receiving 4.5 kWh/m²/day and delivering 65% as useful heat would
require a ratio of at least 2.33 before losses. The heater, collector and cooling
requirements must be engineered to the actual site. A compact tower's top area
alone must not be treated as a 1 m² solar collector.

For an **illustrative**, not quoted, $0.15/kWh electricity tariff, the same
500 W electric heater for eight hours uses 4 kWh and costs $0.60/day. If it
actually produced 10 L/day, heating alone would cost $0.06/L; actual output is
unproven and all other equipment, cooling, service and disposal costs are
excluded. A waste-heat or solar supply would need its own site-specific cost
and availability accounting.

The modeled top feed vessel has about 11.9 L of gross geometric capacity; the
bottom product vessel has about 14.6 L before allowances for headspace, outlets
and usable volume. At 40 L/day of feed, the top vessel would require at least
3.37 full-volume equivalents per day, plus a way to lift or supply the source
water. The usability and energy cost of filling are not yet engineered.

The actual channel and header openings expose approximately 0.0258 m² over
56 cells. If that were the only wet membrane area, the 10 L/day target over
eight hours would require about 48.4 L/m²/hour. A proposed porous wick under
each membrane could spread water across up to about 0.149 m² in total, lowering
the required flux to about 8.4 L/m²/hour **if fully wet and active**. Neither
wetting nor vapor flux is demonstrated. The CAD wick and membrane are solid
envelopes; their pores, transport properties and liquid-entry pressure are
not represented.

As a conditional example, if each of the eight stages were independently
shown never to exceed 5 L/m²/hour over its operating area, and each of its
seven cell areas were at most 2,661 mm², then eight hours of operation would
produce at most 5.96064 L/day. A 10 L/day target would be impossible under
those assumed limits. The flux value is hypothetical, not a measurement; the
argument is a screening gate for future measurements, not a prediction that
this design can or cannot achieve its target. With those upper areas and equal
flux, the target requires at least 8.39 L/m²/hour before other losses.

### Interstage heat-transfer gate

[thermal_bridge_screen.json](../HelioPure_Halo/HaloTower/thermal_bridge_screen.json)
compares simplified one-dimensional paths. If 10 L is produced in eight active
hours equally across eight stages, each stage handles roughly 106 W of latent
heat. P3 places about 13 mm of manifold/bed/gasket geometry between the
lower condenser's edge ring and the next layer's cell surfaces. The actual
materials and conductivities have not been selected. For illustration only,
if all that stack had conductivity 0.2 W/m/K and heat were spread ideally
over an entire 125 mm-radius disk, the stack alone would imply about 141 °C of
temperature drop at 106 W. A 1-D calculation using only the edge-ring contact
area gives a much larger value. Neither number models other heat paths, real
contact, spreading or convection, and neither is a prediction of actual output;
the comparison is a reason to redesign and measure this interface.

Develop a **shared-wall interface**: the lower stage's condensate contacts
one side of a thin, salt-tight wall while the upper stage's saline wick and
distribution mat contact the other. A published three-stage device uses a
shared conductive sheet between a condenser and the next feed chamber;
another recent multistage study combines evaporation and condensation heat
transfer in adjacent layers. These are research precedents, not validation of
this tower or a license to use the cited material in drinking water.
[Shared-wall experiment](https://www.nature.com/articles/s41545-022-00192-z),
[2026 multistage study](https://pubs.rsc.org/en/content/articlehtml/2026/ta/d5ta08988c).
For the seven nominal wick footprints, an ideal 0.3 mm wall plus 0.2 mm mat
backing, both assumed at 0.2 W/m/K, gives about 14.3 °C of wall-plus-backing
drop at the same illustrative duty; a wall assumed at 10 W/m/K gives about
5.9 °C including the 0.2 W/m/K backing. These exclude all other losses and
do not select a material or establish that an eight-stage stack will work.

## Intended architecture

```mermaid
flowchart TD
    F[Top seawater feed] --> P[Coarse and fine pretreatment]
    P --> S[Eight gravity-fed honeycomb layers]
    S --> B[Concentrated brine drain]
    H[Controlled heat input] --> S
    S -->|Water vapor| C[Isolated condensers and cooling]
    C -->|Condensate only| D[Off-spec diversion and post-treatment]
    D --> T[Bottom product reservoir]
```

The drawing is a process concept, not a verified piping and instrumentation
diagram. The product manifold must remain physically separate from brine.

1. **Feed and pretreatment:** refillable top feed vessel, removable coarse screen,
   replaceable fine prefilter, air break, level/overflow control and accessible
   service isolation. These elements protect the process; they are not sodium filters.
2. **Layer-cake core:** eight nominal stages, each with seven hexagonal cells in
   the established center-plus-six arrangement. Feed should be distributed to
   the seven cells **in parallel**, then cascade down to the next stage. The
   cell surfaces are stepped by 2 mm and T5 stages by 73 mm. Each stage now
   has separate modeled feed and reject channels and hollow cell-port tubes.
   Alternating stage rotations align the modeled interstage brine risers; a
   bottom side channel represents the concentrate exit. T5 adds nominal
   annular sleeves around the brine risers and closes three through-hole
   bypasses, but these are not engineered or validated seals. Cell-port gaps,
   overflow controls and disposal fittings remain unresolved. Each stage needs a separately sealed brine boundary,
   cleanable surfaces and a drainable vapor space. Stage count is a design
   variable until the thermal balance is proven.
3. **Microfluidic distribution:** four nominal 1.2 mm-wide × 0.8 mm-deep grooves
   in each reusable cell, with protected inlet and outlet distribution. These are
   proposed **actual CAD grooves**, not a nanoscale-selective membrane model.
   An equal-flow, fully developed closed-channel screen for 28 parallel 45 mm
   grooves at the assumed feed rate gives about 83 Pa (8.2 mm of seawater head)
   per stage. In contrast, seven identical cells in series at the same flow
   would need about 4,051 Pa, or 403 mm of head, for the straight channels alone;
   the 12 mm total step across cells cannot supply it. This rules out assuming
   a seven-cell serial path will meet the target. Both estimates exclude
   manifolds, bends, partial wetting, unequal distribution and fouling; the
   complete hydraulic design is unverified. An idealized resistance-network
   calculation for the P3 manifolds, 14 port sleeves and seven cells at 5 L/hour
   predicts approximately 22.8 mm of seawater head and unequal cell flows of
   0.52–0.93 L/hour. The least-flowing cell receives about 56% of the most-
   flowing cell. Adding one ideal 65 mm interstage riser gives about 34.9 mm
   of head for the modeled parts. A hypothetical passive balancing screen
   increases stage head to roughly 28.9 mm before the riser; the restrictions
   are not modeled or validated and could clog. These estimates omit leaks,
   wick bypass, inlet/exit losses, air, bends, scaling and joint losses. See the
   [network calculation](../HelioPure_Halo/HaloTower/hydraulic_network_p3_screen.json).
4. **Thermal separation:** a controllable, isolated heat-input module and
   adjacent vapor/condenser layers intended to transfer condensation heat to
   the next stage. Model real, continuous heat-transfer interfaces and separate
   brine, vapor and distillate channels. The current polymer bed and ring contact
   and the intervening manifold layers are layout placeholders, not evidence
   of adequate heat transfer to the next stage. The current polymer-like stack
   may impede heat reuse and needs a real conductive path, thermal model and
   material selection. Provide a terminal heat sink, thermal
   insulation, pressure relief and over-temperature protection. Any electric
   components require an appropriately certified wet-location design.
5. **Product train:** independent condensate gutters and manifold, normally
   diverting off-spec product away from the clean tank, with conductivity and
   temperature monitoring. Conductivity is an operational salt indicator, not
   a complete safety test. Specify validated post-treatment and remineralization
   only after feed and product testing; do not mix raw seawater into product.
6. **Waste and service:** isolated brine drain, removable scaling-prone modules,
   clean-in-place access, replaceable seals and safe handling of concentrate.
   Disposal must suit the site and local requirements.

## CAD build sequence

- **Current T5 concept:** the `HelioPure_Halo/HaloTower/` project has a
  native eight-stage assembly, real cell grooves and ports, stepped supports,
  separate feed/reject manifold plates and cell tubes, aligned interstage
  brine risers with nominal sleeves, conceptual wick/membrane/edge seals,
  condensers and two larger slotted product-column concepts, a top feed vessel
  and one bottom product vessel. Current placements are
  fixed, not mechanically mated. SolidWorks reports no overlapping solids,
  which does not establish a leak-tight or functional assembly. See
  [T5 build status](../HelioPure_Halo/HaloTower/T5_BOM_AND_BUILD_STATUS.md)
  for its 617 part instances, 46 distinct part files and exact limitations.
- **Complete the fluid paths:** seal the two modeled parallel-cell manifolds,
  cell-port interfaces, feed-tank and interstage riser joints. T5 models
  matching 3.2 mm risers and 4.4 mm outer-diameter sleeve envelopes; these have
  no specified retention, material, tolerance or compression and are not
  qualified seals. Add controlled overflow, a waste fitting and safe concentrate
  disposal, air handling, and service access. The 2.4 mm-bore product columns
  have nominal couplers, gutter windows and top plugs, but need a vented,
  cleanable, retained and pressure-tested design. Do not treat the geometry as
  an isolated potable path.
- **Complete separation and heat recovery:** specify actual wick and hydrophobic
  membrane materials, perimeter compression and leak tests; develop and test
  the [thin shared-wall coupon](../HelioPure_Halo/HaloTower/T4_COUPON_AND_TEST_PLAN.md)
  before redesigning the whole stage stack. The coupon is a separate,
  unvalidated interface concept, not part of T5. Resolve
  condensation drainage, brine distribution, mechanical support and sealed
  interfaces on opposite sides of the wall. Design a heat source, terminal cooling, controls, guards,
  reliefs and cleaning. Verify that materials tolerate seawater, temperature,
  cleaning chemistry and intended contact with drinking water.
- **Complete service and commercial design:** add pretreatment, source-feed
  lifting, concentrate handling, off-spec diversion, post-treatment, tank outlet,
  level controls, food-contact components, fasteners and structural support.
  Model maintenance clearances and estimate product cost using measured output.
  Use the inherited 80-distinct-part goal for meaningful designs and reusable
  hardware, not decorative part-count padding.
- **Verify releases:** check native references, interferences, critical contacts,
  seals, gravity elevations, service access and STEP reimport. Document fixed
  versus mated components and every simplified or omitted geometry.

T5 has passed native stage and tower interference checks, a resolved-reference
inventory and AP214 reimport. Sampled sleeve, bore, plug, manifold and slot
points agree with the intended local geometry. These checks do not establish
watertightness, thermal performance or drinking-water safety. A simplified
product-line calculation suggests a 33.2-fold lower ideal straight-tube
pressure drop than P3's 1.0 mm bore at the same assumed flow and length; it
does not account for air, entries, fouling, distributed inflow or joints.

## Release gates and calculations

[analyze_tower.py](../HelioPure_Halo/HaloTower/analyze_tower.py) generates the
[mass, heat and channel screen](../HelioPure_Halo/HaloTower/tower_sizing_screen.json).
Before any performance or drinking-water claim, test stage heat balance and
actual gain-output ratio, 24-hour yield, sodium and other contaminant rejection,
water quality, hydraulic distribution, fouling, membrane wetting, brine disposal,
cleaning, structure, electrical safety and lifetime cost. A qualified water
professional must define the applicable site-specific treatment and verification.
For commercial viability compare measured lifetime cost per liter against a
specified alternative, including capital, energy, maintenance, membrane
replacement, source-water lifting, brine disposal, testing and labor. No lower
cost or output claim is established by the present concept. The editable
[economic example](../HelioPure_Halo/HaloTower/economics_example.json) and
[discounted-cost screen](../HelioPure_Halo/HaloTower/economics_screen.py)
show how yield affects cost and how to calculate the maximum initial capital
that reaches parity with a supplied comparator. The checked-in values are
illustrations only: they are neither quotations nor evidence of actual yield,
safe water, lifetime cost, or a cost advantage.
