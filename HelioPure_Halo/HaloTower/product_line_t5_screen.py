"""Illustrative laminar product-column friction screen, not a validation."""
from math import pi
from pathlib import Path
import json

hours, product_l_day, columns = 8, 10., 2
total_l_h = product_l_day / hours
flow_m3_s = total_l_h / columns / 1000 / 3600
mu, rho, gravity = .001, 1000., 9.81
length_m = .654  # Conservative illustration: all flow traverses the full column.

def drop(diameter_mm):
    d = diameter_mm / 1000
    return 128 * mu * length_m * flow_m3_s / (pi * d**4)

old, new = drop(1.0), drop(2.4)
result = {"assumptions":{"product_l_day_target":product_l_day,"operating_hours":hours,
          "equal_columns":columns,"per_column_l_h":total_l_h/columns,
          "full_flow_length_m_assumed":length_m,"water_viscosity_pa_s_assumed":mu},
          "p3_1mm_bore_drop_pa":old,"t5_2p4mm_bore_drop_pa":new,
          "p3_ideal_head_mm_water":old/(rho*gravity)*1000,
          "t5_ideal_head_mm_water":new/(rho*gravity)*1000,
          "ideal_straight_tube_drop_ratio":old/new,
          "scope":"Fully developed laminar, equal flow in two clean, filled circular tubes; excludes gutter entries, distributed inflow, bends, joints, capillarity, air, biofilm, fouling and actual measured product. Not a yield, safety or cost prediction."}
Path(__file__).with_name("product_line_t5_screen.json").write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
print(json.dumps(result,indent=2))
