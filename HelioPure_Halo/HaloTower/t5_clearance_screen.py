"""Nominal radial clearance checks for the T5 concept, in millimetres.

These compare ideal circles and are not a manufacturing tolerance, thermal
expansion, seal compression, leak, structural or drinking-water assessment.
"""
from pathlib import Path
import json

brine_radius = 135.0
brine_tube_outer_radius = 1.6
product_radius = 128.0
gland_outer_radius = 2.2
product_tube_outer_radius = 1.6
gutter_outer_radius = 132.5
gutter_outer_wall_inner_radius = 131.2
thermal_ring_outer_radius = 125.0
base_envelope_inner_radius = 132.0

clearances = {
    "brine_tube_to_gutter_outer_mm":brine_radius-brine_tube_outer_radius-gutter_outer_radius,
    "product_gland_to_thermal_ring_mm":product_radius-gland_outer_radius-thermal_ring_outer_radius,
    "product_port_to_gutter_wall_mm":gutter_outer_wall_inner_radius-product_radius-gland_outer_radius,
    "product_base_tube_to_thermal_envelope_mm":base_envelope_inner_radius-product_radius-product_tube_outer_radius,
}
assert all(value > 0 for value in clearances.values())
result = {"nominal_clearances_mm":clearances,
          "note":"Ideal radial circles only; no tolerance stack, deflection, expansion, seal compression, passage integrity or performance is established."}
Path(__file__).with_name("t5_clearance_screen.json").write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
print(json.dumps(result,indent=2))
