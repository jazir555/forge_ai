"""Check logged Halo80 CAD snapshots and produce its modeled bill of materials.

The log is a snapshot of prior SolidWorks calls, not a live interrogation of a
modified model. Re-run the CAD checks and update the log after any CAD edit.
"""
from collections import Counter
import json
import math
import ntpath
from pathlib import Path
import re

root = Path(__file__).resolve().parent
events = [json.loads(line) for line in (root / "mcp_log.jsonl").read_text(encoding="utf-8").splitlines()]
def latest_components(count):
    return next(e["result"] for e in reversed(events) if e["name"] == "list_components"
                and isinstance(e["result"], dict) and e["result"].get("count") == count)

top = latest_components(121)
panel = latest_components(68)
core = [c for c in top["components"] if c["path"].lower().endswith(".sldprt")]
panels = [c for c in top["components"] if c["path"].lower().endswith("w80_panel.sldasm")]
assert len(core) == 117 and len(panels) == 4
assert len({ntpath.normcase(c["path"]) for c in core}) == 50
assert len({ntpath.normcase(c["path"]) for c in panel["components"]}) == 31
assert all(c["fixed"] for c in top["components"] + panel["components"])
assert not top.get("mates") and not panel.get("mates")

all_parts = core + panel["components"] * 4
paths = {ntpath.normcase(c["path"]): c["path"] for c in all_parts}
assert len(all_parts) == 389 and len(paths) == 80
assert all(Path(path).is_file() for path in paths.values())

manifest = json.loads((root / "panel_manifest.json").read_text(encoding="utf-8"))
actual = Counter((ntpath.splitext(ntpath.basename(c["path"]))[0].upper(),
                  tuple(round(v, 3) for v in c["position_mm"])) for c in panel["components"])
expected = Counter((c["part"].upper(), tuple(round(v, 3) for v in c["position_mm"]))
                   for c in manifest["placements"])
assert actual == expected, (actual - expected, expected - actual)
def matrix(angles):
    rx, ry, rz = map(math.radians, angles)
    ca, sa = math.cos(rx), math.sin(rx)
    cb, sb = math.cos(ry), math.sin(ry)
    cc, sc = math.cos(rz), math.sin(rz)
    return (cc*cb, cc*sb*sa-sc*ca, cc*sb*ca+sc*sa,
            sc*cb, sc*sb*sa+cc*ca, sc*sb*ca-cc*sa, -sb, cb*sa, cb*ca)
def same_rotation(a, b):
    return all(abs(x-y) < 1e-6 for x,y in zip(matrix(a), matrix(b)))
actual_by_key = {(ntpath.splitext(ntpath.basename(c["path"]))[0].upper(),
                  tuple(round(v, 3) for v in c["position_mm"])): c for c in panel["components"]}
for placement in manifest["placements"]:
    key = (placement["part"].upper(), tuple(round(v, 3) for v in placement["position_mm"]))
    assert same_rotation(actual_by_key[key]["rotation_deg"], placement["rotation_deg"]), key
expected_yaws = {(280,0,0):0, (-280,0,0):180, (0,0,230):-90, (0,0,-230):90}
assert {tuple(c["position_mm"]) for c in panels} == set(expected_yaws)
for c in panels:
    assert same_rotation(c["rotation_deg"], [0, expected_yaws[tuple(c["position_mm"])], 0])

core_gel = [c for c in core if ntpath.basename(c["path"]).upper() == "B80_H3-GEL-UPPER.SLDPRT"]
expected_centers = {(0,0), (80,0), (40,69.283), (-40,69.283), (-80,0), (-40,-69.283), (40,-69.283)}
assert len(core_gel) == 7
assert {(c["position_mm"][0], c["position_mm"][2]) for c in core_gel} == expected_centers
assert all(c["position_mm"][1] == 325 and
           all(abs(a-b) < .001 for a,b in zip(c["bounding_box_mm"]["size_mm"], [72,1,72])) for c in core_gel)
panel_gel = next(c for c in panel["components"] if ntpath.basename(c["path"]).upper() == "W80-GEL-UPPER.SLDPRT")
assert all(abs(a-b) < .001 for a,b in zip(panel_gel["bounding_box_mm"]["size_mm"], [278,1,342]))

fasteners = {}
for e in events:
    r = e.get("result", {})
    if e["name"] != "measure_distance" or not isinstance(r, dict):
        continue
    pair = r.get("between", [])
    if len(pair) == 2 and pair[1] == "B80_H3-SKID-V2-1" and re.fullmatch(r"W80_PANEL-[1-4]/W80-M4-INSERT-[56]", pair[0]):
        fasteners[pair[0]] = r["distance_mm"]
assert len(fasteners) == 8 and all(distance == 0 for distance in fasteners.values())

step = (root / "HelioPure_Halo80_AP214.step").read_text(encoding="utf-8", errors="replace")
assert "STEP AP214" in step[:1000] and "AUTOMOTIVE_DESIGN" in step[:1000]
assert step.count("MANIFOLD_SOLID_BREP") == 80
# 117 direct core occurrences, four panel occurrences, and one 68-part panel definition.
assert step.count("NEXT_ASSEMBLY_USAGE_OCCURRENCE") == 189

counts = Counter(ntpath.normcase(c["path"]) for c in all_parts)
live_path = root / "LIVE_INVENTORY.json"
if live_path.exists():
    live = json.loads(live_path.read_text(encoding="utf-8"))
    assert Counter(live["unique_part_files_and_quantities"]) == counts
    assert live["suppressed_component_nodes"] == 0 and not live["missing_references"]
report = {"core_instances": 117, "panel_subassemblies": 4, "parts_per_panel": 68,
          "physical_part_instances": 389, "distinct_part_files": 80,
          "all_referenced_part_files_exist": True, "panel_transforms_match_manifest": True,
          "central_and_panel_gel_dimensions_match_layout_assumptions": True,
          "all_components_fixed_without_mates": True,
          "base_mount_insert_contacts_checked": len(fasteners),
          "step_ap214_unique_breps": 80, "step_hierarchical_occurrences": 189,
          "scope": "CAD snapshot, nominal geometry and STEP text only; not engineering validation."}
if live_path.exists():
    report["live_nested_inventory_matches_snapshot"] = True

imports = [i for i,e in enumerate(events) if e["name"] == "open_assembly"
           and e.get("args",{}).get("path", "").lower().endswith("heliopure_halo80_ap214.step")
           and isinstance(e.get("result"),dict) and e["result"].get("imported")]
if imports:
    i = imports[-1]
    report["step_reimport_top_level_components"] = events[i]["result"]["components"]
    if i + 2 < len(events) and events[i+1]["name"] == "get_assembly_bounding_box" and events[i+2]["name"] == "check_interference":
        report["step_reimport_bbox_mm"] = events[i+1]["result"]["bounding_box_mm"]["size_mm"]
        report["step_reimport_interferences"] = events[i+2]["result"]["count"]
(root / "CAD_VERIFICATION.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")

lines = ["# Halo80 — modeled bill of materials and build status", "",
    "**Development concept, not a production release or validated water purifier.** "
    "The full design contains 80 distinct part files and 389 physical part instances: "
    "117 inherited core parts plus four 68-part panel instances. Each panel has 30 new "
    "part designs and reuses the core's M4 bolt design. Assembly files are not counted as parts.", "",
    "- [Native assembly](HelioPure_Halo80.SLDASM), [panel subassembly](W80_PANEL.SLDASM), "
    "[STEP AP214](HelioPure_Halo80_AP214.step), and [isometric view](views/halo80_iso.png).",
    "- [Capture-phase view](views/halo80_capture_iso.png) and [capture-state assembly](HelioPure_Halo80_Capture.SLDASM) "
    "show the four panel covers removed while the core cover remains fitted. This is a separate "
    "illustrative state; it does not simulate cover motion or storage.",
    "- [Design and cost basis](ARCHITECTURE.md), [scale calculation](scale_analysis.json), "
    "[test plan](PROTOTYPE_TEST_PLAN.md), [Lean certificate](layout_certificate.lean), "
    "[CAD verification record](CAD_VERIFICATION.json), and [live nested inventory](LIVE_INVENTORY.json).",
    "- [Independent Halo50 checkpoint](../checkpoints/Halo50_2026-12-04/CHECKPOINT.md).", "",
    "Quantities include all four copies of the panel. File names are the modeled parts, "
    "not validated supplier selections or manufacturing specifications.", ""]
for title, condition in [("Inherited core designs", lambda n: n.startswith("B80_")),
                         ("New panel designs", lambda n: n.startswith("W80-"))]:
    lines += [f"## {title}", "", "| Native part | Total qty |", "|---|---:|"]
    selected = sorted((path, counts[key]) for key,path in paths.items() if condition(ntpath.basename(path).upper()))
    for path, qty in selected:
        name = ntpath.basename(path)
        folder = "native" if name.upper().startswith("B80_") else "parts"
        lines.append(f"| [{name}](<{folder}/{name}>) | {qty} |")
    lines.append("")
lines += ["## Checks and remaining work", "",
    "The panel and full assembly each rebuilt with zero detected solid interference pairs. "
    "The full assembly bounding box is approximately 1226 × 493 × 1126 mm; its calculated "
    "mass is approximately 13.93 kg with assigned and placeholder densities. All parts are "
    "fixed at nominal transforms without assembly mates. Touching faces, unmodeled threads, "
    "deformation and material behavior are not established by these checks.", "",
    "The model includes eight base mounting bolts and recessed foot fasteners. The modeled "
    "M4 inserts are smooth clearance envelopes, and the post saddles have clearance: "
    "thread specification, insert retention, saddle clamping, cover-end joining, clips, "
    "sealing and load capacity still require design and test. The sorbent and vent membranes "
    "are geometric placeholders. No water yield, treatment performance, lifetime cost or "
    "commercial advantage has been demonstrated.", "",
    "Run `python panel_manifest.py`, `python analyze_scale.py` and `python verify_and_bom.py` "
    "to regenerate the local records after acquiring new SolidWorks snapshots.", ""]
(root / "BOM_AND_BUILD_STATUS.md").write_text("\n".join(lines), encoding="utf-8")
print(json.dumps(report, indent=2))
