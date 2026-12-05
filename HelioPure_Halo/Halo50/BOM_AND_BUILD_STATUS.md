# Halo50 — modeled parts and build status

**Status: concept assembly, not a manufacturing release or a validated water purifier.** The inventory below describes the closed regeneration-state assembly. It has 50 distinct native part files and 117 component instances. A number of named parts are simplified envelopes. The `parts` folder also contains unused development variants; the entries below are the files referenced by the closed assembly.

- [Closed native assembly](HelioPure_Halo50.SLDASM) and [STEP AP214 export](HelioPure_Halo50_AP214.step).
- [Closed isometric view](views/closed_iso.png), [capture isometric view](views/capture_iso.png), and [capture top view](views/capture_top.png).
- [Capture-state assembly](HelioPure_Halo50_Capture.SLDASM) is a separate explanatory copy with the cover, handle and clips removed; it is not a motion simulation or a storage solution for them.
- [Research, calculations, economics and open engineering work](RESEARCH_AND_ECONOMICS.md).
- [Proposed prototype verification plan](PROTOTYPE_TEST_PLAN.md).
- [CAD verification record](CAD_VERIFICATION.json) and [snapshot checker](verify_cad_snapshot.py).

## Modeled component inventory

Quantities count instances in the closed assembly. The descriptions identify modeled purpose, not qualified materials, tolerances, supplier parts, thread details or a manufacturing process.

### Structure and collector

| Native part | Modeled purpose | Qty |
|---|---|---:|
| [H3-SKID](parts/H3-SKID.SLDPRT) | 5 mm base plate | 1 |
| [H2-FOOT-V3](parts/H2-FOOT-V3.SLDPRT) | Foot | 4 |
| [H2-FOOT-SPACER](parts/H2-FOOT-SPACER.SLDPRT) | Foot spacer | 4 |
| [H2-M6-BOLT-V3](parts/H2-M6-BOLT-V3.SLDPRT) | Foot bolt envelope | 4 |
| [H2-M6-NUT](parts/H2-M6-NUT.SLDPRT) | Foot nut envelope | 4 |
| [H2-LEG](parts/H2-LEG.SLDPRT) | Collector support leg | 4 |
| [H3-LEG-SOCKET](parts/H3-LEG-SOCKET.SLDPRT) | Leg socket | 4 |
| [H2-COLLECTOR-V2](parts/H2-COLLECTOR-V2.SLDPRT) | Sloped condensate pan | 1 |
| [H3-PEDESTAL-V2](parts/H3-PEDESTAL-V2.SLDPRT) | Inner platform support | 3 |
| [H3-THERMAL-BREAK-V2](parts/H3-THERMAL-BREAK-V2.SLDPRT) | Load-bearing support insulation ring | 1 |
| [H3-PLATFORM](parts/H3-PLATFORM.SLDPRT) | Cartridge support platform | 1 |

### Seven capture cartridges

| Native part | Modeled purpose | Qty |
|---|---|---:|
| [H3-CASSETTE](parts/H3-CASSETTE.SLDPRT) | Sorbent cup | 7 |
| [H3-CASSETTE-COLLAR](parts/H3-CASSETTE-COLLAR.SLDPRT) | Cup locating collar | 7 |
| [H3-GEL-LOWER](parts/H3-GEL-LOWER.SLDPRT) | Lower sorbent layer envelope | 7 |
| [H3-GEL-CORE](parts/H3-GEL-CORE.SLDPRT) | Core sorbent layer envelope | 7 |
| [H3-GEL-UPPER](parts/H3-GEL-UPPER.SLDPRT) | Upper sorbent layer envelope | 7 |
| [H3-CASSETTE-SEAL](parts/H3-CASSETTE-SEAL.SLDPRT) | Cup rim seal | 7 |
| [H3-CASSETTE-RETAINER](parts/H3-CASSETTE-RETAINER.SLDPRT) | Cup retainer | 7 |

### Cover and retention

| Native part | Modeled purpose | Qty |
|---|---|---:|
| [H3-COVER-V2](parts/H3-COVER-V2.SLDPRT) | Transparent condensing cover | 1 |
| [H3-COVER-SEAL-V2](parts/H3-COVER-SEAL-V2.SLDPRT) | Gapped cover gasket | 1 |
| [H3-COVER-CLIP-V2](parts/H3-COVER-CLIP-V2.SLDPRT) | Cover clip envelope | 3 |
| [H3-CLIP-PAD](parts/H3-CLIP-PAD.SLDPRT) | Clip pad | 3 |
| [H3-HANDLE-POST-V2](parts/H3-HANDLE-POST-V2.SLDPRT) | Cover handle post | 1 |
| [H3-HANDLE-RING](parts/H3-HANDLE-RING.SLDPRT) | Cover handle ring | 1 |
| [H3-HANDLE-BOLT](parts/H3-HANDLE-BOLT.SLDPRT) | Handle bolt envelope | 1 |
| [H3-HANDLE-WASHER](parts/H3-HANDLE-WASHER.SLDPRT) | Handle washer | 1 |

### Drain and collection vessel

| Native part | Modeled purpose | Qty |
|---|---|---:|
| [H3-STRAINER](parts/H3-STRAINER.SLDPRT) | Perforated drain strainer | 1 |
| [H3-STRAINER-RETAINER](parts/H3-STRAINER-RETAINER.SLDPRT) | Strainer retainer | 1 |
| [H3-DRAIN](parts/H3-DRAIN.SLDPRT) | Hollow drain bulkhead | 1 |
| [H3-DRAIN-GASKET](parts/H3-DRAIN-GASKET.SLDPRT) | Drain gasket | 2 |
| [H2-DRAIN-NUT](parts/H2-DRAIN-NUT.SLDPRT) | Drain nut envelope | 1 |
| [H3-BOTTLE-LID](parts/H3-BOTTLE-LID.SLDPRT) | Collection-vessel lid | 1 |
| [H3-LID-SKIRT](parts/H3-LID-SKIRT.SLDPRT) | Lid skirt | 1 |
| [H3-BOTTLE-GASKET](parts/H3-BOTTLE-GASKET.SLDPRT) | Vessel gasket | 1 |
| [H3-BOTTLE-BOOT](parts/H3-BOTTLE-BOOT.SLDPRT) | Vessel connection boot | 1 |
| [H2-BOTTLE](parts/H2-BOTTLE.SLDPRT) | Collection vessel | 1 |
| [H3-BOTTLE-SOCKET](parts/H3-BOTTLE-SOCKET.SLDPRT) | Vessel support socket | 1 |
| [H3-VENT-BODY](parts/H3-VENT-BODY.SLDPRT) | Vessel vent body | 1 |
| [H3-VENT-MEMBRANE](parts/H3-VENT-MEMBRANE.SLDPRT) | Vessel vent membrane envelope | 1 |

### Optional environment indicator

| Native part | Modeled purpose | Qty |
|---|---|---:|
| [H3-SENSOR-MOUNT](parts/H3-SENSOR-MOUNT.SLDPRT) | Sensor mount | 1 |
| [H3-SENSOR-BOX](parts/H3-SENSOR-BOX.SLDPRT) | Sensor enclosure | 1 |
| [H3-SENSOR-BOARD](parts/H3-SENSOR-BOARD.SLDPRT) | Circuit-board envelope | 1 |
| [H3-SENSOR-BATTERY](parts/H3-SENSOR-BATTERY.SLDPRT) | Coin-cell envelope | 1 |
| [H3-SENSOR-DISPLAY](parts/H3-SENSOR-DISPLAY.SLDPRT) | Display envelope | 1 |
| [H3-SENSOR-LID-GASKET](parts/H3-SENSOR-LID-GASKET.SLDPRT) | Enclosure lid gasket | 1 |
| [H3-SENSOR-LID](parts/H3-SENSOR-LID.SLDPRT) | Enclosure lid | 1 |
| [H3-SENSOR-LENS](parts/H3-SENSOR-LENS.SLDPRT) | Display lens | 1 |
| [H3-SENSOR-VENT](parts/H3-SENSOR-VENT.SLDPRT) | Sensor vent | 1 |
| [H3-SENSOR-VENT-MEMBRANE](parts/H3-SENSOR-VENT-MEMBRANE.SLDPRT) | Sensor vent membrane envelope | 1 |
| [H3-SENSOR-PROBE](parts/H3-SENSOR-PROBE.SLDPRT) | Sensor probe envelope | 1 |

## CAD checks and limitations

The closed assembly rebuilt successfully and SolidWorks reported zero overlapping solid component pairs with touching faces excluded. The overall reported bounding box is 500 × 493 × 400 mm. The AP214 export was reimported into SolidWorks as 117 components; its bounding box matched and it also reported no solid overlaps. The approximately 6.99 kg calculated assembly mass uses assigned and placeholder material densities and is not a weighed product. The modeled 6061 base is 2.697 kg versus 5.020 kg for the preceding modeled base, a 46.3% mass reduction; plate stiffness, production cost and service behavior are unverified.

Selected SolidWorks minimum-distance measurements in the nominal assembly:

| Interface | Minimum distance |
|---|---:|
| Each of the three support sectors to collector and to insulation ring | 0 mm |
| Insulation ring to platform | 0 mm |
| Sample cartridge to platform / locating collar | 0 mm / 0.2 mm |
| Vessel to gasket / gasket to lid | 0 mm / 0 mm |
| Cover to gasket / sample clip to pad / pad to cover | 0 mm / 0 mm / 0 mm |
| Sample leg to socket | 0.1 mm |

These are minimum distances, not proofs of compression, continuous sealing, fastener engagement or load transfer. In particular, the leg/socket clearance requires a defined retention method.

All 117 components are fixed at their nominal transforms; there are no assembly mates or articulated operating joints. A successful rebuild and clash check do not prove the parts are retained, sealed, manufacturable or functional. The insulation ring contacts the supports and platform in the nominal model, but its strength and retention are unqualified. The clips, fasteners, sensor components and porous membranes need detailed engineering. Several joints require a defined method of attachment. The exact open/close sequence, tolerances and tool access require testing.

The sorbent layers are geometric placeholders. Thermal and mass transport, real yield, venting, weather resistance, water-contact safety, structural loads and commercial cost have not been validated. Do not consume condensate without an independently designed and verified water treatment and testing process.

Run `python generate_bom.py` in this folder to rebuild this inventory from the logged 117-instance closed-assembly result. `python verify_cad_snapshot.py` checks the logged cartridge transforms against the Lean certificate's coordinates and inspects the AP214 file and logged reimport result; rerun the SolidWorks checks after any CAD change.
