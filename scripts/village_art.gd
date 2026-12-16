extends Node3D
## Visual pass for Fiber Empire's Polish village.
## Adds organic silhouettes, street furniture, cable spans and a detailed service van
## without changing mission coordinates, save data or gameplay logic.

func build_world() -> void:
    _materials_and_landscape()
    _trees_and_gardens()
    _street_furniture()
    _bus_stop(Vector3(-5.05, 0.0, 27.0))
    _telecom_details()
    _telecom_cabinets()
    _service_van(Vector3(-4.3, 0.0, 5.0))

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
    var verge := _mat(Color(0.38, 0.46, 0.29))
    for side in [-1.0, 1.0]:
        var strip := BoxMesh.new()
        strip.size = Vector3(3.0, 0.12, 92.0)
        _part(self, strip, Vector3(side * 8.0, -0.02, -1.0), verge)
        for i in range(18):
            var z := -45.0 + float(i) * 5.2
            var patch := SphereMesh.new()
            patch.radius = 0.7
            patch.height = 0.12
            var p := _part(self, patch, Vector3(side * (7.4 + sin(float(i) * 1.7) * 0.55), 0.04, z), grass)
            p.scale = Vector3(1.7, 0.7, 2.3)

func _trees_and_gardens() -> void:
    var bark := _mat(Color(0.25, 0.15, 0.09))
    var leaf_a := _mat(Color(0.13, 0.29, 0.15))
    var leaf_b := _mat(Color(0.22, 0.38, 0.18))
    var leaf_c := _mat(Color(0.32, 0.43, 0.20))
    var stone := _mat(Color(0.48, 0.49, 0.44))
    for i in range(17):
        var z := -42.0 + float(i) * 5.1
        for side in [-1.0, 1.0]:
            var x: float = float(side) * (13.5 + float(i % 3) * 1.3)
            var tree := Node3D.new()
            tree.name = "MatureGardenTree_%02d_%d" % [i, int(side)]
            tree.position = Vector3(x, 0, z + float(int(side)) * 1.4)
            add_child(tree)
            _cylinder(tree, Vector3(0, 1.65, 0), 0.24, 3.3, bark, 0.15)
            _cylinder(tree, Vector3(0.0, 2.8, 0.0), 0.09, 1.8, bark, 0.035)
            _cylinder(tree, Vector3(-0.55, 2.45, 0.0), 0.075, 1.3, bark, 0.025).rotation.z = -0.72
            _cylinder(tree, Vector3(0.55, 2.55, 0.0), 0.075, 1.4, bark, 0.025).rotation.z = 0.68
            _sphere(tree, Vector3(0, 4.0, 0), 1.65, leaf_a, Vector3(1.0, 1.12, 0.95))
            _sphere(tree, Vector3(-0.85, 3.75, 0.12), 1.05, leaf_b, Vector3(1.0, 1.1, 0.95))
            _sphere(tree, Vector3(0.85, 3.8, -0.1), 1.12, leaf_c, Vector3(1.0, 1.0, 0.92))
            _sphere(tree, Vector3(0.0, 4.8, 0.1), 0.92, leaf_b, Vector3(1.0, 1.1, 0.95))
            for rock in range(3):
                _sphere(tree, Vector3(-0.38 + float(rock) * 0.38, 0.12, 0.45), 0.22, stone, Vector3(1.5, 0.5, 1.0))
    var hedge_mat := _mat(Color(0.12, 0.27, 0.13))
    for side in [-1.0, 1.0]:
        for row in range(5):
            var hedge := Node3D.new()
            hedge.position = Vector3(side * 10.1, 0, -30.0 + float(row) * 15.0)
            add_child(hedge)
            for k in range(7):
                _sphere(hedge, Vector3(0, 0.72, float(k) * 0.8), 0.56, hedge_mat, Vector3(1.0, 0.82, 1.0))

func _street_furniture() -> void:
    var pole_mat := _mat(Color(0.12, 0.15, 0.17), 0.38, 0.7)
    var lamp_mat := _mat(Color(0.88, 0.91, 0.83), 0.22, 0.15)
    var curb_mat := _mat(Color(0.55, 0.56, 0.53))
    for i in range(9):
        var z := -38.0 + float(i) * 9.5
        for side in [-1.0, 1.0]:
            var x: float = float(side) * 6.4
            _cylinder(self, Vector3(x, 3.0, z), 0.075, 6.0, pole_mat, 0.055)
            var arm := CylinderMesh.new()
            arm.top_radius = 0.045
            arm.bottom_radius = 0.045
            arm.height = 1.35
            _part(self, arm, Vector3(x - side * 0.45, 5.75, z), pole_mat, Vector3(0, 0, PI / 2.0))
            _sphere(self, Vector3(x - side * 0.95, 5.72, z), 0.19, lamp_mat, Vector3(1.4, 0.45, 0.7))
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

func _cable_span(a: Vector3, b: Vector3, sag: float, material: Material) -> void:
    # Build a real round cable from short aligned cylinder sections; this keeps
    # the silhouette cylindrical from every camera angle, unlike a flat ribbon.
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
            add_child(piece)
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
    var body := BoxMesh.new()
    body.size = Vector3(2.15, 1.55, 4.55)
    _part(van, body, Vector3(0, 1.05, 0), white)
    var hood := BoxMesh.new()
    hood.size = Vector3(2.05, 0.52, 1.12)
    _part(van, hood, Vector3(0, 1.22, -1.82), white)
    var cab := BoxMesh.new()
    cab.size = Vector3(1.98, 1.35, 1.55)
    _part(van, cab, Vector3(0, 2.0, -1.1), white)
    var windscreen := BoxMesh.new()
    windscreen.size = Vector3(1.72, 0.78, 0.035)
    _part(van, windscreen, Vector3(0, 2.08, -1.89), glass, Vector3(-0.12, 0, 0))
    for side in [-1.0, 1.0]:
        var side_window := BoxMesh.new()
        side_window.size = Vector3(0.035, 0.68, 0.78)
        _part(van, side_window, Vector3(side * 1.005, 2.08, -1.1), glass)
        var wheel := CylinderMesh.new()
        wheel.top_radius = 0.43
        wheel.bottom_radius = 0.43
        wheel.height = 0.25
        wheel.radial_segments = 24
        for z in [-1.48, 1.42]:
            _part(van, wheel, Vector3(side * 1.08, 0.53, z), rubber, Vector3(0, 0, PI / 2.0))
            _cylinder(van, Vector3(side * 1.22, 0.53, z), 0.22, 0.035, chrome, 0.22).rotation.z = PI / 2.0
    var stripe := BoxMesh.new()
    stripe.size = Vector3(2.17, 0.34, 4.58)
    _part(van, stripe, Vector3(0, 1.1, 0), blue)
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
        _sphere(van, Vector3(side * 0.76, 1.0, -2.3), 0.15, headlight, Vector3(1.0, 0.65, 0.28))
    var rack := BoxMesh.new()
    rack.size = Vector3(1.25, 0.13, 2.25)
    _part(van, rack, Vector3(0, 2.85, 0.15), blue)
    for i in range(3):
        _cylinder(van, Vector3(-0.42 + float(i) * 0.42, 3.0, 0.15), 0.055, 0.16, chrome)
    # Front and rear bumpers, door seams, handles, mirrors and rear lighting.
    var bumper := BoxMesh.new()
    bumper.size = Vector3(2.22, 0.18, 0.16)
    _part(van, bumper, Vector3(0, 0.56, -2.31), chrome)
    _part(van, bumper, Vector3(0, 0.56, 2.31), chrome)
    var grille := BoxMesh.new()
    grille.size = Vector3(0.82, 0.23, 0.035)
    _part(van, grille, Vector3(0, 0.98, -2.34), rubber)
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
        var handle := BoxMesh.new()
        handle.size = Vector3(0.045, 0.055, 0.22)
        _part(van, handle, Vector3(side * 1.11, 1.66, -0.75), chrome)
        var rear_light := BoxMesh.new()
        rear_light.size = Vector3(0.12, 0.42, 0.075)
        _part(van, rear_light, Vector3(side * 0.88, 1.15, 2.34), _mat(Color(0.72, 0.055, 0.035), 0.24))
    var roof_bar := BoxMesh.new()
    roof_bar.size = Vector3(1.48, 0.075, 0.075)
    for z in [-0.78, 1.08]:
        _part(van, roof_bar, Vector3(0, 2.91, z), chrome)
    # Ladder secured to the roof rack, with visible rungs.
    for side in [-1.0, 1.0]:
        _cylinder(van, Vector3(side * 0.42, 3.12, 0.2), 0.035, 2.0, chrome, 0.035)
    for rung in range(7):
        _cylinder(van, Vector3(0, 3.12, -0.72 + float(rung) * 0.31), 0.028, 0.88, chrome, 0.028).rotation.z = PI / 2.0
    var side_brand := Label3D.new()
    side_brand.text = "FIBERNET  •  SERWIS ŚWIATŁOWODÓW"
    side_brand.font_size = 24
    side_brand.pixel_size = 0.0038
    side_brand.position = Vector3(1.105, 1.26, 0.34)
    side_brand.rotation.y = PI / 2.0
    side_brand.modulate = Color.WHITE
    van.add_child(side_brand)
