# HelioPure Halo — condensation design basis (work in progress)

## Intended operating principle

The revised concept uses photovoltaic electricity to power a thermoelectric cooler and air-moving fans. Outdoor air encounters the six radial cold-side fins. Moisture can condense only when the fin surface is colder than the local dew point; gravity carries droplets into a sloped stainless collector and through a hollow center drain to a removable vessel. The ceramic thermoelectric module pumps heat from the cold plate to a separate upper hot-side plate and fan-assisted fins. The circular fin array and central drain preserve the Halo form while making the heat and water paths visible.

This is an engineering concept, not a demonstrated product or a claim of a novel thermodynamic process. The panel, battery, controller and thermoelectric element are envelopes; ratings and internal circuits must be selected. Output varies greatly with weather, thermal resistance, airflow, and available electrical energy. Ambient air may also contain pollutants. Untreated condensate is **not potable**.

## Reference calculation — useful target, not a prediction

Assume sea-level pressure 101.325 kPa, inlet air 30 °C and 70% relative humidity, 2 m³/h inlet volume, and an ideal outlet saturated at 20 °C. A standard saturation-pressure approximation gives dew point 23.93 °C, inlet humidity ratio 0.01875 kg water/kg dry air, and saturated outlet ratio 0.01466. With 1.130 kg dry air/m³ at the inlet, the theoretical collection limit is about 9.25 g/h and the ideal enthalpy change is about 13.1 W of cold-side load. This neglects leakage, imperfect contact, radiation, structural thermal bridges, pump-down losses, actual fan curves, and the energy used by control electronics and fans.

For illustration only, at an assumed thermoelectric COP of 0.5, 13.1 W of cooling would require about 26 W of electrical input and about 39 W rejected at the hot side, before fan/control loads. COP must come from the selected device's measured operating point; the present fins have not been shown to reject this heat at an acceptable temperature. PV laminate area is 0.576 × 0.376 = 0.2166 m². At 1,000 W/m² and an assumed 20% module conversion efficiency, ideal incident electrical output would be 43 W before angle, temperature, electronics, wiring and soiling losses. This is not a rating or a guarantee of continuous operation.

## Physical interfaces and unresolved engineering

- The pan bottom has a flat annular seat, a through-opening, a hollow drain tube and a separate retaining ring. A real bulkhead requires a selected threaded fitting, compatible seals and a leak test. The modeled ring is an envelope, not a validated thread or seal.
- Fins need a food-contact-compatible construction, durable thermal joining to the cold plate, cleanable surfaces and retention against vibration. A set of touching CAD faces does not establish any of those properties.
- The thermoelectric device needs a qualified part, polarity and current control, a clamping arrangement, thermal interfaces, condensation insulation, and validated hot-side cooling. The impeller shapes are representative; blade pitch, motor, bearing, guarding and fan curves are not engineered.
- The PV laminate and battery are placeholders. A proper solar charge controller, battery BMS, fuse, wire gauges, connectors, strain relief, weather sealing, over-temperature cutoff and thermal sensors must be selected and tested. The visible harness only represents part of the electrical route.
- The mast and collector supports require designed joints and fasteners. The small upright panel creates wind and overturning loads; anchor and verify the base. No strength, fatigue, wind, electrical or ingress test has been performed.
- The vessel neck needs a sealed, vented removable interface and overflow protection. Collection surfaces and stored water need cleaning; drinking-water treatment and water-quality testing must be designed for the application.
- The CAD positioning/clearance checks described in the assembly verification report are geometric only. They do not establish heat transfer, leakage, water yield, strength, electrical safety or potable-water quality.

## Technical references

- [US DOE: atmospheric water generation and dependence on climate](https://www.energy.gov/cmei/femp/best-management-practice-14-alternative-water-sources)
- [US DOE: thermoelectric heat pumping and hot-side rejection](https://www.energy.gov/cmei/buildings/articles/dual-evaporator-variable-capacity-refrigerator-coupled-thermoelectric)
- [ASHRAE: condensation occurs below the air dew point](https://www.ashrae.org/Handbooks/S20/SI/S20_Ch22/S20_Ch22_si.aspx)
- [US EPA: microbial quality and treatment of atmospheric condensate](https://nepis.epa.gov/Exe/ZyPURL.cgi?Dockey=P1012VQG.TXT)
