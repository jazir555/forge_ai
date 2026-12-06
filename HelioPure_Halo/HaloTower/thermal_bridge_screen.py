"""One-dimensional thermal feasibility screens, not a tower simulation.

The P3 CAD has not been assigned thermal conductivity. Values here are
illustrative assumptions, not properties of any selected or qualified material.
The current geometry has many parallel/series heat paths and contact effects;
these simple calculations cannot determine actual output or product safety.
"""
from math import pi, sqrt
from pathlib import Path
import json

root = Path(__file__).resolve().parent
base = json.loads((root / "tower_sizing_screen.json").read_text(encoding="utf-8"))
target_l_day = base["assumptions"]["product_l_day_target"]
latent_mj_l = base["energy_screen"]["latent_mj_l_assumed"]
hours = base["energy_screen"]["heater_hours_day_assumed"]
stages = 8
power_total = target_l_day * latent_mj_l * 1e6 / (hours * 3600)
per_stage = power_total / stages

# P3 upper stage: back cover 2 mm, reject and feed plates 3 mm each,
# stage bed 4 mm, gasket envelope 1 mm. Using the same hypothetical
# conductivity for all layers is not a material specification.
thickness_m = .013
assumed_k = .2
annular_contact_m2 = pi * (.125**2 - .120**2)
disk_area_m2 = pi * .125**2
seven_wick_area_m2 = 7 * (3 * sqrt(3) / 2) * .032**2
example_dt = 10.0

def slab_delta_t(q, length, conductivity, area):
    return q * length / (conductivity * area)

def minimum_k(q, length, area, delta_t):
    return q * length / (area * delta_t)

result = {
    "assumptions": {"product_target_l_day":target_l_day, "latent_mj_per_l":latent_mj_l,
        "active_hours_per_day":hours, "stages":stages,
        "assume_equal_output_in_all_stages":True, "p3_stack_total_mm":13.0,
        "illustrative_uniform_conductivity_w_m_k":assumed_k,
        "illustrative_allowed_temperature_drop_c":example_dt},
    "latent_duty_screen": {"total_average_w_during_active_hours":power_total,
        "equal_per_stage_average_w":per_stage,
        "equal_per_cell_average_w":per_stage/7,
        "equal_per_cell_product_l_per_hour":target_l_day / hours / stages / 7,
        "required_flux_l_m2_h_over_wick_footprints":target_l_day / hours / (stages * seven_wick_area_m2)},
    "p3_1d_illustrations": {"ring_contact_area_m2":annular_contact_m2,
        "full_125mm_radius_disk_area_m2":disk_area_m2,
        "delta_t_c_if_uniform_k_and_ring_area":slab_delta_t(per_stage, thickness_m, assumed_k, annular_contact_m2),
        "delta_t_c_if_uniform_k_and_full_disk_area":slab_delta_t(per_stage, thickness_m, assumed_k, disk_area_m2),
        "k_w_m_k_needed_for_10c_drop_ring_area":minimum_k(per_stage, thickness_m, annular_contact_m2, example_dt),
        "k_w_m_k_needed_for_10c_drop_full_disk_area":minimum_k(per_stage, thickness_m, disk_area_m2, example_dt),
        "note":"Ideal 1-D slab alternatives, not rigorous bounds on all actual heat paths. Full-disk case assumes an ideal heat spreader; neither case models thermal contact, lateral conduction, evaporation, convection or leakage."},
    "hypothetical_shared_wall": {"thickness_mm":.3, "assumed_k_w_m_k":assumed_k,
        "assumed_area_m2":disk_area_m2,
        "ideal_wall_only_temperature_drop_c":slab_delta_t(per_stage, .0003, assumed_k, disk_area_m2),
        "seven_32mm_radius_wick_footprints_m2":seven_wick_area_m2,
        "wall_drop_c_on_wick_area_if_k_0p2":slab_delta_t(per_stage, .0003, .2, seven_wick_area_m2),
        "mat_backing_drop_c_on_wick_area_if_0p2mm_and_k_0p2":slab_delta_t(per_stage, .0002, .2, seven_wick_area_m2),
        "wall_plus_backing_drop_c_if_both_k_0p2":slab_delta_t(per_stage, .0005, .2, seven_wick_area_m2),
        "wall_plus_backing_drop_c_if_wall_k_10_and_backing_k_0p2":
            slab_delta_t(per_stage, .0003, 10, seven_wick_area_m2) + slab_delta_t(per_stage, .0002, .2, seven_wick_area_m2),
        "note":"Illustrates why a thin shared condenser/feed interface merits design. It is not a material choice, structural design, membrane selection, heat-transfer model, or yield prediction."},
    "research_context": ["https://www.nature.com/articles/s41545-022-00192-z",
        "https://www.nature.com/articles/s41467-024-51880-y",
        "https://pubs.rsc.org/en/content/articlehtml/2026/ta/d5ta08988c"],
    "status":"Conceptual comparison only. Real heat flow, liquid/vapor sealing, terminal cooling and potable-water safety are unverified."
}
(root / "thermal_bridge_screen.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps(result, indent=2))
