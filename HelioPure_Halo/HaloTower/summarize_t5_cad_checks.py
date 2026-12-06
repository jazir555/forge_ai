"""Extract the T5 geometry evidence from the SolidWorks MCP operation log.

These sampled checks are not a watertightness or performance certification.
Run after the corresponding tower/stage geometry checks and inventory capture.
"""
import json
from pathlib import Path


ROOT = Path(__file__).resolve().parent
entries = [json.loads(line) for line in (ROOT / "mcp_log.jsonl").read_text(encoding="utf-8").splitlines()]


def last_index(predicate):
    for i in range(len(entries) - 1, -1, -1):
        if predicate(entries[i]):
            return i
    raise RuntimeError("Required CAD evidence is missing from the MCP log")


def after(index, name, stop_names=()):
    for entry in entries[index + 1:]:
        if entry["name"] == name:
            if not entry["result"].get("ok"):
                raise RuntimeError(f"Recorded {name} failed")
            return entry["result"]
        if entry["name"] in stop_names:
            break
    raise RuntimeError(f"No {name} found in the expected log interval")


def interference_after_saved(filename):
    i = last_index(lambda e: e["name"] == "save_assembly" and
                   Path(e["args"].get("path", "")).name.lower() == filename.lower())
    result = after(i, "check_interference", ("save_assembly", "open_assembly", "new_assembly"))
    if result["count"]:
        raise RuntimeError(f"Interference found following save of {filename}")
    return result["count"]


def point(component, xyz, expected_inside):
    i = last_index(lambda e: e["name"] == "measure_distance" and
                   e["args"].get("component_a") == component and
                   e["args"].get("point_mm") == xyz)
    result = entries[i]["result"]
    if not result.get("ok") or result.get("inside") is not expected_inside:
        raise RuntimeError(f"Unexpected sampled point result: {component} {xyz}: {result}")
    return {"component": component, "point_mm": xyz,
            "inside": result["inside"], "nearest_surface_distance_mm": result["distance_mm"]}


regular = interference_after_saved("HelioPure_Tower_Stage_T5.SLDASM")
top = interference_after_saved("HelioPure_Tower_Stage_T5_TOP.SLDASM")
tower_save_i = last_index(lambda e: e["name"] == "save_assembly" and
                          Path(e["args"].get("path", "")).name.lower() == "heliopure_tower_t5_concept.sldasm")
tower_sample_i = last_index(lambda e: e["name"] == "measure_distance" and
                            e["args"].get("component_a") == "HelioPure_Tower_Stage_T5-1/T5-GLAND-L2-1")
tower_checks = [e["result"] for e in entries[tower_save_i + 1:tower_sample_i]
                if e["name"] == "check_interference"]
if not tower_checks or not tower_checks[-1].get("ok") or tower_checks[-1]["count"]:
    raise RuntimeError("Resolved tower interference check is absent or nonzero")
tower = tower_checks[-1]["count"]
step_i = last_index(lambda e: e["name"] == "open_assembly" and
                    e["args"].get("path", "").lower().endswith("t5_concept_ap214.step"))
step_open = entries[step_i]["result"]
step_mass = after(step_i, "get_mass_properties", ("open_assembly",))
step_clash = after(step_i, "check_interference", ("open_assembly",))
if not step_open.get("ok") or step_clash["count"] != 0:
    raise RuntimeError("STEP reimport or interference check failed")
if step_open["components"] != 25 or step_mass["mass_properties"]["bounding_box_mm"]["size_mm"] != [340.0, 1069.0, 340.0]:
    raise RuntimeError("Unexpected STEP component count or bounding box")
header = (ROOT / "HelioPure_Tower_T5_CONCEPT_AP214.step").read_bytes()[:2048].decode("ascii", "replace")
if "STEP AP214" not in header or "AUTOMOTIVE_DESIGN" not in header:
    raise RuntimeError("STEP header does not identify AP214")

inventory = json.loads((ROOT / "TOWER_INVENTORY_T5.json").read_text(encoding="utf-8"))
if (inventory["part_instances"] != 617 or inventory["unique_part_files"] != 46 or
    inventory["stage_subassembly_instances"] != 8 or inventory["suppressed_component_nodes"] or
    inventory["lightweight_component_nodes"] or inventory["missing_references"] or
    inventory["external_references"] or inventory["unexpected_component_states"]):
    raise RuntimeError("Resolved inventory differs from the recorded T5 baseline")

stage = "HelioPure_Tower_Stage_T5-1/"
samples = [
    point("T5-FEED-MANIFOLD-1", [-108, -2.5, -81], True),
    point("T5-REJECT-MANIFOLD-1", [-108, -4.5, -81], True),
    point("T5-MANIFOLD-BACK-COVER-1", [-108, -7, -81], True),
    point(stage + "T5-FEED-MANIFOLD-1", [-108, 307, -81], False),
    point(stage + "T5-REJECT-MANIFOLD-1", [108, 303.5, 81], False),
    point(stage + "T5-GLAND-L2-1", [-106.1, 374, -81], True),
    point("HelioPure_Tower_Stage_T5-2/T5-MANIFOLD-BACK-COVER-1", [-108, 374, -81], False),
    point(stage + "T5-GLAND-L2-2", [1.9, 373, 128], True),
    point(stage + "T5-PRODUCT-RISER-1", [0, 372.5, 128], False),
    point("HelioPure_Tower_Stage_T5_TOP-1/T5-PRODUCT-END-PLUG-2", [0, 883.5, -128], True),
    point(stage + "T5-PRODUCT-RISER-1", [0, 345.7, 126.6], False),
    point(stage + "T5-PRODUCT-RISER-1", [0, 345.7, 129.4], True),
    point(stage + "T5-PRODUCT-RISER-2", [0, 345.7, -126.6], False),
    point(stage + "T5-PRODUCT-RISER-2", [0, 345.7, -129.4], True),
]
report = {
    "source": "SolidWorks MCP log and resolved T5 inventory",
    "solid_interference_counts": {"regular_stage": regular, "top_stage": top,
                                  "native_tower": tower, "step_reimport": step_clash["count"]},
    "step_ap214": {"top_level_components": step_open["components"],
                   "bounding_box_mm": step_mass["mass_properties"]["bounding_box_mm"]["size_mm"]},
    "native_inventory": {k: inventory[k] for k in ("part_instances", "unique_part_files",
                         "stage_subassembly_instances", "suppressed_component_nodes",
                         "lightweight_component_nodes", "missing_references", "external_references")},
    "sampled_points": samples,
    "scope": "Logged geometry checks and point samples only. These do not prove a continuous or leak-tight fluid path, seal compression, valid materials, heat transfer, water safety, performance or cost.",
}
(ROOT / "T5_CAD_VERIFICATION.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(json.dumps({k: v for k, v in report.items() if k != "sampled_points"}, indent=2))
print(f"Validated {len(samples)} sampled point observations.")
