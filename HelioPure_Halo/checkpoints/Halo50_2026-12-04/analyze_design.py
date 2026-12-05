"""Reproducible geometry, energy and economics checks for Halo50.

The capture rates, duty cycle and costs below are examples, not measured
specifications, quotations or predictions. The exact rational LP bound is also
checked separately by packing_certificate.lean.
"""
from fractions import Fraction
import json, math
from pathlib import Path

cup_r_mm, gel_r_mm, pitch_mm, plate_r_mm, aperture_r_mm = 39, 36, 80, 125, 160
N = 7
cup_area = N * math.pi * (cup_r_mm / 1000)**2
gel_area = N * math.pi * (gel_r_mm / 1000)**2
plate_area = math.pi * (plate_r_mm / 1000)**2
aperture_area = math.pi * (aperture_r_mm / 1000)**2
triangular_density = math.pi * cup_r_mm**2 / ((math.sqrt(3) / 2) * pitch_mm**2)
square_density_same_pitch = math.pi * cup_r_mm**2 / pitch_mm**2
ideal_solar_kwh_day = aperture_area * 4.5
latent_mj_per_l = 2.45
ideal_solar_l_day = ideal_solar_kwh_day * 3.6 / latent_mj_per_l

# Example area-only linear program: minimize 40a + 80b subject to
# 1.5a >= 0.04 L/day, 1.2b >= 0.04 L/day; a,b >= 0.
q = Fraction(1,25)
a, b = q / Fraction(3,2), q / Fraction(6,5)
area_cost = 40*a + 80*b
assert area_cost == Fraction(56,15)

# Illustrative LCOW threshold, assuming an operating-day yield; no claim.
price, annual_maintenance, discount, life, availability = 75, 10, 0.08, 5, .8
crf = discount * (1 + discount)**life / ((1 + discount)**life - 1)
yield_required_for_1usd = (price*crf + annual_maintenance) / (365*availability)

# Conditional load case, not a yield prediction: one batch per operating day,
# 100% recovery, an assumed dry bulk density and a six-hour release window.
gel_thickness_m = .006
assumed_dry_density_kg_m3 = 1000
assumed_dry_gel_mass_kg = gel_area * gel_thickness_m * assumed_dry_density_kg_m3
water_per_cycle_kg = yield_required_for_1usd  # assumes 1 kg/L
working_capacity_kg_per_kg = water_per_cycle_kg / assumed_dry_gel_mass_kg
desorption_hours = 6
latent_w = water_per_cycle_kg * latent_mj_per_l * 1e6 / (desorption_hours * 3600)
# A frustum represents the sloped inner cover face; exclude the small flat cap.
cover_inner_area_m2 = math.pi * (.160 + .015) * math.hypot(.160 - .015, .160)
latent_flux_w_m2 = latent_w / cover_inner_area_m2

# An illustrative, non-matched comparison with a reported laboratory economic
# estimate. It is not an equal-climate or equal-service product comparison.
published_example_usd_per_l = .21
half_published_cost = published_example_usd_per_l / 2
yield_for_published_cost = yield_required_for_1usd / published_example_usd_per_l
yield_for_half_cost = yield_required_for_1usd / half_published_cost
annual_water_at_ideal = ideal_solar_l_day * 365 * availability
max_capex_for_half_cost_at_ideal = (half_published_cost * annual_water_at_ideal - annual_maintenance) / crf
result = {
    'geometry': {'cup_count':N,'cup_od_mm':2*cup_r_mm,'minimum_gap_mm':pitch_mm-2*cup_r_mm,
        'gel_area_m2':gel_area,'cup_plan_area_m2':cup_area,'support_plate_area_m2':plate_area,
        'finite_plate_cup_fraction':cup_area/plate_area,'triangular_cell_fraction':triangular_density,
        'square_cell_fraction_same_pitch':square_density_same_pitch,'clear_aperture_m2':aperture_area},
    'conditional_solar_ceiling': {'insolation_kwh_m2_day_assumed':4.5,
        'aperture_energy_kwh_day':ideal_solar_kwh_day,'latent_mj_l_assumed':latent_mj_per_l,
        'liters_day_if_all_solar_energy_became_latent_heat':ideal_solar_l_day},
    'illustrative_area_linear_program': {'capture_l_m2_day_assumed':1.5,'condense_l_m2_day_assumed':1.2,
        'target_l_day_assumed':float(q),'capture_area_m2':float(a),'condense_area_m2':float(b),
        'variable_area_cost_usd':float(area_cost),'cost_rates_usd_m2_assumed':[40,80],
        'actual_gel_area_meets_example':gel_area>=float(a),'aperture_meets_example':aperture_area>=float(b)},
    'illustrative_economics': {'capex_usd_assumed':price,'maintenance_usd_year_assumed':annual_maintenance,
        'discount_rate':discount,'lifetime_years':life,'availability':availability,
        'daily_operating_yield_l_needed_for_1_usd_per_l':yield_required_for_1usd},
    'conditional_target_load_case': {'cycles_per_operating_day_assumed':1,
        'water_density_kg_l_assumed':1,'recovery_fraction_assumed':1,
        'gel_thickness_mm':gel_thickness_m*1000,'dry_bulk_density_kg_m3_assumed':assumed_dry_density_kg_m3,
        'dry_gel_mass_kg_assumed':assumed_dry_gel_mass_kg,
        'working_capacity_kg_water_per_kg_dry_gel_needed':working_capacity_kg_per_kg,
        'desorption_hours_assumed':desorption_hours,'average_latent_heat_w':latent_w,
        'sloped_inner_cover_area_m2_approx':cover_inner_area_m2,
        'average_latent_flux_w_m2':latent_flux_w_m2,
        'illustrative_cover_to_ambient_delta_k_for_h_5_10_20_w_m2k':
            {str(h):latent_flux_w_m2/h for h in (5,10,20)}},
    'nonmatched_literature_cost_screen': {'published_example_usd_l':published_example_usd_per_l,
        'half_example_usd_l':half_published_cost,
        'operating_yield_l_day_needed_to_match_at_assumed_costs':yield_for_published_cost,
        'operating_yield_l_day_needed_to_halve_at_assumed_costs':yield_for_half_cost,
        'required_yield_for_half_as_multiple_of_ideal_solar_example':yield_for_half_cost/ideal_solar_l_day,
        'maximum_capex_usd_for_half_at_ideal_solar_yield':max_capex_for_half_cost_at_ideal,
        'comparison':'Different study, climate, scale, service and cost boundaries; not a matched product comparison.'},
    'limits':'Model coefficients, materials cost, efficiency, yield, durability and water quality are not validated.'
}
path=Path(__file__).with_name('analysis_results.json')
path.write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')
print(json.dumps(result,indent=2))
