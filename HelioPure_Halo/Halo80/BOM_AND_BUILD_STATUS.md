# Halo80 — modeled bill of materials and build status

**Development concept, not a production release or validated water purifier.** The full design contains 80 distinct part files and 389 physical part instances: 117 inherited core parts plus four 68-part panel instances. Each panel has 30 new part designs and reuses the core's M4 bolt design. Assembly files are not counted as parts.

- [Native assembly](HelioPure_Halo80.SLDASM), [panel subassembly](W80_PANEL.SLDASM), [STEP AP214](HelioPure_Halo80_AP214.step), and [isometric view](views/halo80_iso.png).
- [Capture-phase view](views/halo80_capture_iso.png) and [capture-state assembly](HelioPure_Halo80_Capture.SLDASM) show the four panel covers removed while the core cover remains fitted. This is a separate illustrative state; it does not simulate cover motion or storage.
- [Design and cost basis](ARCHITECTURE.md), [scale calculation](scale_analysis.json), [test plan](PROTOTYPE_TEST_PLAN.md), [Lean certificate](layout_certificate.lean), [CAD verification record](CAD_VERIFICATION.json), and [live nested inventory](LIVE_INVENTORY.json).
- [Independent Halo50 checkpoint](../checkpoints/Halo50_2026-12-04/CHECKPOINT.md).

Quantities include all four copies of the panel. File names are the modeled parts, not validated supplier selections or manufacturing specifications.

## Inherited core designs

| Native part | Total qty |
|---|---:|
| [B80_H2-BOTTLE.SLDPRT](<native/B80_H2-BOTTLE.SLDPRT>) | 1 |
| [B80_H2-COLLECTOR-V2.SLDPRT](<native/B80_H2-COLLECTOR-V2.SLDPRT>) | 1 |
| [B80_H2-DRAIN-NUT.SLDPRT](<native/B80_H2-DRAIN-NUT.SLDPRT>) | 1 |
| [B80_H2-FOOT-SPACER.SLDPRT](<native/B80_H2-FOOT-SPACER.SLDPRT>) | 4 |
| [B80_H2-FOOT-V3.SLDPRT](<native/B80_H2-FOOT-V3.SLDPRT>) | 4 |
| [B80_H2-LEG.SLDPRT](<native/B80_H2-LEG.SLDPRT>) | 4 |
| [B80_H2-M6-BOLT-V3.SLDPRT](<native/B80_H2-M6-BOLT-V3.SLDPRT>) | 4 |
| [B80_H2-M6-NUT.SLDPRT](<native/B80_H2-M6-NUT.SLDPRT>) | 4 |
| [B80_H3-BOTTLE-BOOT.SLDPRT](<native/B80_H3-BOTTLE-BOOT.SLDPRT>) | 1 |
| [B80_H3-BOTTLE-GASKET.SLDPRT](<native/B80_H3-BOTTLE-GASKET.SLDPRT>) | 1 |
| [B80_H3-BOTTLE-LID.SLDPRT](<native/B80_H3-BOTTLE-LID.SLDPRT>) | 1 |
| [B80_H3-BOTTLE-SOCKET.SLDPRT](<native/B80_H3-BOTTLE-SOCKET.SLDPRT>) | 1 |
| [B80_H3-CASSETTE-COLLAR.SLDPRT](<native/B80_H3-CASSETTE-COLLAR.SLDPRT>) | 7 |
| [B80_H3-CASSETTE-RETAINER.SLDPRT](<native/B80_H3-CASSETTE-RETAINER.SLDPRT>) | 7 |
| [B80_H3-CASSETTE-SEAL.SLDPRT](<native/B80_H3-CASSETTE-SEAL.SLDPRT>) | 7 |
| [B80_H3-CASSETTE.SLDPRT](<native/B80_H3-CASSETTE.SLDPRT>) | 7 |
| [B80_H3-CLIP-PAD.SLDPRT](<native/B80_H3-CLIP-PAD.SLDPRT>) | 3 |
| [B80_H3-COVER-CLIP-V2.SLDPRT](<native/B80_H3-COVER-CLIP-V2.SLDPRT>) | 3 |
| [B80_H3-COVER-SEAL-V2.SLDPRT](<native/B80_H3-COVER-SEAL-V2.SLDPRT>) | 1 |
| [B80_H3-COVER-V2.SLDPRT](<native/B80_H3-COVER-V2.SLDPRT>) | 1 |
| [B80_H3-DRAIN-GASKET.SLDPRT](<native/B80_H3-DRAIN-GASKET.SLDPRT>) | 2 |
| [B80_H3-DRAIN.SLDPRT](<native/B80_H3-DRAIN.SLDPRT>) | 1 |
| [B80_H3-GEL-CORE.SLDPRT](<native/B80_H3-GEL-CORE.SLDPRT>) | 7 |
| [B80_H3-GEL-LOWER.SLDPRT](<native/B80_H3-GEL-LOWER.SLDPRT>) | 7 |
| [B80_H3-GEL-UPPER.SLDPRT](<native/B80_H3-GEL-UPPER.SLDPRT>) | 7 |
| [B80_H3-HANDLE-BOLT.SLDPRT](<native/B80_H3-HANDLE-BOLT.SLDPRT>) | 25 |
| [B80_H3-HANDLE-POST-V2.SLDPRT](<native/B80_H3-HANDLE-POST-V2.SLDPRT>) | 1 |
| [B80_H3-HANDLE-RING.SLDPRT](<native/B80_H3-HANDLE-RING.SLDPRT>) | 1 |
| [B80_H3-HANDLE-WASHER.SLDPRT](<native/B80_H3-HANDLE-WASHER.SLDPRT>) | 1 |
| [B80_H3-LEG-SOCKET.SLDPRT](<native/B80_H3-LEG-SOCKET.SLDPRT>) | 4 |
| [B80_H3-LID-SKIRT.SLDPRT](<native/B80_H3-LID-SKIRT.SLDPRT>) | 1 |
| [B80_H3-PEDESTAL-V2.SLDPRT](<native/B80_H3-PEDESTAL-V2.SLDPRT>) | 3 |
| [B80_H3-PLATFORM.SLDPRT](<native/B80_H3-PLATFORM.SLDPRT>) | 1 |
| [B80_H3-SENSOR-BATTERY.SLDPRT](<native/B80_H3-SENSOR-BATTERY.SLDPRT>) | 1 |
| [B80_H3-SENSOR-BOARD.SLDPRT](<native/B80_H3-SENSOR-BOARD.SLDPRT>) | 1 |
| [B80_H3-SENSOR-BOX.SLDPRT](<native/B80_H3-SENSOR-BOX.SLDPRT>) | 1 |
| [B80_H3-SENSOR-DISPLAY.SLDPRT](<native/B80_H3-SENSOR-DISPLAY.SLDPRT>) | 1 |
| [B80_H3-SENSOR-LENS.SLDPRT](<native/B80_H3-SENSOR-LENS.SLDPRT>) | 1 |
| [B80_H3-SENSOR-LID-GASKET.SLDPRT](<native/B80_H3-SENSOR-LID-GASKET.SLDPRT>) | 1 |
| [B80_H3-SENSOR-LID.SLDPRT](<native/B80_H3-SENSOR-LID.SLDPRT>) | 1 |
| [B80_H3-SENSOR-MOUNT.SLDPRT](<native/B80_H3-SENSOR-MOUNT.SLDPRT>) | 1 |
| [B80_H3-SENSOR-PROBE.SLDPRT](<native/B80_H3-SENSOR-PROBE.SLDPRT>) | 1 |
| [B80_H3-SENSOR-VENT-MEMBRANE.SLDPRT](<native/B80_H3-SENSOR-VENT-MEMBRANE.SLDPRT>) | 1 |
| [B80_H3-SENSOR-VENT.SLDPRT](<native/B80_H3-SENSOR-VENT.SLDPRT>) | 1 |
| [B80_H3-SKID-V2.SLDPRT](<native/B80_H3-SKID-V2.SLDPRT>) | 1 |
| [B80_H3-STRAINER-RETAINER.SLDPRT](<native/B80_H3-STRAINER-RETAINER.SLDPRT>) | 1 |
| [B80_H3-STRAINER.SLDPRT](<native/B80_H3-STRAINER.SLDPRT>) | 1 |
| [B80_H3-THERMAL-BREAK-V2.SLDPRT](<native/B80_H3-THERMAL-BREAK-V2.SLDPRT>) | 1 |
| [B80_H3-VENT-BODY.SLDPRT](<native/B80_H3-VENT-BODY.SLDPRT>) | 1 |
| [B80_H3-VENT-MEMBRANE.SLDPRT](<native/B80_H3-VENT-MEMBRANE.SLDPRT>) | 1 |

## New panel designs

| Native part | Total qty |
|---|---:|
| [W80-BOOT.SLDPRT](<parts/W80-BOOT.SLDPRT>) | 4 |
| [W80-BOTTLE-CRADLE-V3.SLDPRT](<parts/W80-BOTTLE-CRADLE-V3.SLDPRT>) | 4 |
| [W80-BOTTLE-GASKET.SLDPRT](<parts/W80-BOTTLE-GASKET.SLDPRT>) | 4 |
| [W80-BOTTLE-HANGER-V3.SLDPRT](<parts/W80-BOTTLE-HANGER-V3.SLDPRT>) | 4 |
| [W80-BOTTLE-LID.SLDPRT](<parts/W80-BOTTLE-LID.SLDPRT>) | 4 |
| [W80-BOTTLE-V2.SLDPRT](<parts/W80-BOTTLE-V2.SLDPRT>) | 4 |
| [W80-BRIDGE-V2.SLDPRT](<parts/W80-BRIDGE-V2.SLDPRT>) | 8 |
| [W80-CLIP-PAD.SLDPRT](<parts/W80-CLIP-PAD.SLDPRT>) | 16 |
| [W80-COVER-CLIP.SLDPRT](<parts/W80-COVER-CLIP.SLDPRT>) | 16 |
| [W80-COVER-END.SLDPRT](<parts/W80-COVER-END.SLDPRT>) | 8 |
| [W80-COVER.SLDPRT](<parts/W80-COVER.SLDPRT>) | 4 |
| [W80-DRAIN-GASKET.SLDPRT](<parts/W80-DRAIN-GASKET.SLDPRT>) | 4 |
| [W80-DRAIN.SLDPRT](<parts/W80-DRAIN.SLDPRT>) | 4 |
| [W80-FOOT-V2.SLDPRT](<parts/W80-FOOT-V2.SLDPRT>) | 16 |
| [W80-GASKET-END.SLDPRT](<parts/W80-GASKET-END.SLDPRT>) | 8 |
| [W80-GASKET-LONG.SLDPRT](<parts/W80-GASKET-LONG.SLDPRT>) | 8 |
| [W80-GEL-CORE.SLDPRT](<parts/W80-GEL-CORE.SLDPRT>) | 4 |
| [W80-GEL-LOWER.SLDPRT](<parts/W80-GEL-LOWER.SLDPRT>) | 4 |
| [W80-GEL-RAIL-V2.SLDPRT](<parts/W80-GEL-RAIL-V2.SLDPRT>) | 12 |
| [W80-GEL-UPPER.SLDPRT](<parts/W80-GEL-UPPER.SLDPRT>) | 4 |
| [W80-GUTTER-SLOPE-V2.SLDPRT](<parts/W80-GUTTER-SLOPE-V2.SLDPRT>) | 8 |
| [W80-GUTTER-V2.SLDPRT](<parts/W80-GUTTER-V2.SLDPRT>) | 4 |
| [W80-M4-INSERT.SLDPRT](<parts/W80-M4-INSERT.SLDPRT>) | 24 |
| [W80-POST-COLLAR.SLDPRT](<parts/W80-POST-COLLAR.SLDPRT>) | 16 |
| [W80-POST.SLDPRT](<parts/W80-POST.SLDPRT>) | 16 |
| [W80-STRAINER.SLDPRT](<parts/W80-STRAINER.SLDPRT>) | 4 |
| [W80-TRAY-END.SLDPRT](<parts/W80-TRAY-END.SLDPRT>) | 8 |
| [W80-TRAY.SLDPRT](<parts/W80-TRAY.SLDPRT>) | 4 |
| [W80-VENT-MEMBRANE.SLDPRT](<parts/W80-VENT-MEMBRANE.SLDPRT>) | 12 |
| [W80-VENT.SLDPRT](<parts/W80-VENT.SLDPRT>) | 12 |

## Checks and remaining work

The panel and full assembly each rebuilt with zero detected solid interference pairs. The full assembly bounding box is approximately 1226 × 493 × 1126 mm; its calculated mass is approximately 13.93 kg with assigned and placeholder densities. All parts are fixed at nominal transforms without assembly mates. Touching faces, unmodeled threads, deformation and material behavior are not established by these checks.

The model includes eight base mounting bolts and recessed foot fasteners. The modeled M4 inserts are smooth clearance envelopes, and the post saddles have clearance: thread specification, insert retention, saddle clamping, cover-end joining, clips, sealing and load capacity still require design and test. The sorbent and vent membranes are geometric placeholders. No water yield, treatment performance, lifetime cost or commercial advantage has been demonstrated.

Run `python panel_manifest.py`, `python analyze_scale.py` and `python verify_and_bom.py` to regenerate the local records after acquiring new SolidWorks snapshots.
