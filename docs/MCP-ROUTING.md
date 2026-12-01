# SolidWorks MCP Routing (solidworks vs solidworks-alt)

Rule: never call a loser tool when its winner exists. Losers are listed in
`MCP-DISABLED.json` (raw names). TIE rows disable nothing; both sides stay on.

## Which server for which job

- New parametric part, composed solids, single-call features: `solidworks`
  (hjbaard). Extrude/cut/revolve/sweep/loft, fillet/chamfer/shell, mirror,
  rib, hole-wizard, real thread, planes, equations, mates, components.
- Sketch authoring/editing, dimensions, constraints, configs: `solidworks-alt`
  (HP). Draw entities, dimension + constrain, drive configs, then hand the
  sketch name to a `solidworks` extrude/cut.
- Verification loop: build with `solidworks`, cross-check with HP inspection
  (`get_feature_tree`, `list_parameters`, `get_mass_properties`,
  `look_at_model`).
- Assemblies: mate + place + verify with `solidworks`; manage variants with HP
  configs (`add/switch/list_configurations`, `set_config_parameter`).
- Doc lifecycle (new/open/save/close/list/activate): TIE, both stay enabled.
  Each server's save-to-insert chain must keep working.

## Top 10 winner picks (why)

1. `solidworks_add_thread` over HP thread: real printable ISO solid vs cosmetic only.
2. `solidworks_add_hole_wizard` over HP hole_wizard: ISO tables + modeled-thread
   option vs a tool whose own docs warn of blocking dialogs.
3. `solidworks_add_rib` over HP rib: one-call parametric gusset with mass vs a
   pre-sketched open profile prerequisite.
4. `solidworks-alt_solidworks_look_at_model` over `screenshot`: in-conversation
   image with face labels + sketch-normal review vs disk-file only.
5. `solidworks-alt_solidworks_create_sketch` over `add_sketch`: entity-level
   suite (profile/fillet/offset/dimension/constraint) vs all-in-one outline.
6. `solidworks_set_dimension` over HP set_parameter: remeasure + broken_features
   + refusal-with-reason vs bare rebuild.
7. `solidworks_delete_feature` over HP delete: dependents named, dry_run,
   equation fallout, remeasure vs silent child delete.
8. `solidworks_insert_component` over HP insert: origin-exact + read-back verify
   vs bbox-centered drop that offsets the origin.
9. `solidworks_add_mate` over HP add_mate: returns a drivable dimension feeding
   check_motion/swept_region, measured back, refused mates removed.
10. `solidworks-alt_solidworks_get_mass_properties` over `get_mass_properties`:
    moments of inertia + coordinateSystem-relative COM vs volume/mass/area only.

## Unique-only: solidworks (keep enabled)

Composed builders (`add_box/disc/cylinder/cone/extruded_profile/spline`),
face tools (`add_hole/boss/text`, `cut_*`, `cut_slot`, `add_extruded_slot`,
`cut_offset_pocket`, `cut_profile_through_plane`, `add_full_round`),
`set_equation(s)` batch atomic, `reorder_feature`, `set_appearance`,
`slice_mesh`, `compare_with_mesh`, `check_printability`, `make_drawing`,
`export` (verified + tessellation + per-component STL), `rebuild`,
`check_motion`, `swept_region`, `measure_distance`, `set_component_transform`,
`replace/delete_component`, `delete/suppress_mate`, `list_bodies`, `split_body`,
`get_status`, `get_bounding_box`, `get_assembly_bounding_box`.

## Unique-only: solidworks-alt (keep enabled)

Sketch entities (rectangle/circle/profile/fillet/offset/line/centerline/arc/
spline/ellipse/polygon/slot/point/text), `sketch_dimension`,
`set_dimension_value`, `sketch_constraint`, `sketch_toggle_construction`,
`get_last_shape_info`, `exit_sketch`, `boundary_boss/cut`, `cut_revolve`,
`cut_sweep`, `cut_loft`, `draft`, `wrap`, `intersect`, `ref_axis`, `ref_point`,
`coordinate_system`, `find_face`, `get_vertices`, `get_face_edges`,
`get_body_info`, `get_state`, `get_entity`, `list_mates`, `edit_mate`,
`suppress_component`, `get_assembly_mass_properties`, `add/switch/list_configuration`,
`set_config_parameter`, `recognize_features` (FeatureWorks, needs Pro/Premium),
`capture_views`, `get_faces/get_edges` (TIE-kept, coordinate selectors),
`linear_pattern` (TIE-kept, only 2-direction source), `check_interference`
(TIE-kept), `batch`, `rename/create_folder` design-tree tools.

## Coordinates and frames

- `solidworks` (hjbaard): all linear inputs/outputs are millimetres at the MCP
  boundary; the server converts to/from SolidWorks-internal metres/radians.
  Parts are Y-up (SolidWorks standard); Z-up parts are refused with a message.
  Front sketch = (x, y); top = (x, -z); right = (-z, y). Face selectors use the
  component's own frame (`+x`, `-z`, `+y:inner` cavity side, `#5` index,
  `@x,y,z` point); assembly positions mm, rotations deg, X-then-Y-then-Z.
- `solidworks-alt` (HP): dimensions are millimetres, angles degrees at the
  boundary; metres/radians conversion happens inside the COM layer. Sketch
  calls return `sketchFrame` (origin + X/Y axes in MODEL space) and
  `faceCenter.sketch_mm` as the layout datum; face sketches may be mirrored or
  rotated (back face X = model -X; top face Y = model -Z). Convert with
  sketch_x = xAxisModel . (target - originModel). Faces from `get_faces` give
  sample points for coordinate selection; `find_face` selects by description.
- Cross-server: sketch names are plain SolidWorks names, so a HP sketch can be
  extruded/cut by `solidworks_extrude_sketch/cut_sketch`. Dimension names share
  the `D1@Feature` form, so HP `list_parameters` names work in
  `solidworks_set_dimension`. Mate dimensions from `solidworks_add_mate` are
  driven with `set_dimension`, never HP `set_parameter`.
