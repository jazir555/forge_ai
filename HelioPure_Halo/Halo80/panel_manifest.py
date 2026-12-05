"""Nominal component placements for the reusable Halo80 panel subassembly.

The output is a build manifest, not a mechanical qualification. Coordinates are
millimetres in the panel frame; rotations are degrees and applied X, Y, then Z.
"""
from collections import Counter
import json
import math
from pathlib import Path

items = []
def put(part, x, y, z, rx=0, ry=0, rz=0):
    items.append({"part": part, "position_mm": [x, y, z], "rotation_deg": [rx, ry, rz]})

put("W80-TRAY", 0, 240, -175)
for z in (-175, 173): put("W80-TRAY-END", 2, 242, z)
put("W80-GEL-LOWER", 4, 242, -171)
put("W80-GEL-CORE", 4, 244, -171)
put("W80-GEL-UPPER", 4, 247, -171)
for x in (2, 280): put("W80-GEL-RAIL-V2", x, 248, -171)
put("W80-GUTTER-V2", 284, 242, -173)
put("W80-GUTTER-SLOPE-V2", 297, 243, -173, ry=-90)
put("W80-GUTTER-SLOPE-V2", 285, 243, 173, ry=90)
put("W80-STRAINER", 291, 243, 0)
put("W80-DRAIN-GASKET", 291, 239, 0)
put("W80-DRAIN", 291, 229, 0)
put("W80-BOOT", 291, 221, 0)
put("W80-BOTTLE-GASKET", 291, 218, 0)
put("W80-BOTTLE-LID", 291, 219, 0)
put("W80-BOTTLE-V2", 291, 38, 0)
put("W80-BOTTLE-CRADLE-V3", 291, 37, 0)
put("W80-BOTTLE-HANGER-V3", 245, 35, -3)
put("W80-VENT", 303, 218, 0)
put("W80-VENT-MEMBRANE", 303, 222, 0)
for x in (10, 270):
    for z in (-160, 160):
        put("W80-POST", x, -20, z)
        put("W80-FOOT-V2", x, -26, z)
        put("W80-M4-INSERT", x, -20, z)
        put("B80_H3-HANDLE-BOLT", x, -12, z, rx=180)
        put("W80-POST-COLLAR", x, 230, z)
put("W80-COVER", 0, 249, -175)
# Reuse a thin retainer section as a drip edge bonded beneath the low end of
# the sloping cover; its top face follows the roof's -7/30 slope.
slope = math.atan2(-7, 30)
put("W80-GEL-RAIL-V2", 294 + math.sin(slope), 270.4 - math.cos(slope), -171,
    rz=math.degrees(slope))
for z in (-175, 173): put("W80-COVER-END", 0, 249, z)
for x in (0, 298): put("W80-GASKET-LONG", x, 248, -175)
for z in (-175, 173): put("W80-GASKET-END", 2, 248, z)
for z in (-110, 90):
    put("W80-COVER-CLIP", 0, 248, z)
    put("W80-CLIP-PAD", -2, 244, z)
    put("W80-COVER-CLIP", 300, 248, z + 20, ry=180)
    put("W80-CLIP-PAD", 300, 244, z)
for z in (-170, 90): put("W80-BRIDGE-V2", -60, 30, z)
for z in (-120, 120):
    put("W80-M4-INSERT", -48, 17, z)
    put("B80_H3-HANDLE-BOLT", -48, 21, z)
put("W80-VENT", 100, 289, -172, rx=-90)
put("W80-VENT-MEMBRANE", 100, 289, -176, rx=-90)
put("W80-VENT", 100, 289, 172, rx=90)
put("W80-VENT-MEMBRANE", 100, 289, 176, rx=90)

counts = Counter(item["part"] for item in items)
assert len([name for name in counts if name.startswith("W80-")]) == 30
assert len(counts) == 31 and "B80_H3-HANDLE-BOLT" in counts
result = {"new_part_designs": 30, "reused_core_part_designs": 1, "instances_per_panel": len(items),
          "quantities": dict(sorted(counts.items())), "placements": items}
Path(__file__).with_name("panel_manifest.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf8")
print(f"30 new and 1 reused core part design; {len(items)} instances per panel")
