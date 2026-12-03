# Plan: HelioPure S20 — 20-Part Sustainable Water-Purification Skid (SolidWorks)

Concrete, build-ready plan. Every part has exact hjbaard (`solidworks_*`) call sequences with
numeric arguments; the assembly has exact insert positions and a mate table with face selectors.
HP (`solidworks-alt_*`) is used only to verify (mass, feature tree, screenshots).

---

## 0. Conventions & datums (read first)
- Units: **mm / degrees** at the MCP boundary (server converts to m/rad).
- Part frame is **Y-up** (SolidWorks standard). `add_box(w,h,d)` spans x `0..w`, y `0..h`, z `0..d`.
  `add_cylinder(d,h)` axis = **Y** (vertical), base at y=0. `add_disc(d,t)` axis = **Z**.
  `add_revolved_profile([[r,z],...])` revolves about Y; `[[x,y],...]` + `axis_mm` about any line.
- **Assembly world axes: X = length, Y = up, Z = depth.** `insert_component` maps part axes straight
  to assembly axes (no rotation), so Y stays vertical. Positions are the part **origin**.
- Face selectors in a component's OWN frame: `+y` top, `-y` bottom, `+x/-x/+z/-z` sides,
  `+y:inner` cavity side, `#i` from `list_faces(component=...)`, `@x,y,z` a point on the face.
- Verify every step against the returned `volume`/`bbox`; stop at first mismatch.
- Output root: `C:\Users\mmeadow\Documents\Solidworks ForgeAI\HelioPure_S20\`
  (`parts\`, `Fluid_Sub.sldasm`, `Power_Sub.sldasm`, `HelioPure_S20.sldasm`, `HelioPure_S20.step`,
  `BOM_AND_WORKFLOW.md`, `views\`).

### Global datums
- Skid deck top = **Y 40**. Skid = 800(X) × 40(Y) × 500(Z), origin at its bottom-front-left.
- Feet occupy Y −25..0 (inserted at y=−25; studs at x=30/630, y=30/470 to meet skid counterbores).
- Mounted parts start at Y 40 and build upward.

---

## 1. Phase 0 — Register MCP servers (enabler; needs Kilo restart)
Create `C:\Users\mmeadow\Documents\Solidworks ForgeAI\kilo.json`:
```json
{
  "mcp": {
    "solidworks": {
      "type": "local",
      "command": ["uvx", "solidworks-mcp"],
      "enabled": true,
      "timeout": 120000
    },
    "solidworks-alt": {
      "type": "local",
      "command": ["cmd", "/c", "cd /d \"C:\\Users\\mmeadow\\Documents\\solidworks-mcp-hp-upstream\" && \"C:\\Users\\mmeadow\\AppData\\Local\\Programs\\Python\\Python311\\python.exe\" server.py"],
      "enabled": true,
      "timeout": 120000
    }
  }
}
```
- HP needs its own dir as cwd; Kilo local-MCP has no `cwd`, so wrap with `cmd /c cd /d ... && python server.py`.
- **MCP tools load at startup only.** After writing this file, fully restart Kilo (new session)
  so `solidworks_*` / `solidworks-alt_*` appear. Nothing below runs until then.
- Fallback: if HP won't start, hjbaard alone covers the entire build + export; HP is verify-only.

## 2. Phase 1 — Connectivity & template check
1. `solidworks_get_status` → reachable, SW 2026, active doc.
2. Confirm part template is **Y-up** (hjbaard refuses Z-up). Default `Part.PRTDOT` is Y-up; if not,
   set a Y-up `.prtdot` in Tools > Options > Default Templates.
3. `solidworks-alt_solidworks_get_state` as second connection proof.
4. `new_part` scratch → `add_box(10,10,10)` → `get_mass_properties` expect 1000 mm³ → `close_part(False)`.

---

## 3. Phase 2 — Build 20 parts (native .sldprt)
Pattern per part: `new_part` → feature calls → `set_material` → `save_part` →
`get_mass_properties` (hjbaard) cross-checked with `solidworks-alt_solidworks_get_mass_properties`.
Hand-calc targets in **bold**.

### 1) SKID-BASE — 6061-T6 Al (recycled)
`new_part`
`add_box(800,40,500,"Deck")` → **16,000,000 mm³**
`cut_offset_pocket("+y", 400,20,40, rim_mm=25, depth_mm=10,"DeckPocket")` (lightening)
`add_linear_pattern(2, 400, "+x", "DeckPocket")`
`add_counterbore_hole(5.5, 9, 5.5, 30,30,"Cbore")` then `add_linear_pattern(4,200,"+x","Cbore")` and a second row at y=470
`add_fillet(3,"+y:outline","EdgeRound")`
`set_material("6061 Alloy")` → `save_part(...\parts\SKID-BASE.sldprt)`

### 2) TANK-RES — HDPE, 20 L, Ø300×400, wall 3
`new_part`
`add_revolved_profile([[150,0],[150,400],[147,400],[147,3],[0,3],[0,0]],360,"Tank")`
 (closed (r,z) loop: outer wall up, inner wall down, base) → **1.323e6 mm³** (3 mm shell; solid-equiv 2.827e7; cavity ≈ 27 L)
`add_fillet(8,"+y:outline","Rim")`
`add_boss_on_face(60,"+y",0,200,400,8,"Neck")` (outlet neck, axis Y at top)
`add_hole_on_face(40,"+y",0,200,408,depth=60,"NeckBore")`
`set_material("HDPE")` → `save_part`

### 3) LID-RES — HDPE, Ø320×10
`new_part`
`add_cylinder(320,10,"Lid")` (axis Y)
`add_hole_on_face(12,"+y",0,0,10,depth=10,"Vent")`
`cut_offset_pocket("+y",0,0,10, rim_mm=6, depth_mm=2,"GasketGroove")`
`set_material("HDPE")` → `save_part`

### 4) HSG-FILT — PP housing Ø90×260
`new_part`
`add_cylinder(90,260,"Body")` → π·45²·260 = **1.654e6 mm³**
`add_shell(3,"+y")` (open top)
`add_boss_on_face(25,"-y",0,0,0,20,"InletBoss")` + `add_hole_on_face(16,"-y",0,0,-20,depth=40,"InletBore")`
`add_boss_on_face(25,"+y:inner",0,0,257,20,"OutletBoss")` + bore
`set_material("PP")` → `save_part`

### 5) CAP-FILT — PP, M30×1.5 internal
`new_part`
`add_cylinder(96,22,"Cap")`
`add_hole_on_face(28.376,"+y",0,0,22,depth=22,"ThreadDrill")` (ISO minor for M30×1.5)
`add_thread("M30x1.5",0,0,22,22,internal=True,"Thread")`
`set_material("PP")` → `save_part`

### 6) HSG-UV — 316 SS chamber Ø70×220
`new_part`
`add_cylinder(70,220,"Chamber")` → π·35²·220 = **0.847e6 mm³**
`add_shell(2.5,"+y")`
`add_hole_on_face(18,"-y",0,0,0,depth=30,"Inlet")`, `add_hole_on_face(18,"+y",0,0,220,depth=30,"Outlet")`
`add_boss_on_face(20,"+y:inner",0,0,3,6,"LEDBoss")` (UV-C LED folded in, no separate part)
`set_material("AISI 316")` → `save_part`

### 7) MNT-SOLAR — 6061-T6 L-bracket (×2)
`new_part`
`add_extruded_profile([[0,0],[120,0],[120,8],[8,8],[8,420],[0,420]],120,"Bracket",corner_radii_mm=4)`
 (L cross-section in XY, 420 mm mast, extruded 120 in Z)
`cut_slot(60,8, 60,4, angle_deg=0, depth_mm=8,"TiltSlot")` (tilt slot on base leg)
`add_counterbore_hole(5.5,9,5.5, 20,60,"Cbore")` ×2 via `add_linear_pattern(2,80,"+z","Cbore")`
`set_material("6061 Alloy")` → `save_part` (insert twice)

### 8) HSG-PUMP — POM diaphragm housing
`new_part`
`add_box(120,80,60,"Body")` → **576,000 mm³**
`add_hole_on_face(50,"+z",60,40,60,depth=60,"DiaphragmBore")`
`add_boss_on_face(22,"+x",120,40,30,18,"PortA")` + bore; `add_boss_on_face(22,"-x",0,40,30,18,"PortB")` + bore
`add_fillet(4,"z","Round")`
`set_material("POM")` → `save_part`

### 9) MAN-IN — Acetal swept manifold
`new_part`
`add_swept_pipe([[0,0],[80,0],[80,60]], diameter_mm=20, bend_radius_mm=15,"Manifold")`
 (path on Front XY; 2 bends rounded R15)
`add_boss_on_face(26,"@80,60,0",80,60,0,16,"QC")` + `add_thread("M12x1",80,60,16,12,internal=True)`
`set_material("Acetal")` → `save_part`

### 10) MAN-OUT — Acetal outlet + tap
`new_part`
`add_swept_pipe([[0,0],[60,0],[60,-50]],20,12,"Arm")`
`add_cylinder(34,40,"TapBoss")` at outlet + `add_hole_on_face(14,"+y",...,depth=40,"Valve")`
`set_material("Acetal")` → `save_part`

### 11) BOX-CTRL — recycled ABS enclosure 180×120×90
`new_part`
`add_box(180,120,90,"Shell")` → **1.944e6 mm³**
`add_shell(3,"+z")` (open top)
`cut_profile([[-30,-8],[30,-8],[30,8],[-30,8]], 6,"CableSlot")` ×2 (glands) via pattern
`add_hole(4,10,10,"Mount")` ×4 corners
`add_boss_on_face(8,"+y:inner",15,15,3,10,"Standoff")` + `add_linear_pattern(2,150,"+x","Standoff")` (PCB standoffs folded in)
`set_material("ABS")` → `save_part`

### 12) COUPLING — 6061 Al, Ø30×25, 8 mm bore
`new_part`
`add_cylinder(30,25,"Coupling")` (axis Y)
`add_hole_on_face(8,"+y",0,0,25,depth=25,"Bore")`
`set_material("6061 Alloy")` → `save_part` (insert with rz=90 so axis→X)

### 13) BOX-BATT — ABS 200×140×100
`new_part`
`add_box(200,140,100,"Shell")` → **2.80e6 mm³**
`add_shell(3,"+z")`
`cut_slot(40,10,100,70,90,depth=3,"Vent")` ×several
`add_hole(10,20,20,"Terminal")` ×2
`set_material("ABS")` → `save_part`

### 14) ISO-FOOT — TPU 95A (×4)
`new_part`
`add_cylinder(50,25,"Foot")` + `add_cone(50,40,10,"Taper")` (axis Y)
`add_hole_on_face(7,"+y",0,0,35,depth=35,"StudBore")`
`set_material("TPU")` (density 1200) → `save_part`

### 15) GSK-RES — silicone ring Ø300, cord Ø6
`new_part`
`add_revolved_profile([[150,0],[156,0],[156,6],[150,6]],360,"Gasket")` (ring, axis Y)
`set_material("Silicone")` → `save_part`

### 16) CART-CER — ceramic cartridge Ø70×200
`new_part`
`add_cylinder(70,200,"Core")` + `add_shell(6,"+y")` (thick ceramic wall)
`add_disc(80,8,"EndCap")` top & bottom (two bodies, `combine_bodies("add",...)`)
`set_material("Ceramic")` → `save_part`

### 17) TUBE-FLEX — food-grade silicone hose Ø16×300 (service jumper)
`new_part`
`add_cylinder(16,300,"Hose")` (axis Y; representational flexible jumper)
`set_material("Silicone")` → `save_part`

### 18) MOT-DC — 12 V gear motor Ø37 can + gearbox
`new_part`
`add_cylinder(37,60,"Can")` (axis Y) + `add_box(40,30,40,"Gearbox")` at y=60 + `add_cylinder(6,25,"Shaft")` at y=90
`combine_bodies("add","Can",["Gearbox","Shaft"],"Motor")`
`set_material("Steel")` → `save_part`

### 19) PV-PNL — 100 W panel 540×35×360 (frame+laminate)
`new_part`
`add_box(540,35,360,"Laminate")` → **6.804e6 mm³**
`add_extruded_profile([[0,0],[540,0],[540,35],[0,35]],40,"FrameRail")` ×2 via `add_linear_pattern(2,320,"+z","FrameRail")`
`set_material("Aluminium")` → `save_part`

### 20) BATT-LFP — 12 V 12 Ah, 150×130×90 steel case
`new_part`
`add_box(150,130,90,"Case")` → **1.755e6 mm³**
`add_fillet(3,"all","Round")`
`add_boss_on_face(12,"+y",30,95,130,10,"Term+")`, `add_boss_on_face(12,"+y",120,95,130,10,"Term-")`
`set_material("Steel")` → `save_part`

Hardware pack (not modelled as parts; noted in BOM): M4×10 SHCS ×8, M5×16 SHCS ×4,
M30×1.5 cap, O-rings, QC fittings.

---

## 4. Phase 3 — Subassemblies, placement, mates
Build two subassemblies, then the top assembly. Save each with `save_assembly`.

### 4a. Fluid_Sub.sldasm
`new_assembly`
Insert (origin positions, part axes → assembly axes; verified clash-free):
`insert_component(TANK-RES, 200,40,250, fixed=True)`
`insert_component(LID-RES, 200,440,250)`
`insert_component(GSK-RES, 200,436,250)`
`insert_component(HSG-FILT, 450,60,170)`
`insert_component(CAP-FILT, 450,335,170)`
`insert_component(CART-CER, 450,80,170)`
`insert_component(HSG-UV, 450,60,300)`
`insert_component(MAN-IN, 350,40,250)`
`insert_component(MAN-OUT, 450,90,380)`
`insert_component(TUBE-FLEX, 560,60,200)` (service jumper, clear corridor)
Mates (use `list_faces(component=...)` to get `#i` for cylinders; planar by direction):
| comp_a | face_a | comp_b | face_b | type | note |
|---|---|---|---|---|---|
| TANK-RES | +y | GSK-RES | -y | coincident | gasket on rim |
| GSK-RES | +y | LID-RES | -y | coincident | lid on gasket |
| TANK-RES | #cyl (outer wall) | GSK-RES | #cyl | concentric | coaxial (use #idx, NOT an on-axis point) |
| HSG-FILT | #cyl | CAP-FILT | #cyl | concentric | cap on housing |
| HSG-FILT | +y:inner | CART-CER | -y | coincident | cartridge seats |
| HSG-FILT | -y | MAN-IN | +x | coincident | inlet |
| HSG-UV | -y | HSG-FILT outlet boss | +y | concentric | UV inline (use #idx) |
| HSG-UV | +y | MAN-OUT | -x | concentric | UV→outlet (use #idx) |
`check_interference` → must be 0. `save_assembly(Fluid_Sub.sldasm)`

### 4b. Power_Sub.sldasm
`new_assembly`
`insert_component(HSG-PUMP, 620,40,160, fixed=True)`
`insert_component(MOT-DC, 760,40,160)`
`insert_component(COUPLING, 728,55,160)` (rz=90 → axis X, bridges pump↔motor)
`insert_component(BOX-CTRL, 620,40,320)`
`insert_component(BOX-BATT, 300,40,400)`
`insert_component(BATT-LFP, 325,50,405)`
`insert_component(MNT-SOLAR, 370,40,0)` and `(650,40,0)` (×2 rear masts)
`insert_component(PV-PNL, 60,460,0)` (canopy above tank, on masts)
Mates:
| comp_a | face_a | comp_b | face_b | type | note |
|---|---|---|---|---|---|
| MOT-DC | -x | COUPLING | #cyl | concentric | motor→coupling |
| COUPLING | #cyl | HSG-PUMP | +x | concentric | coupling→pump |
| BATT-LFP | -y | BOX-BATT | +y:inner | coincident | battery in box |
| MNT-SOLAR | -y | SKID deck (ref) | +y | coincident | mast to deck |
| PV-PNL | -y | MNT-SOLAR | +x | angle (angle_deg=25) | tilt; drive via `set_dimension` |
`check_interference` → 0. `save_assembly(Power_Sub.sldasm)`

### 4c. HelioPure_S20.sldasm (top)
`new_assembly`
`insert_component(SKID-BASE, 0,0,0, fixed=True)`
`insert_component(ISO-FOOT, 30,-25,30)`, `(630,-25,30)`, `(30,-25,470)`, `(630,-25,470)`
 (studs align with skid counterbores at x=30/230/430/630, y=30/470)
`insert_component(Fluid_Sub.sldasm, 0,0,0)`
`insert_component(Power_Sub.sldasm, 0,0,0)`
Mates:
| comp_a | face_a | comp_b | face_b | type |
|---|---|---|---|---|
| ISO-FOOT | +y | SKID-BASE | -y | coincident (×4) |
| ISO-FOOT | #cyl | SKID-BASE | @x,y,0 | concentric (×4, use #idx) |
| Fluid_Sub | -y | SKID-BASE | +y | coincident |
| Power_Sub | -y | SKID-BASE | +y | coincident |
`check_interference` (0), `list_components` (none floating), `get_assembly_bounding_box`
→ expect **X 0–800, Y −25–495, Z 0–500**.
**Post-mate re-check (mandatory):** mates reposition parts, so after all mates re-run
`check_interference` + `get_assembly_bounding_box` + `list_components` and confirm still 0 clashes
and the bbox above; adjust insert positions if a mate pulled a part into another.
`save_assembly(HelioPure_S20.sldasm)`

---

## 5. Phase 4 — Export, drawing, screenshots
- `export("...\HelioPure_S20.step", file_format="STEP")` (AP214, single file).
- Optional per-part STEP: `export(..., per_component=True)`.
- `make_drawing("...\HelioPure_S20.pdf")` (A4, front/top/right/iso + dims).
- `screenshot("...\views\iso.png","iso")`, front/top/iso; HP `solidworks-alt_solidworks_capture_views` as backup.
- `set_appearance` per component for a service-view render (optional).

## 6. Phase 5 — BOM_AND_WORKFLOW.md
Contents: the 20-row BOM (PN, name, qty, material, process, mass target), per-part modeling
steps (mirror of §3), the mate tables (§4), hierarchy tree, fit/torque notes (M4 2.5 N·m,
M5 4 N·m, M30 cap 3 N·m), sustainability/repair notes, and the STEP/native file manifest.

---

## 7. Verification & hand-calcs (per part)
- hjbaard returns `volume`/`mass`/`bbox` each call; compare to bold targets; stop on mismatch.
- Key checks (Python-verified): SKID 16.000e6; TANK shell 1.323e6 (solid-equiv 2.827e7); HSG-FILT 1.654e6;
  HSG-UV 0.8467e6; BOX-CTRL 1.944e6; BOX-BATT 2.800e6; BATT 1.755e6; COUPLING 16,415; TUBE 60,319; PV 6.804e6;
  GSK ring 34,608; ISO-FOOT 65,057; MAN-IN swept 43,982; M30×1.5 internal minor Ø28.376; M12×1 minor Ø10.918.
- **Layout verified in Python (AABB, 0.5 mm tol): 0 unintended overlaps; all intended containments true
  (CART⊂FILT, LED⊂UV, TRAY⊂CTRL, BATT⊂BATTBOX); nothing below deck (Y<40) except skid/feet; nothing
  outside X 0–800 / Z 0–500. Assembly bbox X 0–800, Y −25–495, Z 0–500.**
- Assembly: `check_interference` empty; `list_components` no `problem`/floating; STEP re-imports.
- HP cross-check: `solidworks-alt_solidworks_get_mass_properties`, `_get_feature_tree`, `_look_at_model`.

## 8. Risks / open items
- **Restart Kilo after §1** before any `solidworks_*` tool exists.
- HP `cwd` via `cmd /c` wrapper; if HP fails, hjbaard alone suffices.
- Y-up template must be confirmed (§2) or parts are refused.
- Threads/hole-wizard slow → fallback sketched circle + `create_cut_extrusion`.
- Positions nominal; mates + `measure_distance` refine. Geometry conceptual, not production-validated.
- SW memory grows over long sessions; save often, never restart SW mid-run (breaks COM).

## 9. Design validity & honest scope
AABB clearance ≠ a working machine. This plan delivers a **structurally valid, clash-free concept
assembly** with the drive and fluid path now represented (reallocation applied):
- **Drive is coupled**: `COUPLING` (part 12) bridges MOT-DC→HSG-PUMP (concentric ×2). ✅
- **Fluid path represented**: `TUBE-FLEX` (part 17) is a service jumper; TRAY and LED were folded into
  CTRL standoffs and the UV LED boss to free the slots. ✅ (structure)
Remaining honest gaps:
- **3D hose routing is representational** — a 2D sweep can't be validated as a real 3D run; field-route
  and pressure-test before use.
- **Mates move parts** — the clean layout is pre-mate; the §4c post-mate re-check is required.
- **Skid mass** ≈ 43 kg solid Al; add lightening pockets / 6 mm plate + ribs for a "sustainable" target.
- **Fasteners are a hardware pack (not modeled)**; verify pilot-hole sizes for M4/M5.
- **Concept geometry**: dimensions are sensible defaults, not validated for pressure, UV dose, or flow rate.