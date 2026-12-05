# Halo50 — prototype verification plan

Status: **proposed tests; none has been run on Halo50**. These are development gates,
not a certification protocol. Set the target location, service life, water-quality
requirements and applicable standards before making a product claim.

## 1. Build and inspect a representative prototype

1. Select and record actual sorbent composition, **dry** mass, water-contact materials,
   dimensional tolerances and suppliers. The seven CAD stacks represent 6 mm of Ø72 mm
   gel each; the colors are not a molecular formulation. Record cartridge masses before
   and after conditioning and between cycles.
2. Design the leg/socket, collector/leg, platform/support and cartridge retention
   connections. Provide real fasteners or qualified bonds and ensure cover clips can be
   released without moving the collector. Measure gasket compression, vent passages,
   clearance in the worst tolerance stack and access for cleaning. The CAD's fixed
   placements and zero distances do not establish any of these properties.
3. Verify the drain bore, strainer openings and collection-vessel vent are unobstructed.
   Fit actual porous membranes; solid CAD membrane envelopes do not model permeability.
   Note that the open capture phase exposes the pan and cartridges to airborne debris.
4. Record the as-built bill of materials, parts actually purchased, unit prices, labor,
   waste, tooling assumptions, transport, packaging and treatment. Photograph the build
   and retain the drawings, dimensional measurements and calibration records.

## 2. Characterize capture and release

Use a scale with resolution adequate for milliliter-level water changes; log relative
humidity and air, sorbent, pan and cover temperatures. Measure incident solar energy on
the aperture, collected water mass and the mass of each cartridge. Run a controlled
first case, for example 25 °C and 60% RH during the capture phase, followed by a measured
solar or calibrated simulator exposure. Record the actual conditions, capture duration,
irradiance history and regeneration duration. Extend testing to the intended climate's
day/night, seasonal and low-humidity extremes; a single point cannot establish annual
performance.

For each cycle record:

- Dry sorbent mass, water uptake during capture, residual water after regeneration and
  mass of product water collected. Report working uptake as kg water per kg dry sorbent.
- Total aperture energy and cover temperatures. Confirm the local cover temperature is
  below the local vapor dew point during condensation; observe wetting, runoff, leakage
  through the cover vent and any standing water.
- Collection fraction = collected water / water lost by the cartridge during release,
  with measurement uncertainty and any observed carryover or leakage. The sorbent mass
  loss can include non-water volatiles, so use independent composition measurements if
  they may be significant.
- Volume collected per operating day and the number of cycles per day. Repeat for enough
  days to assess variability and report all results, including failures and downtime.

The numerical screen in [RESEARCH_AND_ECONOMICS.md](RESEARCH_AND_ECONOMICS.md) gives
**98.6 mL per operating day** as the yield needed for $1/L under the specific hypothetical
$75 capital, $10/year maintenance, five-year, 8% and 80% availability assumptions. It is
not an acceptance criterion for all markets. The associated 0.576 kg/kg working-capacity
figure assumes a hypothetical dry density, one cycle and perfect collection; use the
prototype's measured dry mass and recovery instead. The unmatched literature cost screen
is substantially more demanding. Meeting a short laboratory target alone does not prove
five-year availability or cost.

## 3. Engineering and water-quality gates

- Perform a thermal/mass balance and leakage tests; validate the vent against pressure,
  rain ingress and vapor loss across the intended operating range. Measure condensed
  water retention and cleaning effectiveness after repeated wet/dry cycles.
- Have a qualified engineer set and verify structural load cases for wind, tipping,
  handling, thermal expansion and fastener/bond creep. Test the 5 mm plate and all
  connections in the actual installed configuration; the CAD contains no strength proof.
- Test sorbent stability, leaching and replacement frequency through representative
  aging and cycling. Independently test collected water, vessel hygiene and treatment
  performance against the requirements applicable to the intended use and jurisdiction.
  **Do not assume collected condensate is potable.**
- Compare measured, treated output and quoted lifetime costs with a named alternative
  at the same location, water quality, production rate and service boundary. Include
  replacement media, inspection, labor, downtime and end-of-life handling. Do not use
  ideal solar conversion or a paper's uptake result as the unit's measured yield.

Record pass/fail thresholds and owners before testing. The assembly is ready for review
and prototyping only after its unresolved joints and material specification are designed;
it is not a released production drawing package.
