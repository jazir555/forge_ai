"""Compare Halo50 with a four-panel Halo80 concept under explicit assumptions."""
import json
import math
from pathlib import Path

original_gel_area_m2 = 7 * math.pi * .036**2
panel_gel_gross_area_m2 = .278 * .342
# Two retention rails each cover 2 mm of the gel's 278 mm width.
panel_gel_area_m2 = (.278 - .004) * .342
original_aperture_m2 = math.pi * .160**2
panel_aperture_m2 = .300 * .350
panel_count = 4
# Revolved vessel's inner cylinder, tapered shoulder and short neck, before
# accounting for fitting displacement or a practical fill-level margin.
panel_vessel_geometric_l = math.pi * (38**2 * 146 + 30 * (38**2 + 38*18 + 18**2) / 3 + 18**2 * 2) / 1e6
new_gel_area_m2 = original_gel_area_m2 + panel_count * panel_gel_area_m2
new_aperture_m2 = original_aperture_m2 + panel_count * panel_aperture_m2
insolation_kwh_m2_day = 4.5
latent_mj_l = 2.45
solar_only_ideal_50 = original_aperture_m2 * insolation_kwh_m2_day * 3.6 / latent_mj_l
solar_only_ideal_80 = new_aperture_m2 * insolation_kwh_m2_day * 3.6 / latent_mj_l
availability, rate, years = .8, .08, 5
crf = rate * (1 + rate)**years / ((1 + rate)**years - 1)
assumed_latent_efficiency = .20

def example(capex, maintenance, ideal):
    water_per_operating_day = ideal * assumed_latent_efficiency
    annual_cost = capex * crf + maintenance
    return {"capex_usd_assumed": capex, "annual_maintenance_usd_assumed": maintenance,
            "operating_yield_l_day_assumed": water_per_operating_day,
            "cost_usd_per_l_if_assumptions_hold": annual_cost / (365 * availability * water_per_operating_day)}

old = example(75, 10, solar_only_ideal_50)
new = example(150, 20, solar_only_ideal_80)
annual_cost_80 = 150 * crf + 20
benchmark = .21  # 2023 experimental study; cost boundary and climate not matched
yield_for_half_benchmark = annual_cost_80 / (365 * availability * benchmark / 2)
results = {
    "design_geometry": {"panel_count": panel_count, "gel_gross_face_per_panel_m2": panel_gel_gross_area_m2,
        "gel_exposed_face_per_panel_m2": panel_gel_area_m2,
        "gel_face_50_m2": original_gel_area_m2, "gel_face_80_m2": new_gel_area_m2,
        "gel_area_multiple": new_gel_area_m2 / original_gel_area_m2,
        "panel_vessel_geometric_capacity_l_each_approx": panel_vessel_geometric_l,
        "panel_vessels_geometric_capacity_l_total_approx": panel_count * panel_vessel_geometric_l,
        "solar_aperture_50_m2": original_aperture_m2, "solar_aperture_80_m2": new_aperture_m2,
        "aperture_multiple": new_aperture_m2 / original_aperture_m2},
    "ideal_solar_only": {"insolation_kwh_m2_day_assumed": insolation_kwh_m2_day,
        "latent_mj_l_assumed": latent_mj_l, "l_day_50": solar_only_ideal_50,
        "l_day_80": solar_only_ideal_80,
        "note": "All incident solar energy treated as latent heat; not a predicted yield or bound if other heat contributes."},
    "hypothetical_cost_example": {"latent_conversion_efficiency_assumed_for_both": assumed_latent_efficiency,
        "availability_assumed": availability, "discount_rate_assumed": rate, "years_assumed": years,
        "halo50": old, "halo80": new,
        "relative_cost_reduction_if_all_assumptions_hold": 1 - new["cost_usd_per_l_if_assumptions_hold"] / old["cost_usd_per_l_if_assumptions_hold"],
        "yield_l_per_operating_day_to_reach_half_of_nonmatched_021_benchmark": yield_for_half_benchmark,
        "fraction_of_ideal_solar_example_needed_for_that_target": yield_for_half_benchmark / solar_only_ideal_80,
        "note": "No supplier quotes, measured yields, treatment costs, durability or validated efficiencies; not proof of a cost advantage."},
}
(Path(__file__).with_name("scale_analysis.json")).write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")
print(json.dumps(results, indent=2))
