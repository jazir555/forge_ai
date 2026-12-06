"""Construct and screen a preliminary two-level parallel-cell manifold.

Polygons describe nominal cuts, not sealed, manufactured, or flow-tested parts.
Run with Shapely installed. All distances are in millimetres.
"""
from math import hypot
import json
from pathlib import Path
from shapely.geometry import LineString, Point
from shapely.ops import unary_union

root = Path(__file__).resolve().parent
centres = [(0, 0), (80, 0), (40, 69.282), (-40, 69.282),
           (-80, 0), (-40, -69.282), (40, -69.282)]
inlets = [(x - 25, z) for x, z in centres]
outlets = [(x + 25, z) for x, z in centres]
feed_main = (-108, -81)
reject_main = (108, 81)
product_risers = [(0, 126.8), (0, -126.8)]
feed_lines = [(feed_main, (-100, -75)), ((-100, -75), (55, -75)), ((-25, -75), (-25, 0)),
              ((55, -75), (55, 0)), ((15, -75), (15, 69.282)),
              ((-65, -75), (-65, 69.282)), ((-100, -75), (-105, 0))]
reject_lines = [((-55, 75), (100, 75)), ((100, 75), reject_main), ((25, 0), (25, 75)),
                ((65, -69.282), (65, 75)), ((-15, -69.282), (-15, 75)),
                ((-55, 0), (-55, 75)), ((105, 0), (100, 75))]

def make_network(lines):
    # Six-millimetre-wide flat-bottom channels, square-ended at junctions.
    return unary_union([LineString(line).buffer(3, cap_style=3, join_style=2) for line in lines])

feed, reject = make_network(feed_lines), make_network(reject_lines)
assert feed.geom_type == reject.geom_type == "Polygon"
assert not feed.interiors and not reject.interiors
assert all(feed.covers(Point(p)) for p in inlets + [feed_main])
assert all(reject.covers(Point(p)) for p in outlets + [reject_main])

feed_bypasses = outlets + product_risers
reject_bypasses = [feed_main] + product_risers
feed_clearance = min(feed.distance(Point(p)) - (0.8 if p in product_risers else 1.2)
                     for p in feed_bypasses)
reject_clearance = min(reject.distance(Point(p)) - (0.8 if p in product_risers else 1.7)
                       for p in reject_bypasses)
max_radius = max(hypot(x, z) for poly in [feed, reject] for x, z in poly.exterior.coords)
assert feed_clearance > 0 and reject_clearance > 0 and max_radius < 145

def polygon(poly):
    return [[round(x, 5), round(z, 5)] for x, z in list(poly.exterior.coords)[:-1]]

result = {"centres_mm": centres, "inlets_mm": inlets, "outlets_mm": outlets,
          "feed_main_mm": feed_main, "reject_main_mm": reject_main,
          "product_risers_mm": product_risers, "channel_width_mm": 6,
          "nominal_channel_cut_depth_mm": 2,
          "feed_polygon_xz_mm": polygon(feed), "reject_polygon_xz_mm": polygon(reject),
          "min_feed_network_to_outlet_hole_clearance_mm": feed_clearance,
          "min_reject_network_to_bypass_hole_clearance_mm": reject_clearance,
          "max_network_radius_mm": max_radius,
          "note": "2-D geometry screen only; seals, manufacturability, hydraulic losses and real connections require validation."}
(root / "parallel_manifold_p3_screen.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps({k:v for k,v in result.items() if not k.endswith("_xz_mm")}, indent=2))
