"""Preliminary mass, heat and channel screening for the seawater tower.

This is a conditional engineering screen, not a validated design, water-quality
claim, cost estimate, or substitute for prototype measurements.
"""
import json
import math
from pathlib import Path

product_l_day = 10.0
recovery = .25
feed_salt_g_l = 35.0
feed_sodium_mg_l = 10500.0
target_rejection = .999
feed_l_day = product_l_day / recovery
reject_l_day = feed_l_day - product_l_day
product_salt_g_l = feed_salt_g_l * (1 - target_rejection)
reject_salt_g_l = (feed_l_day * feed_salt_g_l - product_l_day * product_salt_g_l) / reject_l_day

latent_mj_per_l = 2.45
heater_w = 500.0
heating_hours = 8.0
heat_input_mj = heater_w * heating_hours * 3600 / 1e6
latent_mj = product_l_day * latent_mj_per_l
solar_kwh_m2_day, solar_area_m2, solar_useful_fraction = 4.5, 1.0, .65
useful_solar_mj = solar_kwh_m2_day * solar_area_m2 * solar_useful_fraction * 3.6
illustrative_tariff_usd_kwh = .15
electric_heat_kwh_day = heater_w * heating_hours / 1000

# Example equal parallel flow through closed rectangular channels. This
# Poiseuille approximation excludes manifolds, bends, entrance effects,
# gravity head distribution, fouling and partially filled/open channels.
rho, mu, g = 1025.0, .0011, 9.81
width, height, length, channels = .0012, .0008, .045, 28
feed_hours = 8.0
q_channel_m3_s = feed_l_day / 1000 / (feed_hours * 3600) / channels
hydraulic_diameter = 2 * width * height / (width + height)
velocity = q_channel_m3_s / (width * height)
reynolds = rho * velocity * hydraulic_diameter / mu
dp_pa = 12 * mu * length * q_channel_m3_s / (width * height**3 * (1 - .63 * height / width))
# If seven identical cells were connected in series instead of in parallel,
# each cell would carry seven times the flow, and the seven pressure drops add.
serial_seven_cell_drop_pa = dp_pa * 7 * 7
# Exploratory prototype: very conservative comparison with a full stage flow
# traveling 0.3 m in each 6 x 2 mm manifold, and equal flow through the two
# longest 1.2 mm-bore sleeves and one microcell. It is NOT a solved network.
stage_flow = feed_l_day / 1000 / (feed_hours * 3600)
manifold_width, manifold_height, assumed_manifold_length = .006, .002, .3
manifold_dp = (12 * mu * assumed_manifold_length * stage_flow /
               (manifold_width * manifold_height**3 *
                (1 - .63 * manifold_height / manifold_width)))
sleeve_bore, longest_sleeve, sleeve_flow = .0012, .0162, stage_flow / 7
sleeve_dp = 128 * mu * longest_sleeve * sleeve_flow / (math.pi * sleeve_bore**4)

# Geometry-only area screen. Headers overlap the four straight grooves at
# each end by 0.5 mm; ports are inside headers. A wick could spread liquid
# over the inner hexagon, but saturation and membrane contact are untested.
stages, cells_per_stage = 8, 7
cell_count = stages * cells_per_stage
channel_open_mm2 = 4 * 45 * 1.2 + 2 * 4 * 31.2 - 2 * 4 * .5 * 1.2
wick_hex_mm2 = 3 * math.sqrt(3) / 2 * 32**2
open_area_m2 = channel_open_mm2 * cell_count / 1e6
wick_area_m2 = wick_hex_mm2 * cell_count / 1e6
product_rate_l_h = product_l_day / heating_hours

# Gross cylindrical capacities, before internals, ullage and minimum level.
vessel_inner_radius_mm = 147
feed_volume_l = math.pi * vessel_inner_radius_mm**2 * 175 / 1e6
product_volume_l = math.pi * vessel_inner_radius_mm**2 * 215 / 1e6

result = {
    "assumptions": {"product_l_day_target":product_l_day, "recovery_fraction_assumed":recovery,
        "seawater_total_salt_g_l_assumed":feed_salt_g_l, "feed_sodium_mg_l_assumed":feed_sodium_mg_l,
        "salt_and_sodium_rejection_fraction_target":target_rejection},
    "mass_balance": {"feed_l_day":feed_l_day, "brine_reject_l_day":reject_l_day,
        "product_salt_g_l_if_target_met":product_salt_g_l,
        "product_sodium_mg_l_if_target_met":feed_sodium_mg_l * (1-target_rejection),
        "brine_salt_g_l_if_target_met":reject_salt_g_l,
        "note":"Ideal salt balance only; no prediction of actual rejection, recovery, other contaminants or product safety."},
    "energy_screen": {"latent_mj_l_assumed":latent_mj_per_l, "product_latent_mj_day":latent_mj,
        "heater_w_assumed":heater_w, "heater_hours_day_assumed":heating_hours,
        "heater_input_mj_day":heat_input_mj, "minimum_effective_gain_output_ratio_before_losses":latent_mj/heat_input_mj,
        "solar_insolation_kwh_m2_day_assumed":solar_kwh_m2_day, "solar_aperture_m2_assumed":solar_area_m2,
        "solar_useful_heat_fraction_assumed":solar_useful_fraction,
        "solar_useful_heat_mj_day":useful_solar_mj,
        "minimum_effective_gain_output_ratio_at_solar_assumptions_before_losses":latent_mj/useful_solar_mj,
        "note":"No stage heat-transfer model, heat leak, sensible heat, fouling, or cooling validation; GOR is a necessary screening requirement."},
    "conditional_electric_heat_cost": {"illustrative_tariff_usd_kwh":illustrative_tariff_usd_kwh,
        "electric_heat_kwh_day":electric_heat_kwh_day,
        "electric_heat_kwh_per_l_if_target_met":electric_heat_kwh_day/product_l_day,
        "electric_heat_usd_per_l_if_target_met":electric_heat_kwh_day*illustrative_tariff_usd_kwh/product_l_day,
        "note":"Illustrative electric heater only, conditional on unproven output. Excludes equipment, cooling, source lift, pretreatment, post-treatment, consumables, maintenance, water testing, labor and brine handling; not an electricity quote or comparative cost."},
    "gravity_and_channels": {"one_m_seawater_static_head_bar":rho*g/1e5,
        "rectangular_channel_width_mm":width*1000, "height_mm":height*1000, "length_mm":length*1000,
        "parallel_channels_assumed":channels, "feed_hours_day_assumed":feed_hours,
        "viscosity_pa_s_assumed":mu, "reynolds_approx":reynolds,
        "channel_pressure_drop_pa_approx":dp_pa, "channel_head_mm_approx":dp_pa/(rho*g)*1000,
        "seven_cells_serial_pressure_drop_pa_approx":serial_seven_cell_drop_pa,
        "seven_cells_serial_head_mm_approx":serial_seven_cell_drop_pa/(rho*g)*1000,
        "nominal_12mm_step_head_pa":rho*g*.012,
        "note":"Fully developed laminar closed-channel estimate with equal flow; not an estimate of complete device head or actual salt rejection."},
    "geometry_area_screen": {"stages":stages, "cells_per_stage":cells_per_stage,
        "channel_and_header_open_area_mm2_per_cell":channel_open_mm2,
        "total_open_area_m2_if_only_grooves_wet":open_area_m2,
        "required_flux_l_m2_h_if_only_grooves_wet":product_rate_l_h/open_area_m2,
        "nominal_inner_wick_area_mm2_per_cell":wick_hex_mm2,
        "total_wick_area_m2_if_fully_wet":wick_area_m2,
        "required_flux_l_m2_h_if_full_wick_active":product_rate_l_h/wick_area_m2,
        "note":"Geometric upper bounds, not active-area or yield predictions. Require membrane vapor flux, full wetting, seals and heat-transfer tests."},
    "p2_manifold_illustrative_screen": {"rectangular_manifold_width_mm":6,
        "rectangular_manifold_depth_mm":2, "assumed_length_per_manifold_mm":300,
        "full_stage_flow_l_h_assumed":feed_l_day/feed_hours,
        "one_manifold_full_flow_pressure_drop_pa":manifold_dp,
        "longest_sleeve_bore_mm":1.2, "longest_sleeve_length_mm":16.2,
        "one_sleeve_equal_flow_pressure_drop_pa":sleeve_dp,
        "two_manifolds_two_sleeves_one_cell_head_mm_approx":
            (2*manifold_dp + 2*sleeve_dp + dp_pa)/(rho*g)*1000,
        "note":"Illustrative laminar components, not a network solution; excludes entrance losses, feed risers, connections, unequal flows, air, fouling and changes in stage flow."},
    "gross_vessel_capacity_screen": {"feed_tank_l":feed_volume_l, "product_tank_l":product_volume_l,
        "ideal_full_feed_tank_equivalents_per_day":feed_l_day/feed_volume_l,
        "note":"Cylindrical geometric capacities, before usable-volume allowances, internals, vents or operation."},
}
(Path(__file__).with_name("tower_sizing_screen.json")).write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
print(json.dumps(result,indent=2))
