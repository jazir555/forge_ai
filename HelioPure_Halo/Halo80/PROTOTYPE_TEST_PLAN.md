# Halo80 — proposed prototype and cost tests

These are **planned tests**, not results. Define the intended climate, water use,
required service life and applicable water-quality requirements before setting
release criteria. The prior [Halo50 test plan](../checkpoints/Halo50_2026-12-04/PROTOTYPE_TEST_PLAN.md)
remains relevant to the central module.

1. **Build one representative panel.** Specify the real gel, membrane, plastics,
   seals and water-contact materials. Make the cover-end joints, clipped cover,
   drip edge, gutter inserts and vessel hanger into manufacturable assemblies.
   The CAD shows smooth M4 screw/insert envelopes, not modeled threads or verified
   retention. Specify a captive or otherwise qualified insert in each hollow leg,
   and a real clamp or bond between the bridge saddles and posts. Verify M4
   engagement, torque, edge distances, tolerances and access with production parts.
2. **Prove the drainage path.** Inject a measured amount of clean water at several
   positions on the inside cover while the panel is level and at expected tilt.
   Measure water reaching the vessel, water returning to the gel, hold-up in the
   gutter, leakage at joints, and any obstruction of the five-hole strainer. The
   sloped gutter inserts drain toward a central 5 mm opening in the nominal model;
   wetting and drainage are not established by geometry alone.
3. **Characterize the sorbent and cycle.** Record dry mass, uptake, residual mass,
   capture duration, temperatures, humidity, solar irradiance and collection mass
   for each module. Measure the cover temperature and vapor dew point to establish
   whether and when condensation actually occurs. Test target site conditions,
   including day/night variation, low humidity, shading and different seasons.
   Report per-panel and total recovered water, downtime, and uncertainty.
4. **Check storage and weather behavior.** Each panel vessel has an approximately
   0.741 L geometric cavity before allowance for fittings, fill margin or thermal
   expansion. Establish a usable volume and emptying interval experimentally. Test
   both cover and vessel vent membranes for airflow, vapor loss, liquid intrusion,
   fouling and cleaning. The membranes in CAD are solid envelopes, not a validated
   porous material. Test rain ingress and dust exposure in both operating states.
5. **Qualify structure and water.** Establish wind, handling, tip, transport,
   thermal expansion and fatigue load cases; test or analyze the 5 mm base, eight
   panel mounting bolts, bridge plates, sixteen panel feet, hanger and cover clips.
   Check sorbent aging and leaching, cleaning and independently verify and treat
   collected water for the actual intended use. Condensate is not automatically
   potable.
6. **Measure the economics.** Record a priced BOM, tooling, fabrication and assembly
   labor, replacement media, maintenance, treatment, lifetime and actual operating
   yield. Compare to Halo50 and a named alternative at the same site, quality,
   service level and production rate. The 389 modeled instances make assembly labor
   and part consolidation important cost risks.

For sensitivity only, [analyze_scale.py](analyze_scale.py) assumes $150 initial
cost, $20/year maintenance, 80% availability, five years and an 8% discount rate.
At those assumptions, reaching $0.105/L requires about **1.88 L per operating day**.
That price is half of a published but **unmatched** $0.21/L experimental estimate,
not a fair benchmark until climate and cost boundaries are aligned. The 1.88 L/day
target is about 57% of the idealized solar-only calculation for the modeled aperture;
it is not a demonstrated yield or an absolute physical bound when environmental heat
contributes. Set a separate, evidence-based target for the intended market.
