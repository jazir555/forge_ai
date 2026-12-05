"""Cross-check the logged native CAD snapshot and AP214 export against the design.

Run after querying list_components in the closed native assembly. This checks the
logged snapshot and the STEP text; it is not a substitute for a fresh CAD rebuild,
physical tests, or Lean's independent arithmetic proof.
"""
import json
import ntpath
from pathlib import Path
import re

root = Path(__file__).resolve().parent
rows = [json.loads(line) for line in (root / "mcp_log.jsonl").read_text(encoding="utf8").splitlines()]
snapshots = [row["result"] for row in rows if row["name"] == "list_components"
             and isinstance(row["result"], dict) and row["result"].get("count") == 117]
snapshot = snapshots[-1]
components = snapshot["components"]
unique = {ntpath.normcase(c["path"]) for c in components}
assert len(components) == 117 and len(unique) == 50
assert all(c["fixed"] and Path(c["path"]).is_file() for c in components)
assert not snapshot.get("mates")

# The same integer-micrometre centers appear in packing_certificate.lean.
expected_um = {(0, 0), (80000, 0), (40000, 69283), (-40000, 69283),
               (-80000, 0), (-40000, -69283), (40000, -69283)}
layers = {
    "H3-CASSETTE": 318, "H3-CASSETTE-COLLAR": 318,
    "H3-CASSETTE-SEAL": 325, "H3-CASSETTE-RETAINER": 326,
    "H3-GEL-LOWER": 320, "H3-GEL-CORE": 322, "H3-GEL-UPPER": 325,
}
for name, height_mm in layers.items():
    parts = [c for c in components if re.fullmatch(re.escape(name) + r"-\d+", c["name"])]
    assert len(parts) == 7, (name, len(parts))
    actual = {(round(c["position_mm"][0] * 1000), round(c["position_mm"][2] * 1000)) for c in parts}
    assert actual == expected_um, name
    assert all(abs(c["position_mm"][1] - height_mm) < .001 for c in parts), name

step = (root / "HelioPure_Halo50_AP214.step").read_text(encoding="utf8", errors="replace")
assert "STEP AP214" in step[:1000] and "AUTOMOTIVE_DESIGN" in step[:1000]
assert step.count("NEXT_ASSEMBLY_USAGE_OCCURRENCE") == 117
assert step.count("MANIFOLD_SOLID_BREP") == 50

# Evidence of the separately performed SolidWorks import, including its measured
# bounding box and interference result, follows the import in the MCP log.
index = next(i for i in reversed(range(len(rows))) if rows[i]["name"] == "open_assembly"
             and rows[i]["args"].get("path", "").lower().endswith("heliopure_halo50_ap214.step")
             and rows[i]["result"].get("imported"))
assert rows[index]["result"]["components"] == 117
box = rows[index + 1]
clashes = rows[index + 2]
assert box["name"] == "get_assembly_bounding_box" and box["result"]["bounding_box_mm"]["size_mm"] == [500.0, 493.0, 400.0]
assert clashes["name"] == "check_interference" and clashes["result"]["count"] == 0

report = {
    "closed_assembly_instances": 117,
    "distinct_referenced_part_files": 50,
    "all_component_files_exist": True,
    "all_components_fixed_and_no_mates": True,
    "seven_positions_for_each_cartridge_layer_match_lean_micrometre_centers": True,
    "step_ap214_occurrences": 117,
    "step_ap214_distinct_manifold_breps": 50,
    "step_reimport_components": 117,
    "step_reimport_bounding_box_mm": [500, 493, 400],
    "step_reimport_solid_interferences": 0,
    "scope": "CAD and finite geometry only; no physical, thermal, water safety or commercial validation.",
}
(root / "CAD_VERIFICATION.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf8")
print(json.dumps(report, indent=2))
