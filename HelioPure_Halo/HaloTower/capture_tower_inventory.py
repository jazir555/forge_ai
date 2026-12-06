"""Read a saved tower assembly from the live SolidWorks session.

This inventory does not establish fluid integrity or water safety.
"""
from collections import Counter
import json
import os
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
sys.path.insert(0, r"C:\Users\mmeadow\Documents\solidworks-mcp-upstream\src")
from solidworks_mcp import binding

sw = binding.connect()
module = binding.module()
doc = binding.wrap(sw.ActiveDoc, module.IModelDoc2)
expected = root / (sys.argv[1] if len(sys.argv) > 1 else "HelioPure_Tower_CONCEPT.SLDASM")
if doc is None or os.path.normcase(doc.GetPathName()) != os.path.normcase(str(expected)):
    raise RuntimeError("Activate the saved tower concept before running this check.")
asm = binding.wrap(doc, module.IAssemblyDoc)
components = [binding.wrap(c, module.IComponent2) for c in (asm.GetComponents(False) or ())]
paths = [c.GetPathName() for c in components]
parts = [p for p in paths if p.lower().endswith(".sldprt")]
subassemblies = [p for p in paths if p.lower().endswith(".sldasm")]
counts = Counter(os.path.normcase(p) for p in parts)
states = [int(c.GetSuppression2()) for c in components]
suppressed = sum(state == 0 for state in states)
lightweight = sum(state in (1, 4) for state in states)
other_states = sorted(set(state for state in states if state not in (0, 1, 2, 3, 4)))
missing = [p for p in paths if not os.path.isfile(p)]
external = [p for p in paths if os.path.commonpath([str(root), p]).lower() != str(root).lower()]
report = {"assembly": str(expected), "component_nodes": len(components),
          "part_instances": len(parts), "unique_part_files": len(counts),
          "stage_subassembly_instances": len(subassemblies),
          "suppressed_component_nodes": suppressed, "lightweight_component_nodes": lightweight,
          "unexpected_component_states": other_states, "missing_references": missing,
          "external_references": external,
          "unique_part_files_and_quantities": dict(sorted(counts.items())),
          "scope": "Live SolidWorks component inventory, not physical qualification."}
if "_T4_Clamped_" in expected.name:
    output = "T4_CLAMP_INVENTORY.json"
elif "_T5_" in expected.name:
    output = "TOWER_INVENTORY_T5.json"
elif "_P3_" in expected.name:
    output = "TOWER_INVENTORY_P3.json"
elif "_P2_" in expected.name:
    output = "TOWER_INVENTORY_P2.json"
else:
    output = "TOWER_INVENTORY.json"
(root / output).write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(json.dumps({k:v for k,v in report.items() if k != "unique_part_files_and_quantities"}, indent=2))
if suppressed or lightweight or other_states or missing or external:
    raise SystemExit("Inventory contains suppressed, lightweight, unexpected, missing, or external references; resolve before geometry checks.")
