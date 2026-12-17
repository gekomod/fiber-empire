extends Node3D
## Visual pass for Fiber Empire's Polish village.
## Adds organic silhouettes, street furniture, cable spans and a detailed service van
## without changing mission coordinates, save data or gameplay logic.

func build_world() -> void:
    _cinematic_lighting()
    _materials_and_landscape()
    _trees_and_gardens()
    _street_furniture()
    _bus_stop(Vector3(-5.05, 0.0, 27.0))
    _telecom_details()
    _telecom_cabinets()
    _fiber_hq_and_tower()
    _ftth_workstation(Vector3(-8.0, 0.0, 2.2))
    _service_van(Vector3(-4.3, 0.0, 5.0))

 
func _cinematic_lighting() -> void:
    # The main world already owns the golden-hour DirectionalLight3D. Do not
    # add a second sun here: two competing shadow directions flatten the scene
    # and make the headquarters, van and FTTH equipment look less grounded.
    # Keep only a restrained cyan architectural fill for the telecom set.
    var fill := OmniLight3D.new()
    fill.name = "FiberNet_Cool_Cyan_Architectural_Fill"
    fill.position = Vector3(3.0, 5.5, -12.0)
    fill.light_color = Color(0.20, 0.58, 1.0)
    fill.light_energy = 0.34
    fill.omni_range = 32.0
    add_child(fill)

func _fiber_hq_and_tower() -> void:
    var hq := Node3D.new()
    hq.name = "FiberNet_Regional_Headquarters"
    hq.position = Vector3(-23.5, 0.0, -24.0)
    hq.rotation.y = PI
    add_child(hq)
    var concrete := _surface_mat(Color(0.31, 0.36, 0.39), "res://assets/textures/concrete.svg", 0.82, 0.08, Vector3(1.8, 1.8, 1.8))
    var facade := _surface_mat(Color(0.69, 0.74, 0.76), "res://assets/textures/plaster.svg", 0.72, 0.04, Vector3(2.4, 2.4, 2.4))
    var dark := _mat(Color(0.045, 0.075, 0.095), 0.34, 0.38)
    var glass := _mat(Color(0.055, 0.20, 0.29), 0.12, 0.32)
    glass.metallic_specular = 0.82
    var blue := _mat(Color(0.025, 0.29, 0.68), 0.34, 0.12)
    var emissive := _mat(Color(0.04, 0.46, 0.95), 0.24, 0.08)
    emissive.emission_enabled = true
    emissive.emission = Color(0.02, 0.20, 0.72)
    emissive.emission_energy_multiplier = 1.4
    var plinth := BoxMesh.new()
    plinth.size = Vector3(13.8, 0.42, 9.2)
    _part(hq, plinth, Vector3(0, 0.21, 0), concrete)
    var ground_floor := BoxMesh.new()
    ground_floor.size = Vector3(12.4, 3.25, 7.8)
    _part(hq, ground_floor, Vector3(0, 1.95, 0), facade)
    var upper := BoxMesh.new()
    upper.size = Vector3(11.9, 3.0, 7.35)
    _part(hq, upper, Vector3(0, 5.05, 0), facade)
    var roof := BoxMesh.new()
    roof.size = Vector3(12.9, 0.38, 8.3)
    _part(hq, roof, Vector3(0, 6.72, 0), dark)
    # Continuous dark glazing bands with individual mullions give the facade
    # the scale and rhythm of a contemporary telecom operations centre.
    for floor_y in [1.95, 5.05]:
        var band := BoxMesh.new()
        band.size = Vector3(11.75, 1.48, 0.09)
        _part(hq, band, Vector3(0, floor_y, -3.96), glass)
        for column in range(9):
            var mullion := BoxMesh.new()
            mullion.size = Vector3(0.055, 1.55, 0.12)
            _part(hq, mullion, Vector3(-5.55 + float(column) * 1.39, floor_y, -4.02), dark)
    for x in [-5.7, -3.8, -1.9, 0.0, 1.9, 3.8, 5.7]:
        var pilaster := BoxMesh.new()
        pilaster.size = Vector3(0.12, 6.15, 0.14)
        _part(hq, pilaster, Vector3(x, 3.7, -4.03), concrete)
    # Slim architectural fins cast narrow sunset shadows across the
    # operations-centre facade and give the broad glazing a finer scale.
    var fin_material := _mat(Color(0.16, 0.22, 0.26), 0.38, 0.68)
    var fin_highlight := _mat(Color(0.42, 0.52, 0.58), 0.32, 0.72)
    for fin_index in range(18):
        var fin_x := -5.42 + float(fin_index) * 0.64
        var fin := BoxMesh.new()
        fin.size = Vector3(0.075, 3.05, 0.16)
        _part(hq, fin, Vector3(fin_x, 3.55, -4.105), fin_material)
        if fin_index % 3 == 0:
            var glint := BoxMesh.new()
            glint.size = Vector3(0.012, 2.82, 0.018)
            _part(hq, glint, Vector3(fin_x - 0.022, 3.55, -4.195), fin_highlight)
    # Recessed floor lines and a continuous canopy light add depth at dusk.
    for floor_y in [3.58]:
        var shadow_reveal := BoxMesh.new()
        shadow_reveal.size = Vector3(11.9, 0.075, 0.10)
        _part(hq, shadow_reveal, Vector3(0, floor_y, -4.08), dark)
    var canopy_light_mesh := BoxMesh.new()
    canopy_light_mesh.size = Vector3(3.35, 0.035, 0.055)
    _part(hq, canopy_light_mesh, Vector3(0, 2.815, -4.99), emissive)
    var entrance := BoxMesh.new()
    entrance.size = Vector3(2.15, 2.45, 0.16)
    _part(hq, entrance, Vector3(0, 1.55, -4.06), dark)
    var entrance_glass := BoxMesh.new()
    entrance_glass.size = Vector3(1.88, 2.2, 0.04)
    _part(hq, entrance_glass, Vector3(0, 1.56, -4.16), glass)
    var canopy := BoxMesh.new()
    canopy.size = Vector3(4.0, 0.18, 1.0)
    _part(hq, canopy, Vector3(0, 2.92, -4.52), blue)
    var sign := BoxMesh.new()
    sign.size = Vector3(5.4, 0.82, 0.12)
    _part(hq, sign, Vector3(0, 6.05, -4.12), blue)
    var lettering := Label3D.new()
    lettering.text = "FIBERNET  •  CENTRALA SIECI"
    lettering.font_size = 34
    lettering.pixel_size = 0.006
    lettering.position = Vector3(0, 5.91, -4.205)
    lettering.modulate = Color.WHITE
    hq.add_child(lettering)
    # Refined entrance: glazed side panels, paired pull handles and a broad
    # three-level stone approach make the headquarters read as a real facility.
    var entry_glass := _mat(Color(0.10, 0.27, 0.34), 0.14, 0.24)
    for side in [-1.0, 1.0]:
        var sidelight := BoxMesh.new()
        sidelight.size = Vector3(0.42, 2.12, 0.045)
        _part(hq, sidelight, Vector3(side * 1.34, 1.58, -4.17), entry_glass)
        var pull := CylinderMesh.new()
        pull.top_radius = 0.025
        pull.bottom_radius = 0.025
        pull.height = 0.72
        _part(hq, pull, Vector3(side * 0.48, 1.55, -4.215), dark)
    var entry_transom := BoxMesh.new()
    entry_transom.size = Vector3(1.86, 0.20, 0.05)
    _part(hq, entry_transom, Vector3(0, 2.72, -4.18), entry_glass)
    var step_mat := _mat(Color(0.48, 0.52, 0.53), 0.88, 0.04)
    for step in range(3):
        var stair := BoxMesh.new()
        stair.size = Vector3(4.19 - float(step) * 0.42, 0.14, 0.42)
        _part(hq, stair, Vector3(0, 0.07 + float(2 - step) * 0.14, -5.62 + float(step) * 0.40), step_mat)
    for side in [-1.0, 1.0]:
        var canopy_post := CylinderMesh.new()
        canopy_post.top_radius = 0.045
        canopy_post.bottom_radius = 0.055
        canopy_post.height = 2.55
        _part(hq, canopy_post, Vector3(side * 1.82, 1.62, -4.72), dark)
        var wall_wash := OmniLight3D.new()
        wall_wash.position = Vector3(side * 1.45, 2.65, -4.48)
        wall_wash.light_color = Color(0.28, 0.62, 1.0)
        wall_wash.light_energy = 0.32
        wall_wash.omni_range = 3.2
        hq.add_child(wall_wash)
    # Roof plant and ventilation housings add believable scale to the skyline.
    var roof_plant_mat := _mat(Color(0.19, 0.24, 0.27), 0.58, 0.48)
    for unit in range(3):
        var plant := BoxMesh.new()
        plant.size = Vector3(1.45, 0.62, 0.92)
        _part(hq, plant, Vector3(-3.6 + float(unit) * 3.6, 7.22, 0.85), roof_plant_mat)
        for vent in range(4):
            var grille_fin := BoxMesh.new()
            grille_fin.size = Vector3(0.88, 0.025, 0.035)
            _part(hq, grille_fin, Vector3(-3.6 + float(unit) * 3.6, 7.05 + float(vent) * 0.09, 0.37), dark)
        var plant_cap := BoxMesh.new()
        plant_cap.size = Vector3(1.55, 0.08, 1.02)
        _part(hq, plant_cap, Vector3(-3.6 + float(unit) * 3.6, 7.56, 0.85), concrete)
    # A lit blue fibre route runs from the building towards the roadside.
    for segment in range(12):
        var marker := BoxMesh.new()
        marker.size = Vector3(0.075, 0.035, 0.48)
        _part(hq, marker, Vector3(-4.4 + float(segment) * 0.8, 0.045, -5.0), emissive)
    # Forecourt and landscaped planters.
    var forecourt := BoxMesh.new()
    forecourt.size = Vector3(15.5, 0.12, 5.2)
    _part(hq, forecourt, Vector3(0, 0.06, -7.0), _mat(Color(0.34, 0.38, 0.39), 0.92))
    # Fine expansion joints and contrasting stone borders break the forecourt
    # into believable large-format paving slabs.
    var joint_mat := _mat(Color(0.20, 0.24, 0.26), 0.98)
    for tile_x in range(1, 10):
        var joint := BoxMesh.new()
        joint.size = Vector3(0.018, 0.008, 4.95)
        _part(hq, joint, Vector3(-7.0 + float(tile_x) * 1.4, 0.124, -7.0), joint_mat)
    for tile_z in range(1, 4):
        var joint := BoxMesh.new()
        joint.size = Vector3(15.1, 0.008, 0.018)
        _part(hq, joint, Vector3(0, 0.124, -9.1 + float(tile_z) * 1.4), joint_mat)
    for side in [-1.0, 1.0]:
        var planter := BoxMesh.new()
        planter.size = Vector3(1.0, 0.48, 4.4)
        _part(hq, planter, Vector3(side * 7.0, 0.24, -0.5), concrete)
        for shrub in range(5):
            _sphere(hq, Vector3(side * 7.0, 0.72, -2.0 + float(shrub) * 0.72), 0.42, _mat(Color(0.12, 0.25, 0.16)), Vector3(1.2, 0.8, 1.0))
    # A tall self-supporting lattice telecom mast is the skyline landmark.
    var mast := Node3D.new()
    mast.name = "FiberNet_Telecom_Lattice_Tower"
    mast.position = Vector3(21.0, 0.0, -29.0)
    add_child(mast)
    var steel := _mat(Color(0.24, 0.30, 0.34), 0.32, 0.82)
    var beacon := _mat(Color(0.95, 0.16, 0.06), 0.24)
    beacon.emission_enabled = true
    beacon.emission = Color(0.9, 0.035, 0.01)
    beacon.emission_energy_multiplier = 1.8
    var base_points := [Vector3(-1.35, 0, -1.35), Vector3(1.35, 0, -1.35), Vector3(1.35, 0, 1.35), Vector3(-1.35, 0, 1.35)]
    var top_points := [Vector3(-0.18, 19.0, -0.18), Vector3(0.18, 19.0, -0.18), Vector3(0.18, 19.0, 0.18), Vector3(-0.18, 19.0, 0.18)]
    for i in range(4):
        var leg_delta: Vector3 = top_points[i] - base_points[i]
        var leg_mesh := CylinderMesh.new()
        leg_mesh.top_radius = 0.085
        leg_mesh.bottom_radius = 0.12
        leg_mesh.height = leg_delta.length()
        var leg_node := _part(mast, leg_mesh, (base_points[i] + top_points[i]) * 0.5, steel)
        leg_node.quaternion = Quaternion(Vector3.UP, leg_delta.normalized())
    for level in range(1, 20):
        var y := float(level)
        var width := lerpf(1.35, 0.18, y / 19.0)
        var rail := BoxMesh.new()
        rail.size = Vector3(width * 2.0, 0.09, 0.09)
        _part(mast, rail, Vector3(0, y, -width), steel)
        _part(mast, rail, Vector3(0, y, width), steel)
        var cross := BoxMesh.new()
        cross.size = Vector3(0.09, 0.09, width * 2.0)
        _part(mast, cross, Vector3(-width, y, 0), steel)
        _part(mast, cross, Vector3(width, y, 0), steel)
        for corner in range(4):
            var next_corner := (corner + 1) % 4
            var y0 := y - 1.0
            var w0 := lerpf(1.35, 0.18, y0 / 19.0)
            var p0 := Vector3(base_points[corner].x * w0 / 1.35, y0, base_points[corner].z * w0 / 1.35)
            var p1 := Vector3(base_points[next_corner].x * width / 1.35, y, base_points[next_corner].z * width / 1.35)
            var delta := p1 - p0
            var brace := CylinderMesh.new()
            brace.top_radius = 0.035
            brace.bottom_radius = 0.035
            brace.height = delta.length()
            var brace_node := _part(mast, brace, (p0 + p1) * 0.5, steel)
            brace_node.quaternion = Quaternion(Vector3.UP, delta.normalized())
    var aerial := CylinderMesh.new()
    aerial.top_radius = 0.06
    aerial.bottom_radius = 0.06
    aerial.height = 3.2
    _part(mast, aerial, Vector3(0, 20.6, 0), steel)
    var warning_light := _sphere(mast, Vector3(0, 22.3, 0), 0.18, beacon)
    var mast_light := OmniLight3D.new()
    mast_light.position = Vector3(0, 22.3, 0)
    mast_light.light_color = Color(1.0, 0.12, 0.035)
    mast_light.light_energy = 1.1
    mast_light.omni_range = 7.0
    mast.add_child(mast_light)
    var antenna := _cylinder(mast, Vector3(0, 16.8, 0), 0.11, 3.6, steel)
    for dish_y in [12.5, 14.8, 17.0]:
        var dish := SphereMesh.new()
        dish.radius = 0.8
        dish.height = 0.18
        var dish_node := _part(mast, dish, Vector3(0.0, dish_y, 0.48), _mat(Color(0.72, 0.76, 0.77), 0.3, 0.58))
        dish_node.scale = Vector3(1.0, 0.28, 1.0)

func _ftth_workstation(at: Vector3) -> void:
    # A dedicated field-splicing scene: open outdoor cabinet, optical trays,
    # colour-coded fibres and real technician instruments. Purely decorative.
    var station := Node3D.new()
    station.name = "FTTH_Open_Cabinet_Field_Workstation"
    station.position = at
    add_child(station)

    var steel := _mat(Color(0.25, 0.30, 0.33), 0.38, 0.72)
    var cabinet := _surface_mat(Color(0.62, 0.68, 0.70), "res://assets/textures/concrete.svg", 0.62, 0.28, Vector3(1.8, 1.8, 1.8))
    var dark := _mat(Color(0.035, 0.055, 0.068), 0.46, 0.32)
    var inner := _mat(Color(0.16, 0.20, 0.22), 0.68, 0.16)
    var blue := _mat(Color(0.025, 0.22, 0.52), 0.34, 0.22)
    var warning := _mat(Color(0.95, 0.66, 0.08), 0.52, 0.08)

    # Concrete pad and open enclosure. Front faces the camera (-Z).
    _detail_box("Podstawa stanowiska FTTH", Vector3(0, 0.10, 0), Vector3(2.15, 0.20, 1.35), Color(0.34, 0.36, 0.36), station)
    _rounded_box(station, Vector3(1.58, 1.88, 0.10), Vector3(0, 1.12, 0.34), cabinet, 0.055)
    _rounded_box(station, Vector3(0.12, 1.82, 0.72), Vector3(-0.73, 1.12, -0.02), cabinet, 0.045)
    _rounded_box(station, Vector3(0.12, 1.82, 0.72), Vector3(0.73, 1.12, -0.02), cabinet, 0.045)
    _rounded_box(station, Vector3(1.58, 0.10, 0.72), Vector3(0, 2.02, -0.02), cabinet, 0.04)
    _rounded_box(station, Vector3(1.58, 0.10, 0.72), Vector3(0, 0.22, -0.02), cabinet, 0.04)
    _detail_box("Wnętrze szafy FTTH", Vector3(0, 1.12, 0.275), Vector3(1.30, 1.54, 0.025), Color(0.10, 0.14, 0.16), station)
    # Recessed inner frame, gasket and side ventilation make the enclosure
    # read as a manufactured outdoor telecom cabinet rather than a box frame.
    var gasket := _mat(Color(0.018, 0.027, 0.032), 0.92, 0.02)
    var inner_frame := _mat(Color(0.34, 0.40, 0.43), 0.42, 0.66)
    for frame_x in [-0.665, 0.665]:
        _detail_box("Profil ramy wewnetrznej", Vector3(frame_x, 1.12, 0.245), Vector3(0.035, 1.58, 0.055), inner_frame, station)
    for frame_y in [0.34, 1.90]:
        _detail_box("Profil ramy poziomej", Vector3(0, frame_y, 0.245), Vector3(1.34, 0.035, 0.055), inner_frame, station)
    for side in [-1.0, 1.0]:
        for vent_i in range(7):
            var vent := BoxMesh.new()
            vent.size = Vector3(0.018, 0.035, 0.42)
            _part(station, vent, Vector3(side * 0.797, 0.62 + float(vent_i) * 0.105, 0.12), dark)
        for bolt_y in [0.34, 1.90]:
            _sphere(station, Vector3(side * 0.70, bolt_y, 0.242), 0.022, steel)
    # Continuous dark seal follows the cabinet opening behind the door.
    _detail_box("Uszczelka pionowa lewa", Vector3(-0.685, 1.12, 0.225), Vector3(0.025, 1.60, 0.035), gasket, station)
    _detail_box("Uszczelka pionowa prawa", Vector3(0.685, 1.12, 0.225), Vector3(0.025, 1.60, 0.035), gasket, station)

    # Swing-open door with recessed panel, hinges, handle and warning plate.
    var door := Node3D.new()
    door.name = "Otwarte_drzwiczki_szafy"
    door.position = Vector3(-0.88, 1.12, -0.05)
    door.rotation.y = -0.95
    station.add_child(door)
    _rounded_box(door, Vector3(0.78, 1.78, 0.10), Vector3(-0.37, 0, 0), cabinet, 0.055)
    _detail_box("Wewnętrzny panel drzwi", Vector3(-0.37, 0, -0.056), Vector3(0.60, 1.52, 0.025), Color(0.20, 0.25, 0.27), door)
    _detail_box("Ostrzeżenie laserowe", Vector3(-0.37, 0.55, -0.078), Vector3(0.46, 0.20, 0.025), Color(0.92, 0.68, 0.08), door)
    _detail_box("Zamek szafy", Vector3(-0.08, 0.02, -0.09), Vector3(0.07, 0.22, 0.07), Color(0.10, 0.12, 0.13), door)
    for hinge_y in [-0.62, 0.0, 0.62]:
        _cylinder(station, Vector3(-0.79, 1.12 + hinge_y, -0.12), 0.035, 0.18, steel)

    # Optical distribution field: adapters, pigtails and numbered labels.
    _rounded_box(station, Vector3(1.18, 0.34, 0.12), Vector3(0, 1.66, 0.12), dark, 0.025)
    for port in range(12):
        var x := -0.52 + float(port) * 0.095
        var adapter := _mat(Color(0.05, 0.72, 0.29) if port % 2 == 0 else Color(0.12, 0.36, 0.88), 0.32, 0.08)
        _detail_box("Adapter SC APC %02d" % (port + 1), Vector3(x, 1.66, 0.045), Vector3(0.065, 0.12, 0.035), adapter, station)
    for tray in range(3):
        var y := 1.28 - float(tray) * 0.34
        _rounded_box(station, Vector3(1.12, 0.055, 0.48), Vector3(0, y, 0.02), _mat(Color(0.72, 0.75, 0.73), 0.78), 0.018)
        # Raised retaining lips and hinge barrels define each removable splice tray.
        var tray_edge := _mat(Color(0.46, 0.51, 0.53), 0.62, 0.34)
        for edge_x in [-0.54, 0.54]:
            _detail_box("Boczna prowadnica tacki", Vector3(edge_x, y + 0.045, 0.02), Vector3(0.025, 0.055, 0.43), tray_edge, station)
        for hinge_x in [-0.43, 0.43]:
            _cylinder(station, Vector3(hinge_x, y + 0.045, -0.205), 0.018, 0.10, steel)
        for screw_x in [-0.49, 0.49]:
            _sphere(station, Vector3(screw_x, y + 0.047, 0.225), 0.014, dark)
        _detail_box("Pokrywa tacki spawów", Vector3(0, y + 0.035, -0.02), Vector3(1.04, 0.018, 0.39), Color(0.28, 0.34, 0.36), station)
        for fibre in range(6):
            var colour: Color = [Color(0.08, 0.36, 0.95), Color(0.98, 0.55, 0.08), Color(0.12, 0.72, 0.28), Color(0.65, 0.20, 0.78), Color(0.90, 0.82, 0.58), Color(0.18, 0.72, 0.78)][fibre]
            var strand := _mat(colour, 0.38, 0.05)
            var z := -0.19 + float(fibre) * 0.065
            _cable_span(Vector3(-0.43, y + 0.055, z), Vector3(0.43, y + 0.055, z), 0.018, strand, station)

    # Fusion splicer with illuminated screen, clamps and heater channel.
    var splicer := Node3D.new()
    splicer.name = "Spawarka_swiatlowodowa"
    splicer.position = Vector3(-1.75, 0.0, -0.15)
    splicer.rotation.y = 0.18
    station.add_child(splicer)
    _rounded_box(splicer, Vector3(0.88, 0.28, 0.64), Vector3(0, 0.82, 0), _mat(Color(0.16, 0.20, 0.22), 0.32, 0.42), 0.075)
    _rounded_box(splicer, Vector3(0.62, 0.38, 0.055), Vector3(0, 1.14, -0.18), _mat(Color(0.035, 0.12, 0.17), 0.18, 0.22), 0.035)
    _detail_box("Ekran spawarki", Vector3(0, 1.14, -0.213), Vector3(0.52, 0.27, 0.012), Color(0.08, 0.48, 0.66), splicer)
    for side in [-1.0, 1.0]:
        _detail_box("Uchwyt włókna spawarki", Vector3(side * 0.28, 0.99, -0.12), Vector3(0.18, 0.035, 0.10), Color(0.62, 0.66, 0.68), splicer)

    # OTDR optical tester and protective tool case.
    var otdr := Node3D.new()
    otdr.name = "Miernik_OTDR"
    otdr.position = Vector3(1.75, 0.0, -0.12)
    otdr.rotation.y = -0.22
    station.add_child(otdr)
    _rounded_box(otdr, Vector3(0.62, 0.88, 0.18), Vector3(0, 0.48, 0), _mat(Color(0.12, 0.18, 0.20), 0.42, 0.22), 0.07)
    _rounded_box(otdr, Vector3(0.47, 0.32, 0.035), Vector3(0, 0.62, -0.105), _mat(Color(0.025, 0.10, 0.14), 0.18, 0.15), 0.025)
    _detail_box("Wyswietlacz OTDR", Vector3(0, 0.62, -0.128), Vector3(0.39, 0.23, 0.012), Color(0.06, 0.55, 0.70), otdr)
    for button_i in range(3):
        _sphere(otdr, Vector3(-0.16 + float(button_i) * 0.16, 0.31, -0.11), 0.035, warning)

    _rounded_box(station, Vector3(1.18, 0.42, 0.78), Vector3(0, 0.38, 1.30), _mat(Color(0.07, 0.12, 0.16), 0.54, 0.28), 0.09)
    for latch_x in [-0.42, 0.42]:
        _detail_box("Zatrzask walizki narzedziowej", Vector3(latch_x, 0.61, 0.89), Vector3(0.12, 0.08, 0.04), Color(0.62, 0.67, 0.69), station)
    # A small task lamp adds a warm pool of light on the open fibre cabinet.
    # Compact articulated LED work light above the splice field.
    var lamp_arm := CylinderMesh.new()
    lamp_arm.top_radius = 0.018
    lamp_arm.bottom_radius = 0.018
    lamp_arm.height = 0.34
    var arm_node := _part(station, lamp_arm, Vector3(0.52, 2.20, -0.36), steel)
    arm_node.rotation.z = -0.34
    _rounded_box(station, Vector3(0.34, 0.075, 0.13), Vector3(0.60, 2.36, -0.36), blue, 0.035)
    var lamp_diffuser := _mat(Color(0.72, 0.88, 1.0), 0.24, 0.0)
    lamp_diffuser.emission_enabled = true
    lamp_diffuser.emission = Color(0.34, 0.68, 1.0)
    lamp_diffuser.emission_energy_multiplier = 1.8
    _detail_box("Dyfuzor lampy LED", Vector3(0.60, 2.315, -0.36), Vector3(0.27, 0.018, 0.085), lamp_diffuser, station)
    var task_light := OmniLight3D.new()
    task_light.position = Vector3(0, 2.35, -0.45)
    task_light.light_color = Color(0.42, 0.72, 1.0)
    task_light.light_energy = 0.55
    task_light.omni_range = 4.5
    station.add_child(task_light)
    # Two realistic field cable reels make the workstation read as an active
    # installation site, with wound optical cable and metal carrying axles.
    for reel_index in range(2):
        var reel := Node3D.new()
        reel.name = "Beben_kabla_swiatlowodowego_%02d" % (reel_index + 1)
        reel.position = Vector3(-2.75 + float(reel_index) * 5.5, 0.0, 1.15)
        reel.rotation.y = -0.18 if reel_index == 0 else 0.18
        station.add_child(reel)
        var drum := _mat(Color(0.12, 0.16, 0.18), 0.64, 0.52)
        var flange := _mat(Color(0.76, 0.79, 0.77), 0.48, 0.62)
        var cable := _mat(Color(0.025, 0.035, 0.045), 0.82, 0.04)
        _cylinder(reel, Vector3(0, 0.48, 0), 0.39, 0.62, drum).rotation.z = PI / 2.0
        for side in [-1.0, 1.0]:
            _cylinder(reel, Vector3(side * 0.34, 0.48, 0), 0.57, 0.075, flange).rotation.z = PI / 2.0
            var coil := TorusMesh.new()
            coil.inner_radius = 0.405
            coil.outer_radius = 0.455
            coil.rings = 48
            coil.ring_segments = 12
            var coil_node := _part(reel, coil, Vector3(side * 0.39, 0.48, 0), cable)
            coil_node.rotation.y = PI / 2.0
        _cylinder(reel, Vector3(0, 0.48, 0), 0.10, 0.94, steel).rotation.z = PI / 2.0
        for spoke in range(8):
            var angle := TAU * float(spoke) / 8.0
            var spoke_mesh := BoxMesh.new()
            spoke_mesh.size = Vector3(0.035, 0.78, 0.07)
            var spoke_node := _part(reel, spoke_mesh, Vector3(0, 0.48, 0), flange)
            spoke_node.rotation.x = angle
        var reel_label := Label3D.new()
        reel_label.text = "FIBER  •  1 KM" if reel_index == 0 else "DROP  •  FTTH"
        reel_label.font_size = 18
        reel_label.pixel_size = 0.004
        reel_label.position = Vector3(0, 1.12, -0.04)
        reel_label.modulate = Color(0.80, 0.91, 0.98)
        reel.add_child(reel_label)

func _surface_mat(color: Color, texture_path: String, roughness: float, metallic: float, uv_scale: Vector3) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    if ResourceLoader.exists(texture_path):
        material.albedo_texture = load(texture_path) as Texture2D
    material.roughness = roughness
    material.metallic = metallic
    material.uv1_scale = uv_scale
    material.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
    return material

func _mat(color: Color, roughness := 0.82, metallic := 0.0) -> StandardMaterial3D:
    var m := StandardMaterial3D.new()
    m.albedo_color = color
    m.roughness = roughness
    m.metallic = metallic
    return m

func _part(parent: Node3D, mesh: Mesh, at: Vector3, material: Material, rot := Vector3.ZERO) -> MeshInstance3D:
    var n := MeshInstance3D.new()
    n.mesh = mesh
    n.position = at
    n.rotation = rot
    n.material_override = material
    parent.add_child(n)
    return n

func _cylinder(parent: Node3D, at: Vector3, radius: float, height: float, material: Material, top_radius := -1.0) -> MeshInstance3D:
    var mesh := CylinderMesh.new()
    mesh.bottom_radius = radius
    mesh.top_radius = radius if top_radius < 0.0 else top_radius
    mesh.height = height
    mesh.radial_segments = 20
    return _part(parent, mesh, at, material)

func _sphere(parent: Node3D, at: Vector3, radius: float, material: Material, scale := Vector3.ONE) -> MeshInstance3D:
    var mesh := SphereMesh.new()
    mesh.radius = radius
    mesh.height = radius * 2.0
    mesh.radial_segments = 20
    mesh.rings = 12
    var node := _part(parent, mesh, at, material)
    node.scale = scale
    return node

func _materials_and_landscape() -> void:
    var grass := _mat(Color(0.31, 0.43, 0.25))
    var verge := _surface_mat(Color(0.38, 0.43, 0.29), "res://assets/textures/grass.svg", 0.96, 0.0, Vector3(3.2, 3.2, 3.2))
    var soil := _mat(Color(0.24, 0.19, 0.12), 1.0)
    var stone := _mat(Color(0.47, 0.47, 0.41), 0.94)
    var blade_materials := [
        _mat(Color(0.20, 0.34, 0.16), 0.96),
        _mat(Color(0.29, 0.43, 0.19), 0.96),
        _mat(Color(0.39, 0.48, 0.22), 0.96),
        _mat(Color(0.47, 0.48, 0.24), 0.96)
    ]
    for side in [-1.0, 1.0]:
        var strip := BoxMesh.new()
        strip.size = Vector3(3.0, 0.12, 92.0)
        _part(self, strip, Vector3(side * 8.0, -0.02, -1.0), verge)
        for i in range(18):
            var z := -45.0 + float(i) * 5.2
            # Irregular exposed soil and gravel break up the perfectly clean
            # green verge and make the roadside feel lived-in.
            if i % 2 == 0:
                var soil_patch := SphereMesh.new()
                soil_patch.radius = 0.72
                soil_patch.height = 0.10
                var patch := _part(self, soil_patch, Vector3(side * (7.2 + sin(float(i) * 1.7) * 0.55), 0.035, z + 1.0), soil)
                patch.scale = Vector3(1.7, 0.55, 1.15)
            for cluster in range(5):
                var cx: float = side * (6.75 + float(cluster) * 0.52 + sin(float(i * 3 + cluster)) * 0.18)
                _grass_tuft(Vector3(cx, 0.045, z + float(cluster % 2) * 0.72), 0.72 + float((i + cluster) % 4) * 0.12, blade_materials[(i + cluster) % blade_materials.size()])
            if i % 3 == 1:
                var pebble := SphereMesh.new()
                pebble.radius = 0.13
                pebble.height = 0.12
                var stone_node := _part(self, pebble, Vector3(side * (9.0 + sin(float(i)) * 0.35), 0.07, z + 1.8), stone)
                stone_node.scale = Vector3(1.6, 0.55, 0.9)

func _grass_tuft(at: Vector3, height: float, material: Material) -> void:
    # Thin tapered blades in a loose radial fan replace the old flat green
    # blobs. Each clump has a slightly different silhouette and lean.
    for blade in range(7):
        var angle := TAU * float(blade) / 7.0 + sin(at.z * 0.31 + float(blade)) * 0.22
        var lean := 0.10 + float((blade * 3 + int(abs(at.z))) % 5) * 0.035
        var blade_mesh := CylinderMesh.new()
        blade_mesh.top_radius = 0.004
        blade_mesh.bottom_radius = 0.022
        blade_mesh.height = height * (0.62 + float(blade % 3) * 0.13)
        blade_mesh.radial_segments = 5
        var direction := Vector3(cos(angle) * lean, 1.0, sin(angle) * lean).normalized()
        var node := _part(self, blade_mesh, at + direction * height * 0.27, material)
        node.quaternion = Quaternion(Vector3.UP, direction)

func _trees_and_gardens() -> void:
    # Keep the residential facades unobstructed. The previous tree row sat
    # directly on top of the house positions and visually merged with roofs.
    var tree_positions := [
        Vector3(-23.0, 0.0, -39.0), Vector3(23.0, 0.0, -38.0),
        Vector3(-25.0, 0.0, -18.0), Vector3(25.0, 0.0, -16.0),
        Vector3(-22.0, 0.0, 2.0), Vector3(24.0, 0.0, 5.0),
        Vector3(-25.0, 0.0, 25.0), Vector3(23.0, 0.0, 29.0)
    ]
    for tree_index in range(tree_positions.size()):
        _broadleaf_tree(tree_positions[tree_index], tree_index)
    # Layered, irregular hedges use overlapping foliage masses of varied
    # scale and hue rather than evenly spaced identical green balls.
    var foliage := [
        _mat(Color(0.075, 0.19, 0.095), 0.98),
        _mat(Color(0.12, 0.25, 0.11), 0.98),
        _mat(Color(0.18, 0.30, 0.13), 0.98),
        _mat(Color(0.23, 0.33, 0.15), 0.98)
    ]
    for side in [-1.0, 1.0]:
        for row in range(5):
            var hedge := Node3D.new()
            hedge.name = "Organic_Roadside_Hedge"
            hedge.position = Vector3(side * 10.1, 0, -30.0 + float(row) * 15.0)
            add_child(hedge)
            for k in range(9):
                var z_offset := float(k) * 0.68 - 2.72
                var x_offset := sin(float(k) * 1.8 + float(row)) * 0.22
                var base_scale := 0.72 + float((k + row) % 4) * 0.12
                _sphere(hedge, Vector3(x_offset, 0.54 + base_scale * 0.20, z_offset), 0.54, foliage[(k + row) % foliage.size()], Vector3(1.12 * base_scale, 0.78 * base_scale, 1.0 * base_scale))
                if k % 2 == 0:
                    _sphere(hedge, Vector3(x_offset + 0.18, 0.88, z_offset + 0.18), 0.34, foliage[(k + row + 2) % foliage.size()], Vector3(1.1, 0.85, 1.0))
            # Small flowering details are sparse and deliberately uneven.
            for flower in range(3):
                var flower_z := -2.2 + float((flower * 5 + row) % 8) * 0.58
                _sphere(hedge, Vector3(0.28, 1.12 + float(flower % 2) * 0.12, flower_z), 0.055, _mat(Color(0.88, 0.73, 0.42), 0.82))

func _broadleaf_tree(at: Vector3, variant: int) -> void:
    var tree := Node3D.new()
    tree.name = "Detailed_Broadleaf_Tree_%02d" % variant
    tree.position = at
    add_child(tree)
    var bark := _mat(Color(0.19, 0.115, 0.075), 0.96)
    var bark_light := _mat(Color(0.29, 0.18, 0.11), 0.94)
    var leaf_materials := [
        _mat(Color(0.105, 0.19, 0.075), 0.98),
        _mat(Color(0.16, 0.25, 0.085), 0.98),
        _mat(Color(0.22, 0.29, 0.105), 0.98),
        _mat(Color(0.29, 0.31, 0.12), 0.98)
    ]
    var trunk_height := 5.1 + float(variant % 3) * 0.55
    var trunk := _cylinder(tree, Vector3(0, trunk_height * 0.5, 0), 0.34, trunk_height, bark, 0.13)
    trunk.rotation.z = -0.035 if variant % 2 == 0 else 0.045
    # Five substantial limbs branch outward from different heights.
    for branch in range(5):
        var angle := TAU * float(branch) / 5.0 + float(variant) * 0.37
        var start := Vector3(0, 2.6 + float(branch % 3) * 0.72, 0)
        var direction := Vector3(cos(angle) * (1.25 + float(branch % 2) * 0.25), 1.15, sin(angle) * (1.25 + float(branch % 2) * 0.25))
        var length := direction.length()
        var limb := _cylinder(tree, start + direction * 0.5, 0.13, length, bark_light, 0.055)
        limb.quaternion = Quaternion(Vector3.UP, direction.normalized())
    # Layered, overlapping foliage masses use smooth high-resolution spheres,
    # varied scale and several natural greens to avoid the angular GLB crowns.
    for cluster in range(13):
        var angle := TAU * float(cluster) * 0.618 + float(variant) * 0.43
        var ring := 0.85 + float(cluster % 4) * 0.32
        var crown_y := 4.65 + float((cluster * 7 + variant) % 5) * 0.42
        var radius := 0.95 + float((cluster + variant) % 4) * 0.16
        var crown_pos := Vector3(cos(angle) * ring, crown_y, sin(angle) * ring)
        var crown := _sphere(tree, crown_pos, radius, leaf_materials[(cluster + variant) % leaf_materials.size()], Vector3(1.0 + float(cluster % 3) * 0.16, 0.82 + float(cluster % 2) * 0.18, 1.0 + float((cluster + 1) % 3) * 0.12))
        var sphere_mesh := crown.mesh as SphereMesh
        sphere_mesh.radial_segments = 32
        sphere_mesh.rings = 20
    var crown_top := _sphere(tree, Vector3(0, 6.35, 0), 1.22, leaf_materials[(variant + 2) % leaf_materials.size()], Vector3(1.0, 0.92, 1.0))
    var top_mesh := crown_top.mesh as SphereMesh
    top_mesh.radial_segments = 32
    top_mesh.rings = 20

func _spawn_environment_model(path: String, at: Vector3, model_scale: Vector3) -> Node3D:
    if not ResourceLoader.exists(path):
        push_warning("Missing environment model: " + path)
        return null
    var packed := load(path) as PackedScene
    if packed == null:
        push_warning("Could not import GLB: " + path)
        return null
    var instance := packed.instantiate() as Node3D
    if instance == null:
        return null
    instance.position = at
    instance.scale = model_scale
    add_child(instance)
    return instance

func _street_furniture() -> void:
    var curb_mat := _mat(Color(0.55, 0.56, 0.53))
    for i in range(9):
        var z := -38.0 + float(i) * 9.5
        for side in [-1.0, 1.0]:
            _spawn_environment_model("res://assets/models/props/Streetlight.glb", Vector3(side * 6.4, 0, z), Vector3.ONE)
            var curb := BoxMesh.new()
            curb.size = Vector3(0.18, 0.16, 8.5)
            _part(self, curb, Vector3(side * 5.25, 0.08, z), curb_mat)

func _bus_stop(at: Vector3) -> void:
    var shelter := Node3D.new()
    shelter.name = "Polish_Village_Bus_Shelter"
    shelter.position = at
    add_child(shelter)
    var steel := _mat(Color(0.13, 0.18, 0.21), 0.38, 0.72)
    var glass := _mat(Color(0.28, 0.43, 0.48), 0.16, 0.28)
    glass.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    glass.albedo_color = Color(0.28, 0.43, 0.48, 0.38)
    var roof_mat := _mat(Color(0.12, 0.17, 0.20), 0.34, 0.62)
    var bench_mat := _mat(Color(0.34, 0.22, 0.13), 0.76)
    var blue := _mat(Color(0.025, 0.20, 0.42), 0.38, 0.12)
    # Paved platform and slim steel frame.
    var platform := BoxMesh.new()
    platform.size = Vector3(2.15, 0.10, 3.65)
    _part(shelter, platform, Vector3(0, 0.07, 0), _mat(Color(0.49, 0.50, 0.47)))
    for x in [-0.98, 0.98]:
        for z in [-1.62, 1.62]:
            _cylinder(shelter, Vector3(x, 1.35, z), 0.045, 2.7, steel)
    # Side and rear glass panels leave the street-facing side open.
    for z in [-1.58, 1.58]:
        var side_glass := BoxMesh.new()
        side_glass.size = Vector3(0.025, 1.92, 1.45)
        _part(shelter, side_glass, Vector3(-0.96, 1.38, z * 0.52), glass)
    var rear_glass := BoxMesh.new()
    rear_glass.size = Vector3(1.82, 1.92, 0.025)
    _part(shelter, rear_glass, Vector3(0, 1.38, 1.58), glass)
    var canopy := BoxMesh.new()
    canopy.size = Vector3(2.28, 0.14, 3.82)
    _part(shelter, canopy, Vector3(0, 2.78, 0), roof_mat)
    var fascia := BoxMesh.new()
    fascia.size = Vector3(2.22, 0.24, 0.12)
    _part(shelter, fascia, Vector3(0, 2.62, -1.86), steel)
    # Timber bench with individual slats and metal supports.
    for slat in range(4):
        var seat := BoxMesh.new()
        seat.size = Vector3(1.32, 0.075, 0.13)
        _part(shelter, seat, Vector3(0.12, 0.66, 0.65 + float(slat) * 0.16), bench_mat)
    for x in [-0.45, 0.65]:
        _cylinder(shelter, Vector3(x, 0.42, 0.9), 0.035, 0.48, steel)
    # Stop marker and timetable case.
    var sign_post := CylinderMesh.new()
    sign_post.top_radius = 0.035
    sign_post.bottom_radius = 0.045
    sign_post.height = 2.65
    _part(shelter, sign_post, Vector3(1.18, 1.33, -1.45), steel)
    var sign_board := BoxMesh.new()
    sign_board.size = Vector3(0.46, 0.66, 0.08)
    _part(shelter, sign_board, Vector3(1.18, 2.45, -1.45), blue)
    var stop_label := Label3D.new()
    stop_label.text = "AUTOBUS"
    stop_label.font_size = 24
    stop_label.pixel_size = 0.003
    stop_label.position = Vector3(1.18, 2.40, -1.505)
    stop_label.rotation.y = PI
    stop_label.modulate = Color.WHITE
    shelter.add_child(stop_label)
    var timetable := BoxMesh.new()
    timetable.size = Vector3(0.54, 0.72, 0.045)
    _part(shelter, timetable, Vector3(0.78, 1.55, -1.64), _mat(Color(0.91, 0.91, 0.85)))
    for line in range(5):
        var route_line := BoxMesh.new()
        route_line.size = Vector3(0.34, 0.018, 0.012)
        _part(shelter, route_line, Vector3(0.78, 1.78 - float(line) * 0.11, -1.67), blue)
    # Small warm ceiling light.
    var light := OmniLight3D.new()
    light.position = Vector3(0, 2.55, 0)
    light.light_color = Color(1.0, 0.78, 0.52)
    light.light_energy = 0.45
    light.omni_range = 5.5
    shelter.add_child(light)

func _telecom_details() -> void:
    var cable_mat := _mat(Color(0.025, 0.035, 0.045), 0.48)
    var bracket_mat := _mat(Color(0.22, 0.25, 0.27), 0.35, 0.72)
    # Thin messenger wire and separate fibre cable spans, with visible sag.
    for i in range(8):
        var z1 := -35.0 + float(i) * 10.0
        var a := Vector3(5.8, 7.7, z1)
        var b := Vector3(5.8, 7.7, z1 + 10.0)
        _cable_span(a, b, 0.28, cable_mat)
        _cable_span(a + Vector3(0.18, -0.28, 0), b + Vector3(0.18, -0.28, 0), 0.16, cable_mat)
        _sphere(self, a, 0.075, bracket_mat, Vector3(1.0, 0.55, 1.0))
        _sphere(self, b, 0.075, bracket_mat, Vector3(1.0, 0.55, 1.0))
    # Pole-mounted optical splice closures and service drops to street cabinets.
    var closure_mat := _mat(Color(0.13, 0.17, 0.19), 0.62)
    var clamp_mat := _mat(Color(0.45, 0.49, 0.50), 0.34, 0.68)
    for i in range(6):
        var z := -28.0 + float(i) * 11.0
        var closure := CylinderMesh.new()
        closure.top_radius = 0.13
        closure.bottom_radius = 0.13
        closure.height = 0.82
        closure.radial_segments = 20
        _part(self, closure, Vector3(5.8, 7.0, z), closure_mat, Vector3(PI / 2.0, 0, 0))
        for end_sign in [-1.0, 1.0]:
            _cylinder(self, Vector3(5.8, 7.0, z + end_sign * 0.38), 0.16, 0.08, clamp_mat, 0.12).rotation.x = PI / 2.0
        var drop_start := Vector3(5.8, 6.85, z + 0.12)
        var drop_end := Vector3(5.8, 2.55, z + 2.2)
        _cable_span(drop_start, drop_end, 0.12, cable_mat)
        var tag := Label3D.new()
        tag.text = "FO"
        tag.font_size = 16
        tag.pixel_size = 0.0025
        tag.position = Vector3(5.98, 7.22, z)
        tag.modulate = Color(0.9, 0.92, 0.86)
        add_child(tag)

func _cable_span(a: Vector3, b: Vector3, sag: float, material: Material, parent: Node3D = null) -> void:
    # Build a real round cable from short aligned cylinder sections; this keeps
    # the silhouette cylindrical from every camera angle, unlike a flat ribbon.
    var target_parent: Node3D = self if parent == null else parent
    var steps := 32
    var previous := a
    for i in range(1, steps + 1):
        var t := float(i) / float(steps)
        var current := a.lerp(b, t) + Vector3(0, -4.0 * sag * t * (1.0 - t), 0)
        var segment := current - previous
        var length := segment.length()
        if length > 0.001:
            var mesh := CylinderMesh.new()
            mesh.top_radius = 0.018
            mesh.bottom_radius = 0.018
            mesh.height = length * 1.025
            mesh.radial_segments = 8
            var piece := MeshInstance3D.new()
            piece.name = "Round_Fibre_Cable_Segment"
            piece.mesh = mesh
            piece.material_override = material
            piece.position = (previous + current) * 0.5
            piece.quaternion = Quaternion(Vector3.UP, segment.normalized())
            target_parent.add_child(piece)
        previous = current


func _telecom_cabinets() -> void:
    var cabinet_body := _mat(Color(0.66, 0.70, 0.70), 0.48, 0.18)
    var cabinet_door := _mat(Color(0.76, 0.79, 0.78), 0.42, 0.12)
    var dark := _mat(Color(0.12, 0.16, 0.18), 0.58, 0.28)
    var blue := _mat(Color(0.025, 0.20, 0.42), 0.38, 0.12)
    var label_mat := _mat(Color(0.92, 0.94, 0.88), 0.62)
    for i in range(4):
        var cabinet := Node3D.new()
        cabinet.name = "FTTH_Distribution_Cabinet_%02d" % i
        cabinet.position = Vector3(8.35, 0, -29.0 + float(i) * 19.0)
        add_child(cabinet)
        # Concrete plinth and raised metal enclosure.
        var plinth := BoxMesh.new()
        plinth.size = Vector3(1.38, 0.28, 0.92)
        _part(cabinet, plinth, Vector3(0, 0.14, 0), dark)
        var shell := BoxMesh.new()
        shell.size = Vector3(1.22, 1.72, 0.78)
        _part(cabinet, shell, Vector3(0, 1.12, 0), cabinet_body)
        var door := BoxMesh.new()
        door.size = Vector3(1.08, 1.54, 0.055)
        _part(cabinet, door, Vector3(0, 1.14, -0.418), cabinet_door)
        # Door frame, hinge barrels and locking handle.
        for side in [-1.0, 1.0]:
            var stile := BoxMesh.new()
            stile.size = Vector3(0.045, 1.58, 0.065)
            _part(cabinet, stile, Vector3(side * 0.55, 1.14, -0.46), dark)
            for hinge_y in [0.55, 1.12, 1.72]:
                _cylinder(cabinet, Vector3(side * 0.53, hinge_y, -0.49), 0.035, 0.13, dark)
        var handle := BoxMesh.new()
        handle.size = Vector3(0.055, 0.28, 0.07)
        _part(cabinet, handle, Vector3(0.40, 1.12, -0.49), dark)
        var lock := _sphere(cabinet, Vector3(0.40, 1.12, -0.535), 0.045, blue)
        # Ventilation slots and rain hood.
        for row in range(5):
            var vent := BoxMesh.new()
            vent.size = Vector3(0.38, 0.025, 0.018)
            _part(cabinet, vent, Vector3(-0.02, 0.55 + float(row) * 0.075, -0.46), dark)
        var hood := BoxMesh.new()
        hood.size = Vector3(1.34, 0.10, 0.92)
        _part(cabinet, hood, Vector3(0, 2.03, 0), dark)
        # FiberNet identification plate and optical warning.
        var plate := BoxMesh.new()
        plate.size = Vector3(0.62, 0.19, 0.025)
        _part(cabinet, plate, Vector3(-0.06, 1.72, -0.48), blue)
        var brand := Label3D.new()
        brand.text = "FIBERNET  |  FTTH"
        brand.font_size = 24
        brand.pixel_size = 0.0028
        brand.position = Vector3(-0.06, 1.68, -0.505)
        brand.modulate = Color.WHITE
        cabinet.add_child(brand)
        var warning := Label3D.new()
        warning.text = "UWAGA\nŚWIATŁOWÓD"
        warning.font_size = 18
        warning.pixel_size = 0.0024
        warning.position = Vector3(-0.04, 0.92, -0.49)
        warning.modulate = Color(0.85, 0.18, 0.08)
        cabinet.add_child(warning)
        # Cable entry glands along the lower rear edge.
        for gland_i in range(4):
            _cylinder(cabinet, Vector3(-0.36 + float(gland_i) * 0.24, 0.28, 0.43), 0.055, 0.12, dark)
        # Small inspection pad around the cabinet.
        var pad := BoxMesh.new()
        pad.size = Vector3(1.75, 0.08, 1.28)
        _part(cabinet, pad, Vector3(0, 0.04, 0.08), _mat(Color(0.43, 0.44, 0.41)))

func _rounded_box(parent: Node3D, size: Vector3, at: Vector3, material: Material, bevel := 0.12) -> CSGBox3D:
    var shape := CSGBox3D.new()
    shape.size = size
    shape.bevel_enabled = true
    shape.bevel_depth = minf(bevel, minf(size.x, minf(size.y, size.z)) * 0.22)
    shape.bevel_segments = 6
    shape.position = at
    shape.material = material
    shape.use_collision = false
    parent.add_child(shape)
    return shape

func _service_van(at: Vector3) -> void:
    var van := Node3D.new()
    van.name = "FiberNet_Service_Van"
    van.position = at
    add_child(van)
    var white := _mat(Color(0.84, 0.87, 0.88), 0.42)
    var blue := _mat(Color(0.025, 0.22, 0.48), 0.34, 0.12)
    var glass := _mat(Color(0.055, 0.13, 0.18), 0.18, 0.18)
    var rubber := _mat(Color(0.025, 0.03, 0.035), 0.92)
    var chrome := _mat(Color(0.52, 0.59, 0.62), 0.25, 0.8)
    # Replace the stacked rectangular body blocks with one continuous, tapered
    # side-profile shell. The extrusion gives the van a proper bonnet, sloped
    # windscreen line, raised cargo roof and rounded rear silhouette.
    # Keep the continuous tapered body, but cut real wheel wells through the
    # shell so the tyres do not look embedded in a solid slab.
    var body_csg := CSGCombiner3D.new()
    body_csg.name = "Van_Body_With_Cut_Wheel_Arches"
    body_csg.use_collision = false
    van.add_child(body_csg)
    var body_shell := CSGPolygon3D.new()
    body_shell.name = "Continuous_Tapered_Van_Body"
    body_shell.polygon = PackedVector2Array([
        Vector2(2.28, 0.62),
        Vector2(2.28, 1.42),
        Vector2(1.82, 1.48),
        Vector2(1.12, 2.58),
        Vector2(0.82, 2.64),
        Vector2(-1.86, 2.64),
        Vector2(-2.25, 2.34),
        Vector2(-2.25, 0.62)
    ])
    body_shell.depth = 2.12
    body_shell.rotation.y = PI / 2.0
    body_shell.material = white
    body_shell.use_collision = false
    body_shell.smooth_faces = true
    body_csg.add_child(body_shell)
    for wheel_z in [-1.48, 1.42]:
        var wheel_well := CSGCylinder3D.new()
        wheel_well.name = "Wheel_Arch_Cutout"
        wheel_well.radius = 0.55
        wheel_well.height = 2.5
        wheel_well.sides = 48
        wheel_well.operation = CSGShape3D.OPERATION_SUBTRACTION
        wheel_well.position = Vector3(0, 0.53, wheel_z)
        wheel_well.rotation.z = PI / 2.0
        wheel_well.use_collision = false
        body_csg.add_child(wheel_well)
    var windscreen := BoxMesh.new()
    windscreen.size = Vector3(1.72, 1.16, 0.035)
    # Negative X rotation follows the actual rearward-rising windscreen rake.
    _part(van, windscreen, Vector3(0, 2.02, -1.49), glass, Vector3(-0.60, 0, 0))
    for side in [-1.0, 1.0]:
        var side_window := BoxMesh.new()
        side_window.size = Vector3(0.035, 0.68, 0.78)
        _part(van, side_window, Vector3(side * 1.005, 2.08, -1.1), glass)
        # Fine rubber glazing seals and a metal window surround give the cab
        # glazing a fitted automotive finish instead of a floating dark tile.
        var window_seal := _mat(Color(0.018, 0.025, 0.03), 0.72, 0.08)
        for window_z in [-1.515, -0.685]:
            var window_pillar := BoxMesh.new()
            window_pillar.size = Vector3(0.045, 0.75, 0.045)
            _part(van, window_pillar, Vector3(side * 1.028, 2.08, window_z), window_seal)
        for window_y in [1.735, 2.425]:
            var window_rail := BoxMesh.new()
            window_rail.size = Vector3(0.045, 0.045, 0.86)
            _part(van, window_rail, Vector3(side * 1.028, window_y, -1.1), window_seal)
        var wheel := CylinderMesh.new()
        wheel.top_radius = 0.43
        wheel.bottom_radius = 0.43
        wheel.height = 0.25
        wheel.radial_segments = 24
        for z in [-1.48, 1.42]:
            # Deep tyre sidewall plus a separate alloy wheel face. The torus
            # gives the wheel a rounded shoulder instead of a flat black disc.
            _part(van, wheel, Vector3(side * 1.08, 0.53, z), rubber, Vector3(0, 0, PI / 2.0))
            var tyre_lip := TorusMesh.new()
            tyre_lip.inner_radius = 0.295
            tyre_lip.outer_radius = 0.425
            tyre_lip.rings = 32
            tyre_lip.ring_segments = 12
            _part(van, tyre_lip, Vector3(side * 1.205, 0.53, z), rubber, Vector3(0, 0, PI / 2.0))
            # Molded wheel-arch trim follows the tyre contour on the body side.
            var arch_trim := TorusMesh.new()
            arch_trim.inner_radius = 0.475
            arch_trim.outer_radius = 0.515
            arch_trim.rings = 40
            arch_trim.ring_segments = 10
            _part(van, arch_trim, Vector3(side * 1.105, 0.53, z), rubber, Vector3(0, 0, PI / 2.0))
            var rim_face := CylinderMesh.new()
            rim_face.top_radius = 0.265
            rim_face.bottom_radius = 0.265
            rim_face.height = 0.045
            rim_face.radial_segments = 32
            _part(van, rim_face, Vector3(side * 1.245, 0.53, z), chrome, Vector3(0, 0, PI / 2.0))
            var rim_ring := TorusMesh.new()
            rim_ring.inner_radius = 0.225
            rim_ring.outer_radius = 0.255
            rim_ring.rings = 32
            rim_ring.ring_segments = 10
            _part(van, rim_ring, Vector3(side * 1.273, 0.53, z), chrome, Vector3(0, 0, PI / 2.0))
            _cylinder(van, Vector3(side * 1.278, 0.53, z), 0.075, 0.025, rubber, 0.075).rotation.z = PI / 2.0
            for lug in range(6):
                var lug_angle := TAU * float(lug) / 6.0
                _sphere(van, Vector3(side * 1.294, 0.53 + cos(lug_angle) * 0.17, z + sin(lug_angle) * 0.17), 0.022, chrome)
    # Two fitted side livery panels replace the oversized cross-body blue
    # block. They sit above the wheel arches and follow the van's side planes.
    for side in [-1.0, 1.0]:
        var side_panel := BoxMesh.new()
        side_panel.size = Vector3(0.035, 0.22, 4.18)
        _part(van, side_panel, Vector3(side * 1.065, 1.43, 0.0), blue)
        # Functional-looking step rails and flexible wheel mud flaps ground the
        # van visually and break the uninterrupted lower body silhouette.
        var side_step := _rounded_box(van, Vector3(0.22, 0.12, 1.72), Vector3(side * 1.16, 0.43, -0.02), rubber, 0.035)
        for tread in range(7):
            var grip := BoxMesh.new()
            grip.size = Vector3(0.16, 0.018, 0.045)
            _part(van, grip, Vector3(side * 1.16, 0.50, -0.70 + float(tread) * 0.225), chrome)
        for wheel_z in [-1.48, 1.42]:
            var flap := _rounded_box(van, Vector3(0.045, 0.43, 0.34), Vector3(side * 1.08, 0.38, wheel_z + (0.28 if wheel_z > 0.0 else -0.28)), rubber, 0.025)
            var flap_edge := BoxMesh.new()
            flap_edge.size = Vector3(0.052, 0.035, 0.35)
            _part(van, flap_edge, Vector3(side * 1.105, 0.19, wheel_z + (0.28 if wheel_z > 0.0 else -0.28)), chrome)
    var logo := Label3D.new()
    logo.text = "FIBERNET"
    logo.font_size = 48
    logo.pixel_size = 0.006
    logo.position = Vector3(0, 1.3, -2.31)
    logo.rotation.y = PI
    logo.modulate = Color.WHITE
    van.add_child(logo)
    for side in [-1.0, 1.0]:
        var headlight := _mat(Color(0.95, 0.86, 0.58), 0.22)
        var headlamp_bezel := _mat(Color(0.12, 0.15, 0.17), 0.34, 0.48)
        _sphere(van, Vector3(side * 0.76, 1.0, -2.3), 0.19, headlamp_bezel, Vector3(1.0, 0.72, 0.32))
        _sphere(van, Vector3(side * 0.76, 1.0, -2.335), 0.135, headlight, Vector3(1.0, 0.68, 0.28))
        var indicator := _mat(Color(1.0, 0.48, 0.06), 0.28)
        _sphere(van, Vector3(side * 0.98, 0.92, -2.27), 0.065, indicator, Vector3(0.8, 0.55, 0.3))
        _sphere(van, Vector3(side * 0.78, 0.66, -2.34), 0.075, headlight, Vector3(1.0, 0.72, 0.3))
    # A recessed lower front valance breaks up the tall flat nose.
    _rounded_box(van, Vector3(1.38, 0.24, 0.055), Vector3(0, 0.72, -2.365), rubber, 0.035)
    var hood_edge := BoxMesh.new()
    hood_edge.size = Vector3(1.78, 0.025, 0.025)
    _part(van, hood_edge, Vector3(0, 1.49, -2.385), chrome)
    # Open roof rack: retain the roof silhouette and expose the ladder
    # instead of burying it in a solid blue block.
    for side in [-1.0, 1.0]:
        var rack_mount := _rounded_box(van, Vector3(0.10, 0.12, 0.16), Vector3(side * 0.48, 2.73, 0.12), rubber, 0.035)
        var rack_longitudinal := _cylinder(van, Vector3(side * 0.48, 2.91, 0.15), 0.032, 2.08, chrome, 0.032)
        rack_longitudinal.rotation.x = PI / 2.0
    for crossbar_z in [-0.78, 1.08]:
        var rack_crossbar := CylinderMesh.new()
        rack_crossbar.top_radius = 0.035
        rack_crossbar.bottom_radius = 0.035
        rack_crossbar.height = 1.08
        rack_crossbar.radial_segments = 16
        _part(van, rack_crossbar, Vector3(0, 2.91, crossbar_z), chrome, Vector3(0, 0, PI / 2.0))
    # Front and rear bumpers, door seams, handles, mirrors and rear lighting.
    var bumper := BoxMesh.new()
    bumper.size = Vector3(2.22, 0.18, 0.16)
    _part(van, bumper, Vector3(0, 0.56, -2.31), chrome)
    _part(van, bumper, Vector3(0, 0.56, 2.31), chrome)
    var grille := BoxMesh.new()
    grille.size = Vector3(0.82, 0.23, 0.035)
    _part(van, grille, Vector3(0, 0.98, -2.34), rubber)
    # Layered grille slats, badge and windscreen wipers add recognisable
    # automotive details without changing the van's footprint or placement.
    for slat in range(5):
        var grille_slat := BoxMesh.new()
        grille_slat.size = Vector3(0.72, 0.018, 0.018)
        _part(van, grille_slat, Vector3(0, 0.91 + float(slat) * 0.035, -2.365), chrome)
    var front_badge := _sphere(van, Vector3(0, 1.0, -2.39), 0.075, chrome, Vector3(1.0, 0.72, 0.22))
    var wiper_mat := _mat(Color(0.035, 0.045, 0.05), 0.52, 0.28)
    for side in [-1.0, 1.0]:
        var wiper := CylinderMesh.new()
        wiper.top_radius = 0.018
        wiper.bottom_radius = 0.018
        wiper.height = 0.72
        _part(van, wiper, Vector3(side * 0.39, 1.76, -1.925), wiper_mat, Vector3(0, 0, side * 0.16))
    for side in [-1.0, 1.0]:
        var mirror_arm := CylinderMesh.new()
        mirror_arm.top_radius = 0.035
        mirror_arm.bottom_radius = 0.035
        mirror_arm.height = 0.42
        _part(van, mirror_arm, Vector3(side * 1.12, 2.05, -1.62), chrome, Vector3(0, 0, side * 0.55))
        var mirror := BoxMesh.new()
        mirror.size = Vector3(0.12, 0.22, 0.28)
        _part(van, mirror, Vector3(side * 1.24, 2.12, -1.66), glass)
        var door_seam := BoxMesh.new()
        door_seam.size = Vector3(0.018, 0.78, 1.35)
        _part(van, door_seam, Vector3(side * 1.09, 1.48, -1.08), chrome)
        # Separate cargo sliding-door outline and recessed lower body trim.
        var cargo_seam := BoxMesh.new()
        cargo_seam.size = Vector3(0.018, 1.18, 2.05)
        _part(van, cargo_seam, Vector3(side * 1.087, 1.28, 0.72), _mat(Color(0.53, 0.58, 0.60), 0.62, 0.18))
        var rocker := BoxMesh.new()
        rocker.size = Vector3(0.075, 0.16, 2.75)
        _part(van, rocker, Vector3(side * 1.075, 0.69, 0.0), blue)
        var sliding_handle := BoxMesh.new()
        sliding_handle.size = Vector3(0.045, 0.055, 0.24)
        _part(van, sliding_handle, Vector3(side * 1.105, 1.66, 0.12), chrome)
        var handle := BoxMesh.new()
        handle.size = Vector3(0.045, 0.055, 0.22)
        _part(van, handle, Vector3(side * 1.11, 1.66, -0.75), chrome)
        var rear_housing := _mat(Color(0.12, 0.14, 0.15), 0.38, 0.34)
        _rounded_box(van, Vector3(0.16, 0.50, 0.09), Vector3(side * 0.88, 1.18, 2.34), rear_housing, 0.025)
        var rear_light := BoxMesh.new()
        rear_light.size = Vector3(0.12, 0.42, 0.075)
        _part(van, rear_light, Vector3(side * 0.88, 1.18, 2.395), _mat(Color(0.72, 0.055, 0.035), 0.24))
        var rear_indicator := BoxMesh.new()
        rear_indicator.size = Vector3(0.12, 0.09, 0.078)
        _part(van, rear_indicator, Vector3(side * 0.88, 1.0, 2.395), _mat(Color(1.0, 0.42, 0.035), 0.28))
    # Twin rear-door split, recessed handles and registration plate.
    var rear_split := BoxMesh.new()
    rear_split.size = Vector3(0.018, 1.25, 0.025)
    _part(van, rear_split, Vector3(0, 1.28, 2.302), chrome)
    for side in [-1.0, 1.0]:
        _rounded_box(van, Vector3(0.12, 0.22, 0.035), Vector3(side * 0.18, 1.52, 2.325), rubber, 0.018)
    var rear_plate := BoxMesh.new()
    rear_plate.size = Vector3(0.52, 0.16, 0.025)
    _part(van, rear_plate, Vector3(0, 0.78, 2.325), _mat(Color(0.88, 0.90, 0.86), 0.48))
    # Ladder secured to the roof rack, with visible rungs.
    for side in [-1.0, 1.0]:
        var rack_rail := _cylinder(van, Vector3(side * 0.42, 3.12, 0.2), 0.035, 2.0, chrome, 0.035)
        # Roof rails run lengthwise, parallel to the van body, not vertically.
        rack_rail.rotation.x = PI / 2.0
        for clamp_z in [-0.62, 0.18, 0.98]:
            _rounded_box(van, Vector3(0.13, 0.09, 0.13), Vector3(side * 0.42, 2.99, clamp_z), rubber, 0.025)
    for rung in range(7):
        _cylinder(van, Vector3(0, 3.12, -0.72 + float(rung) * 0.31), 0.028, 0.88, chrome, 0.028).rotation.z = PI / 2.0
    var side_brand := Label3D.new()
    side_brand.text = "FIBERNET  •  SERWIS ŚWIATŁOWODÓW"
    side_brand.font_size = 24
    side_brand.pixel_size = 0.0038
    side_brand.position = Vector3(1.088, 1.43, 0.34)
    side_brand.rotation.y = PI / 2.0
    side_brand.modulate = Color.WHITE
    van.add_child(side_brand)
    # Clean two-tone service livery and small fleet identification on both sides.
    var livery := _mat(Color(0.025, 0.24, 0.56), 0.36, 0.12)
    var accent := _mat(Color(0.08, 0.68, 0.88), 0.32, 0.18)
    for side in [-1.0, 1.0]:
        var belt := BoxMesh.new()
        belt.size = Vector3(0.022, 0.055, 2.65)
        _part(van, belt, Vector3(side * 1.092, 1.78, 0.35), livery)
        var accent_belt := BoxMesh.new()
        accent_belt.size = Vector3(0.024, 0.022, 2.35)
        _part(van, accent_belt, Vector3(side * 1.094, 1.70, 0.35), accent)
        var fleet_id := Label3D.new()
        fleet_id.text = "FTTH  •  014"
        fleet_id.font_size = 18
        fleet_id.pixel_size = 0.003
        fleet_id.position = Vector3(side * 1.105, 0.98, 1.08)
        fleet_id.rotation.y = PI / 2.0
        fleet_id.modulate = Color(0.08, 0.20, 0.29)
        van.add_child(fleet_id)

func _detail_box(label: String, at: Vector3, size: Vector3, surface: Variant, parent: Node3D) -> MeshInstance3D:
    # Accept either a Color for a small coated fitting or an existing Material
    # for parts that share a carefully tuned optical/equipment finish.
    var mesh := BoxMesh.new()
    mesh.size = size
    var material: Material
    if surface is Material:
        material = surface
    else:
        material = _mat(surface as Color, 0.58, 0.16)
    var node := _part(parent, mesh, at, material)
    node.name = label.replace(" ", "_")
    return node
