"""Build a reviewable inventory from the logged closed-assembly MCP result."""

from collections import Counter
import json
import ntpath
from pathlib import Path

root = Path(__file__).resolve().parent
rows = [json.loads(line) for line in (root / "mcp_log.jsonl").read_text(encoding="utf-8").splitlines()]
snapshots = [r["result"] for r in rows if r["name"] == "list_components"
             and isinstance(r["result"], dict) and r["result"].get("count") == 117]
snapshot = next(s for s in reversed(snapshots) if any(
    ntpath.basename(c.get("path", "")).upper() == "H3-SKID.SLDPRT" for c in s["components"]))
components = snapshot["components"]
inventory = Counter(ntpath.basename(c["path"]).upper() for c in components)

# These are modeled functions, not a released materials or manufacturing specification.
groups = {
    "Structure and collector": [
        ("H3-SKID", "5 mm base plate"),
        ("H2-FOOT-V3", "Foot"), ("H2-FOOT-SPACER", "Foot spacer"),
        ("H2-M6-BOLT-V3", "Foot bolt envelope"), ("H2-M6-NUT", "Foot nut envelope"),
        ("H2-LEG", "Collector support leg"), ("H3-LEG-SOCKET", "Leg socket"),
        ("H2-COLLECTOR-V2", "Sloped condensate pan"),
        ("H3-PEDESTAL-V2", "Inner platform support"), ("H3-THERMAL-BREAK-V2", "Load-bearing support insulation ring"),
        ("H3-PLATFORM", "Cartridge support platform"),
    ],
    "Seven capture cartridges": [
        ("H3-CASSETTE", "Sorbent cup"), ("H3-CASSETTE-COLLAR", "Cup locating collar"),
        ("H3-GEL-LOWER", "Lower sorbent layer envelope"), ("H3-GEL-CORE", "Core sorbent layer envelope"),
        ("H3-GEL-UPPER", "Upper sorbent layer envelope"), ("H3-CASSETTE-SEAL", "Cup rim seal"),
        ("H3-CASSETTE-RETAINER", "Cup retainer"),
    ],
    "Cover and retention": [
        ("H3-COVER-V2", "Transparent condensing cover"), ("H3-COVER-SEAL-V2", "Gapped cover gasket"),
        ("H3-COVER-CLIP-V2", "Cover clip envelope"), ("H3-CLIP-PAD", "Clip pad"),
        ("H3-HANDLE-POST-V2", "Cover handle post"), ("H3-HANDLE-RING", "Cover handle ring"),
        ("H3-HANDLE-BOLT", "Handle bolt envelope"), ("H3-HANDLE-WASHER", "Handle washer"),
    ],
    "Drain and collection vessel": [
        ("H3-STRAINER", "Perforated drain strainer"), ("H3-STRAINER-RETAINER", "Strainer retainer"),
        ("H3-DRAIN", "Hollow drain bulkhead"), ("H3-DRAIN-GASKET", "Drain gasket"),
        ("H2-DRAIN-NUT", "Drain nut envelope"), ("H3-BOTTLE-LID", "Collection-vessel lid"),
        ("H3-LID-SKIRT", "Lid skirt"), ("H3-BOTTLE-GASKET", "Vessel gasket"),
        ("H3-BOTTLE-BOOT", "Vessel connection boot"), ("H2-BOTTLE", "Collection vessel"),
        ("H3-BOTTLE-SOCKET", "Vessel support socket"), ("H3-VENT-BODY", "Vessel vent body"),
        ("H3-VENT-MEMBRANE", "Vessel vent membrane envelope"),
    ],
    "Optional environment indicator": [
        ("H3-SENSOR-MOUNT", "Sensor mount"), ("H3-SENSOR-BOX", "Sensor enclosure"),
        ("H3-SENSOR-BOARD", "Circuit-board envelope"), ("H3-SENSOR-BATTERY", "Coin-cell envelope"),
        ("H3-SENSOR-DISPLAY", "Display envelope"), ("H3-SENSOR-LID-GASKET", "Enclosure lid gasket"),
        ("H3-SENSOR-LID", "Enclosure lid"), ("H3-SENSOR-LENS", "Display lens"),
        ("H3-SENSOR-VENT", "Sensor vent"), ("H3-SENSOR-VENT-MEMBRANE", "Sensor vent membrane envelope"),
        ("H3-SENSOR-PROBE", "Sensor probe envelope"),
    ],
}

specified = {name + ".SLDPRT" for entries in groups.values() for name, _ in entries}
assert specified == set(inventory), (sorted(specified - set(inventory)), sorted(set(inventory) - specified))
assert len(inventory) == 50 and len(components) == 117

lines = [
    "# Halo50 — modeled parts and build status", "",
    "**Status: concept assembly, not a manufacturing release or a validated water purifier.** "
    "The inventory below describes the closed regeneration-state assembly. It has 50 distinct "
    "native part files and 117 component instances. A number of named parts are simplified "
    "envelopes. The `parts` folder also contains unused development variants; the entries below "
    "are the files referenced by the closed assembly.", "",
    "- [Closed native assembly](HelioPure_Halo50.SLDASM) and "
    "[STEP AP214 export](HelioPure_Halo50_AP214.step).",
    "- [Closed isometric view](views/closed_iso.png), "
    "[capture isometric view](views/capture_iso.png), and "
    "[capture top view](views/capture_top.png).",
    "- [Capture-state assembly](HelioPure_Halo50_Capture.SLDASM) is a separate explanatory "
    "copy with the cover, handle and clips removed; it is not a motion simulation or a storage solution for them.",
    "- [Research, calculations, economics and open engineering work](RESEARCH_AND_ECONOMICS.md).",
    "- [Proposed prototype verification plan](PROTOTYPE_TEST_PLAN.md).",
    "- [CAD verification record](CAD_VERIFICATION.json) and [snapshot checker](verify_cad_snapshot.py).", "",
    "## Modeled component inventory", "",
    "Quantities count instances in the closed assembly. The descriptions identify modeled purpose, "
    "not qualified materials, tolerances, supplier parts, thread details or a manufacturing process.", "",
]
for group, entries in groups.items():
    lines += [f"### {group}", "", "| Native part | Modeled purpose | Qty |", "|---|---|---:|"]
    for name, role in entries:
        fn = name + ".SLDPRT"
        lines.append(f"| [{name}](parts/{fn}) | {role} | {inventory[fn]} |")
    lines.append("")

lines += [
    "## CAD checks and limitations", "",
    "The closed assembly rebuilt successfully and SolidWorks reported zero overlapping solid "
    "component pairs with touching faces excluded. The overall reported bounding box is "
    "500 × 493 × 400 mm. The AP214 export was reimported into SolidWorks as 117 components; "
    "its bounding box matched and it also reported no solid overlaps. The approximately 6.99 kg "
    "calculated assembly mass uses assigned and "
    "placeholder material densities and is not a weighed product. The modeled 6061 base is "
    "2.697 kg versus 5.020 kg for the preceding modeled base, a 46.3% mass reduction; "
    "plate stiffness, production cost and service behavior are unverified.", "",
    "Selected SolidWorks minimum-distance measurements in the nominal assembly:", "",
    "| Interface | Minimum distance |", "|---|---:|",
    "| Each of the three support sectors to collector and to insulation ring | 0 mm |",
    "| Insulation ring to platform | 0 mm |",
    "| Sample cartridge to platform / locating collar | 0 mm / 0.2 mm |",
    "| Vessel to gasket / gasket to lid | 0 mm / 0 mm |",
    "| Cover to gasket / sample clip to pad / pad to cover | 0 mm / 0 mm / 0 mm |",
    "| Sample leg to socket | 0.1 mm |", "",
    "These are minimum distances, not proofs of compression, continuous sealing, fastener "
    "engagement or load transfer. In particular, the leg/socket clearance requires a defined "
    "retention method.", "",
    "All 117 components are fixed at their nominal transforms; there are no assembly mates or "
    "articulated operating joints. A successful rebuild and clash check do not prove the parts "
    "are retained, sealed, manufacturable or functional. The insulation ring contacts the "
    "supports and platform in the nominal model, but its strength and retention are unqualified. "
    "The clips, fasteners, sensor components "
    "and porous membranes need detailed engineering. Several joints require a defined method of "
    "attachment. The exact open/close sequence, tolerances and tool access require testing.", "",
    "The sorbent layers are geometric placeholders. Thermal and mass transport, real yield, "
    "venting, weather resistance, water-contact safety, structural loads and commercial cost "
    "have not been validated. Do not consume condensate without an independently designed and "
    "verified water treatment and testing process.", "",
    "Run `python generate_bom.py` in this folder to rebuild this inventory from the logged "
    "117-instance closed-assembly result. `python verify_cad_snapshot.py` checks the logged "
    "cartridge transforms against the Lean certificate's coordinates and inspects the AP214 "
    "file and logged reimport result; rerun the SolidWorks checks after any CAD change.", "",
]
(root / "BOM_AND_BUILD_STATUS.md").write_text("\n".join(lines), encoding="utf-8")
print(f"Wrote {len(inventory)} part rows and {len(components)} instances")
