"""Check nominal 2-D connectivity of the T4 coupon's cut pattern.

This works on declared dimensions, not on a SolidWorks solid or measured part.
It does not model sealing, pressure losses, diffusion, desalination or safety.
"""
from math import sqrt
from pathlib import Path
import json
from shapely.geometry import Polygon, Point, box
from shapely.ops import unary_union

r = 36.0
outline = Polygon([(r, 0), (r/2, r*sqrt(3)/2), (-r/2, r*sqrt(3)/2),
                   (-r, 0), (-r/2, -r*sqrt(3)/2), (r/2, -r*sqrt(3)/2)])
grooves = [box(-22.5, y-.6, 22.5, y+.6) for y in (-15, -5, 5, 15)]
headers = [box(-26, -15.6, -22, 15.6), box(22, -15.6, 26, 15.6)]
side_openings = [box(-37, -1, -24, 1), box(24, -1, 37, 1)]
network = unary_union(grooves + headers + side_openings).intersection(outline)
assert network.geom_type == "Polygon"
assert network.covers(Point(-35.9, 0)) and network.covers(Point(35.9, 0))
open_boundary = network.intersection(outline.boundary).length
assert open_boundary > 4.5

result = {"nominal_hex_radius_mm":r, "mat_thickness_mm":1.0,
          "groove_depth_mm":.8, "nominal_minimum_backing_mm":.2,
          "groove_count":4, "groove_width_mm":1.2, "groove_length_mm":45,
          "nominal_connected_cut_area_mm2":network.area,
          "total_side_opening_boundary_length_mm":open_boundary,
          "single_connected_nominal_cut_network":True,
          "scope":"Declared 2-D geometry only; no proof of CAD conformance, fluid integrity, fabrication, wetting, transport, salt rejection or potable safety."}
Path(__file__).with_name("t4_coupon_geometry_screen.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps(result, indent=2))
