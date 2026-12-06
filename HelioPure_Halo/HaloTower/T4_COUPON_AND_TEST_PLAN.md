# T4 shared-wall coupon — concept and test plan

**This coupon is an unvalidated CAD concept, not a functioning desalination
device or a drinking-water treatment system.** It is separate from, and has
not been integrated into, the P3 tower. A qualified team must design the test
fixture, materials, retaining hardware, monitoring and safety controls before
physical testing.

## Purpose and files

P3's modeled condenser-to-next-stage path crosses about 13 mm of unselected
manifold, bed and gasket material. This coupon explores placing the condensate
surface and the saline distribution mat on opposite sides of a much thinner,
continuous wall. A published multistage experiment uses a common conductive
sheet between a condensation chamber and the next feed chamber. The coupon
does not copy that device or establish its performance. [Research precedent](https://www.nature.com/articles/s41545-022-00192-z).

- [Assembled coupon](HelioPure_Tower_T4_Heat_Coupon.SLDASM),
  [AP214 export](HelioPure_Tower_T4_Heat_Coupon_AP214.step),
  [assembled view](views/T4_coupon_iso.png),
  [exploded view](views/T4_coupon_exploded.png), and
  [microchannel face](views/T4_coupon_mat_face.png).
- [Clamped coupon concept](HelioPure_Tower_T4_Clamped_Coupon.SLDASM),
  [clamped AP214 export](HelioPure_Tower_T4_Clamped_Coupon_AP214.step),
  [clamped view](views/T4_clamped_coupon_iso.png), and
  [component inventory](T4_CLAMP_INVENTORY.json).
- [Exploded native assembly](HelioPure_Tower_T4_Coupon_Exploded.SLDASM) is
  a visual aid with deliberately separated parts, not an operating assembly.
- [Thermal screen](thermal_bridge_screen.json),
  [nominal channel-geometry screen](t4_coupon_geometry_screen.json),
  [tower build plan](../../docs/PLAN-helio-tower.md), and
  [P3 tower status](P3_BOM_AND_BUILD_STATUS.md).

The assembled native coupon contains eight fixed component instances: an open
hexagonal condensate-frame envelope, a 0.7 mm perimeter seal envelope, an
unperforated 0.3 mm shared wall, a 1.0 mm distribution mat, a 0.7 mm wick
envelope, another perimeter seal envelope, a 0.25 mm membrane envelope and a
0.8 mm clamp ring. The mat contains four modeled 45 × 1.2 mm grooves cut
0.8 mm deep, headers and two lateral openings; nominal backing under the cuts
is 0.2 mm. The gasket, wick and membrane are solid shapes, not specified
functional materials. Colors and default densities are placeholders.

The geometry puts the intended lower-stage condensate side under the wall
and the saline channels/wick above it. This is **not sealed**: the frame is
open underneath, the mat side openings have no fittings, and there are no
verified compressed seals, pressure boundary, condenser slope, gutter,
product drain, thermal source or sink. A flat wall does not by itself prevent
condensate dripping onto a lower-stage membrane. The upper wet side needs a
physically separate distribution and return manifold. The full P3 stage has
stepped cells; how the shared wall maintains contact, drains condensate and
preserves the gravity cascade is unresolved.

The clamped variant adds two perimeter platens and six nominal M3 tie-rod
envelopes with washers and nuts, for 40 part instances from 11 part files.
They bear on the frame and upper clamp without drilling the shared wall. The
hardware is simplified: threads, preload, gasket compression, material
strength and fastening are not modeled or qualified. The two studs nearest the
side openings leave only about 4.5 mm nominal radial space beyond the mat tips;
fittings and service access need redesign or measurement. The fixture remains
an unsealed concept and is not ready for use as a test article.

The native coupon and clamped variant rebuilt with zero reported solid overlaps.
The basic coupon's AP214
export reopened in SolidWorks with eight components and an approximately
72 × 62.35 × 9.75 mm bounding box; the clamped AP214 reopened with 40
components and an approximately 92 × 79.67 × 22 mm bounding box. The nominal
2-D channel screen also finds one connected cut network and side openings,
but it uses declared dimensions rather than inspecting fluid in the CAD.
These checks do not validate leaks, heat transfer or water quality.

## Screening assumptions

For the provisional 10 L/day target over eight active hours, split equally
over eight stages and seven cells, one cell would produce about 22.3 mL/hour
and transfer about 15.2 W of latent heat. These are allocations of a target,
not predictions or the required external heater power.

In a simplified 1-D comparison, the P3 13 mm stack at an **assumed** uniform
conductivity of 0.2 W/m/K and an ideal full 125 mm-radius contact area would
require about 141 °C of temperature drop for the hypothetical 106 W per-stage
duty. The real assembly has other paths and unknown materials, so this is a
screening example, not a rigorous bound or a measured result.

For seven fully active 32 mm-radius wick footprints, a hypothetical 0.3 mm
wall plus 0.2 mm mat backing, both at 0.2 W/m/K, gives about 14.3 °C of ideal
wall-plus-backing drop at that same duty. If only the wall is assumed at
10 W/m/K, the ideal drop is about 5.9 °C. These comparisons exclude contacts,
heat spreading, convection, vapor/membrane temperature gradients, losses,
fouling and structural constraints. They do not select a material or prove
that a shared wall meets the 10 L/day target.

## Gates before integration

1. **Geometry and containment:** design side fittings, a separate condensate
   drain and an enclosing frame with serviceable compression. Check nominal
   wall/backing thickness, manufacturing tolerances, deflection and all
   fluid/vapor interfaces. Demonstrate leak isolation under representative
   pressures and temperature cycles with instrumented tests.
2. **Materials and transport:** select a seawater-compatible shared wall,
   wick, hydrophobic membrane, gasket and cleaning chemistry. Measure actual
   thermal conductivity, contact resistance, wetted area, membrane liquid-entry
   pressure, fouling and corrosion. Validate wall and membrane integrity after
   cleaning and cycling.
3. **Thermal and water balance:** use a properly instrumented test fixture to
   measure heat through the wall, temperatures on both sides, condensate rate
   and heat losses. Compare against the conditional 15.2 W and 22.3 mL/hour
   per-cell allocations; do not infer yield from CAD dimensions alone.
4. **Separation and sanitation:** test salt carryover, membrane wetting,
   droplets, volatile chemicals and biological contamination with a
   source-specific plan and independent laboratory measurements. Conductivity
   alone is not proof of drinking-water safety. Product-water treatment,
   monitoring and tank sanitation must be designed separately.
5. **Tower redesign:** integrate only after the tests inform wall shape,
   condensation drainage, brine manifolds, gravity elevations, service access,
   structural compression and heat-sink/heat-source requirements. Rebuild the
   heat and hydraulic models, verify the full assembly, and compare measured
   lifetime cost per liter with a specified alternative.
