"""Read the active SolidWorks assembly's nested component inventory.

Requires the user's SolidWorks session and the supplied upstream MCP binding.
This read-only check complements the logged MCP snapshots; it does not rebuild
the model or qualify any physical behavior.
"""
from collections import Counter
import json
import os
from pathlib import Path
import sys

root = Path(__file__).resolve().parent
upstream = Path(r"C:\Users\mmeadow\Documents\solidworks-mcp-upstream\src")
sys.path.insert(0, str(upstream))
from solidworks_mcp import binding

sw = binding.connect()
module = binding.module()
doc = binding.wrap(sw.ActiveDoc, module.IModelDoc2)
expected = root / "HelioPure_Halo80.SLDASM"
if doc is None or os.path.normcase(doc.GetPathName()) != os.path.normcase(str(expected)):
    raise RuntimeError("Activate the closed Halo80 native assembly before running this check.")
asm = binding.wrap(doc, module.IAssemblyDoc)
components = [binding.wrap(c, module.IComponent2) for c in (asm.GetComponents(False) or ())]
paths = [c.GetPathName() for c in components]
parts = [p for p in paths if p.lower().endswith(".sldprt")]
subassemblies = [p for p in paths if p.lower().endswith(".sldasm")]
counts = Counter(os.path.normcase(p) for p in parts)
suppressed = sum(bool(c.IsSuppressed()) for c in components)
missing = [p for p in paths if not os.path.isfile(p)]
assert len(components) == 393 and len(parts) == 389 and len(counts) == 80
assert len(subassemblies) == 4 and not suppressed and not missing
assert all(os.path.commonpath([str(root), p]).lower() == str(root).lower() for p in paths)
report = {"assembly": str(expected), "component_nodes": len(components),
          "part_instances": len(parts), "unique_part_files": len(counts),
          "panel_subassembly_instances": len(subassemblies),
          "suppressed_component_nodes": suppressed, "missing_references": missing,
          "all_references_within_halo80": True,
          "unique_part_files_and_quantities": dict(sorted(counts.items())),
          "scope": "Live SolidWorks component inventory, not physical qualification."}
(root / "LIVE_INVENTORY.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
print(f"{len(parts)} part instances, {len(counts)} unique part files, {len(subassemblies)} panel instances; no suppressed or missing references")
