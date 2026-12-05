# Halo80 — four-panel expansion

Status: **development concept**. The model contains 50 inherited core part
designs and 30 new panel part designs. Four instances of the same 68-part panel
surround the 117-part core, for 80 distinct native part files and 389 physical
part instances. No prototype, water yield, durability or production cost has
been measured.

## Operating concept

Each panel contains three geometric sorbent layers in a shallow tray, a sloped
transparent cover, a low-edge drip strip, a gutter with two sloped inserts, a
perforated strainer and a 5 mm outlet leading to its own vented collection
vessel. The central seven-cartridge harvester is retained. The intended batch
cycle exposes the sorbent to humid air with the covers removed, then closes the
covers for solar release and condensation. The cover-end panels, clips and
drip strip are separate fixed CAD components; their practical joining and the
cover-removal procedure still need engineering. The sensor is an optional
placeholder carried over from Halo50. The separate [capture-state view](views/halo80_capture_iso.png)
shows the four panel covers removed while the central cover remains fitted;
it is an illustration rather than a motion simulation.

The gel direction draws on the 2026 [pectin/graphene-oxide organogel study](https://www.nature.com/articles/s41467-026-71259-5).
The separation of capture, release and collection is inspired in part by the
[arXiv study of segregated hydrogel and liquid-desiccant functions](https://arxiv.org/abs/2310.04254).
This assembly uses a different batch solid-gel concept. Neither study's
reported rate establishes Halo80's yield, formulation, safety or cost.

## Modeled area and storage

Each panel has a 300 × 350 mm nominal projected aperture and a 278 × 342 mm gel
face. Two retainer strips cover 4 mm of the gel's width, leaving 274 × 342 mm
exposed in the nominal model. Adding the central unit gives **0.4033 m² exposed
gel** and **0.5004 m² gross projected aperture**, approximately 14.15 and 6.22
times the corresponding Halo50 areas. These are geometric comparisons; shadows,
orientation, cover absorption and air access are not included. Each panel
vessel has approximately 0.741 L of geometric cavity before accounting for
fitting displacement or a fill margin.

With 4.5 kWh/m²/day incident on the projected aperture and 2.45 MJ/L latent
heat, converting all incident solar energy into vapor latent heat gives an
idealized **3.31 L/day**. This omits all losses and is not a yield prediction or
an absolute limit if environmental heat contributes. [analyze_scale.py](analyze_scale.py)
generates the [calculation record](scale_analysis.json).

## Cost sensitivity

An illustrative comparison assumes 20% solar-to-latent conversion for both
models, $75 initial cost and $10/year maintenance for Halo50, and twice those
costs for Halo80. With the same five-year life, 8% discount rate and 80%
availability, the calculation gives approximately $0.93/L versus $0.30/L, or
68% less for Halo80 **if all of those unmeasured assumptions hold**. It assumes
output scales with aperture and omits treatment and other service costs. The 389
instances make assembly labor and part consolidation significant risks.

A 2023 [solar-desiccant experiment](https://www.sciencedirect.com/science/article/pii/S0360544223004565)
reported an estimated $0.21/L under its own conditions. To reach half that value,
$0.105/L, the hypothetical Halo80 cost case would need about 1.88 L per operating
day, or 57% of the solar-only ideal above. The study and this example differ in
climate, scale and cost boundaries, so this is a screening challenge rather than
a fair competitor comparison. The requested substantial cost advantage remains
unproven.

## Geometry, mathematics and remaining gates

The panel and full native assembly rebuilt with zero reported solid interference
pairs. The AP214 export reimported as 121 top-level components with the same
1226 × 493 × 1126 mm bounding box and no reported solid overlaps. A modeled
mounting insert contacts the underside of the base at each of eight panel
fastener locations. The panel uses recessed screws and insert envelopes at its
four feet. All components are fixed at nominal positions without mates. See the
[bill of materials](BOM_AND_BUILD_STATUS.md) and [CAD record](CAD_VERIFICATION.json).

The independent [Lean certificate](layout_certificate.lean) checks disjoint
projected gel envelopes for the four panel transforms and the central gel
envelope. It also checks conditional integer area inequalities; it does not
formalize π, prove a global optimum or predict yield. The [snapshot checker](verify_and_bom.py)
compares the logged native transforms with the panel manifest. The original
Halo50 layout was informed by [OpenAI's 2026 planar packing work](https://github.com/openai/math/blob/main/lean/docs/090.md);
that result does not certify this finite device's heat or mass transfer.

The M4 threads, captive-insert retention, post-to-saddle clamping, cover joining,
spring clips, seals, membranes and hanger remain unqualified. Touching and
clearance in CAD do not prove load transfer or sealing. Test the structure,
venting, condensate drainage, sorbent performance, weather resistance, water
quality and actual lifecycle costs using the [prototype test plan](PROTOTYPE_TEST_PLAN.md).
Collected condensate must not be assumed potable.

The independent pre-expansion checkpoint is
[`../checkpoints/Halo50_2026-12-04/native/CP50_HelioPure_Halo50.SLDASM`](../checkpoints/Halo50_2026-12-04/native/CP50_HelioPure_Halo50.SLDASM).
