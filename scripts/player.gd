extends CharacterBody3D
class_name FiberPlayer

@export var walk_speed := 4.2
@export var sprint_speed := 7.0
@export var acceleration := 18.0
@export var gravity := 18.0
var sprinting := false
var climbing := false
var on_pole_top := false
var climb_top := 6.6
var joystick := Vector2.ZERO
var camera_yaw := 0.0
var camera_pitch := -0.22
var touch_look_id := -1
var last_interaction := "Podejdź do miejsca pracy."

@onready var pivot: Node3D = $CameraPivot

func _ready() -> void:
    Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
    _build_character()

var visual_root: Node3D
var left_arm_pivot: Node3D
var right_arm_pivot: Node3D
var left_leg_pivot: Node3D
var right_leg_pivot: Node3D
var gait_phase := 0.0
var work_animation_time := 0.0
var work_animation_kind := ""
var handheld_tester: Node3D
var handheld_cleaver: Node3D

func _material(color: Color, roughness_value: float = 0.72, metallic_value: float = 0.0) -> StandardMaterial3D:
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = roughness_value
    mat.metallic = metallic_value
    return mat

func _mesh_part(parent: Node3D, mesh: Mesh, position: Vector3, material: Material, rotation: Vector3 = Vector3.ZERO) -> MeshInstance3D:
    var part := MeshInstance3D.new()
    part.mesh = mesh
    part.position = position
    part.rotation = rotation
    part.material_override = material
    parent.add_child(part)
    return part

func _build_character() -> void:
    visual_root = Node3D.new()
    visual_root.name = "TechnicianVisual"
    add_child(visual_root)

    var navy := _material(Color(0.035, 0.09, 0.16), 0.82)
    var navy_light := _material(Color(0.075, 0.16, 0.24), 0.78)
    var orange := _material(Color(0.96, 0.29, 0.035), 0.68)
    var reflective := _material(Color(0.88, 0.91, 0.78), 0.34, 0.15)
    var skin := _material(Color(0.68, 0.43, 0.29), 0.78)
    var helmet_mat := _material(Color(0.98, 0.72, 0.055), 0.3)
    var rubber := _material(Color(0.025, 0.032, 0.04), 0.94)
    var metal := _material(Color(0.52, 0.59, 0.64), 0.28, 0.82)
    var glass := _material(Color(0.035, 0.13, 0.19), 0.16, 0.22)

    var torso := CapsuleMesh.new()
    torso.radius = 0.34
    torso.height = 0.94
    torso.radial_segments = 20
    torso.rings = 8
    _mesh_part(visual_root, torso, Vector3(0, 1.34, 0), navy)

    var jacket_front := BoxMesh.new()
    jacket_front.size = Vector3(0.58, 0.7, 0.08)
    _mesh_part(visual_root, jacket_front, Vector3(0, 1.38, -0.29), navy_light)

    var vest_front := BoxMesh.new()
    vest_front.size = Vector3(0.66, 0.68, 0.075)
    _mesh_part(visual_root, vest_front, Vector3(0, 1.38, -0.335), orange)
    for side in [-1.0, 1.0]:
        var strip := BoxMesh.new()
        strip.size = Vector3(0.075, 0.68, 0.018)
        _mesh_part(visual_root, strip, Vector3(side * 0.2, 1.38, -0.379), reflective)
        var pocket := BoxMesh.new()
        pocket.size = Vector3(0.19, 0.18, 0.055)
        _mesh_part(visual_root, pocket, Vector3(side * 0.19, 1.13, -0.38), navy)
    var waist := CylinderMesh.new()
    waist.top_radius = 0.29
    waist.bottom_radius = 0.31
    waist.height = 0.16
    _mesh_part(visual_root, waist, Vector3(0, 0.91, 0), rubber)
    var buckle := BoxMesh.new()
    buckle.size = Vector3(0.13, 0.09, 0.035)
    _mesh_part(visual_root, buckle, Vector3(0, 0.92, -0.32), metal)

    var neck := CylinderMesh.new()
    neck.top_radius = 0.105
    neck.bottom_radius = 0.12
    neck.height = 0.18
    _mesh_part(visual_root, neck, Vector3(0, 1.91, 0), skin)

    var head := SphereMesh.new()
    head.radius = 0.215
    head.height = 0.43
    head.radial_segments = 24
    head.rings = 12
    _mesh_part(visual_root, head, Vector3(0, 2.12, -0.015), skin)

    var nose := SphereMesh.new()
    nose.radius = 0.055
    nose.height = 0.09
    _mesh_part(visual_root, nose, Vector3(0, 2.105, -0.218), skin)
    for side in [-1.0, 1.0]:
        var ear := SphereMesh.new()
        ear.radius = 0.055
        ear.height = 0.11
        _mesh_part(visual_root, ear, Vector3(side * 0.205, 2.12, -0.005), skin)
        var eye := SphereMesh.new()
        eye.radius = 0.025
        eye.height = 0.035
        _mesh_part(visual_root, eye, Vector3(side * 0.078, 2.17, -0.198), glass)
    var helmet_shell := SphereMesh.new()
    helmet_shell.radius = 0.255
    helmet_shell.height = 0.23
    _mesh_part(visual_root, helmet_shell, Vector3(0, 2.32, 0), helmet_mat)
    var helmet_brim := CylinderMesh.new()
    helmet_brim.top_radius = 0.27
    helmet_brim.bottom_radius = 0.27
    helmet_brim.height = 0.035
    _mesh_part(visual_root, helmet_brim, Vector3(0, 2.285, -0.015), helmet_mat)

    left_arm_pivot = Node3D.new()
    left_arm_pivot.position = Vector3(-0.39, 1.69, 0)
    visual_root.add_child(left_arm_pivot)
    right_arm_pivot = Node3D.new()
    right_arm_pivot.position = Vector3(0.39, 1.69, 0)
    visual_root.add_child(right_arm_pivot)
    for arm_data in [[left_arm_pivot, -1.0], [right_arm_pivot, 1.0]]:
        var pivot: Node3D = arm_data[0]
        var sleeve := CapsuleMesh.new()
        sleeve.radius = 0.145
        sleeve.height = 0.62
        sleeve.radial_segments = 16
        _mesh_part(pivot, sleeve, Vector3(0, -0.34, 0), orange)
        var cuff := CylinderMesh.new()
        cuff.top_radius = 0.12
        cuff.bottom_radius = 0.13
        cuff.height = 0.11
        _mesh_part(pivot, cuff, Vector3(0, -0.65, 0), navy)
        var forearm := CapsuleMesh.new()
        forearm.radius = 0.105
        forearm.height = 0.34
        _mesh_part(pivot, forearm, Vector3(0, -0.82, 0), navy_light)
        var glove := SphereMesh.new()
        glove.radius = 0.115
        glove.height = 0.19
        _mesh_part(pivot, glove, Vector3(0, -1.03, -0.015), rubber)

    handheld_tester = Node3D.new()
    handheld_tester.name = "HandheldOpticalPowerMeter"
    right_arm_pivot.add_child(handheld_tester)
    var tester_body := BoxMesh.new()
    tester_body.size = Vector3(0.22, 0.34, 0.105)
    _mesh_part(handheld_tester, tester_body, Vector3(0, -1.04, -0.12), navy)
    var tester_screen := BoxMesh.new()
    tester_screen.size = Vector3(0.17, 0.12, 0.012)
    _mesh_part(handheld_tester, tester_screen, Vector3(0, -0.99, -0.179), glass)
    var tester_display := BoxMesh.new()
    tester_display.size = Vector3(0.13, 0.075, 0.006)
    _mesh_part(handheld_tester, tester_display, Vector3(0, -0.99, -0.188), _material(Color(0.12, 0.72, 0.68), 0.25))
    for button_index in range(3):
        var tester_button := SphereMesh.new()
        tester_button.radius = 0.018
        tester_button.height = 0.012
        _mesh_part(handheld_tester, tester_button, Vector3(-0.055 + float(button_index) * 0.055, -1.12, -0.18), orange)
    var tester_connector := CylinderMesh.new()
    tester_connector.top_radius = 0.027
    tester_connector.bottom_radius = 0.027
    tester_connector.height = 0.07
    _mesh_part(handheld_tester, tester_connector, Vector3(0, -1.23, -0.12), metal, Vector3(PI / 2.0, 0, 0))
    handheld_tester.visible = false

    handheld_cleaver = Node3D.new()
    handheld_cleaver.name = "FiberCleaverTool"
    right_arm_pivot.add_child(handheld_cleaver)
    var cleaver_base := BoxMesh.new()
    cleaver_base.size = Vector3(0.23, 0.1, 0.16)
    _mesh_part(handheld_cleaver, cleaver_base, Vector3(0, -1.02, -0.13), navy_light)
    var cleaver_lid := BoxMesh.new()
    cleaver_lid.size = Vector3(0.18, 0.035, 0.12)
    _mesh_part(handheld_cleaver, cleaver_lid, Vector3(0, -0.955, -0.13), metal)
    var cleaver_handle := BoxMesh.new()
    cleaver_handle.size = Vector3(0.055, 0.18, 0.06)
    _mesh_part(handheld_cleaver, cleaver_handle, Vector3(0.075, -1.14, -0.13), orange)
    handheld_cleaver.visible = false

    left_leg_pivot = Node3D.new()
    left_leg_pivot.position = Vector3(-0.19, 0.91, 0)
    visual_root.add_child(left_leg_pivot)
    right_leg_pivot = Node3D.new()
    right_leg_pivot.position = Vector3(0.19, 0.91, 0)
    visual_root.add_child(right_leg_pivot)
    for leg_pivot in [left_leg_pivot, right_leg_pivot]:
        var trousers := CapsuleMesh.new()
        trousers.radius = 0.145
        trousers.height = 0.72
        trousers.radial_segments = 16
        _mesh_part(leg_pivot, trousers, Vector3(0, -0.38, 0), navy)
        var knee_pad := BoxMesh.new()
        knee_pad.size = Vector3(0.22, 0.18, 0.1)
        _mesh_part(leg_pivot, knee_pad, Vector3(0, -0.43, -0.12), navy_light)
        var boot := BoxMesh.new()
        boot.size = Vector3(0.28, 0.17, 0.42)
        _mesh_part(leg_pivot, boot, Vector3(0, -0.82, -0.075), rubber)
        var sole := BoxMesh.new()
        sole.size = Vector3(0.29, 0.045, 0.43)
        _mesh_part(leg_pivot, sole, Vector3(0, -0.89, -0.075), metal)

    var radio := BoxMesh.new()
    radio.size = Vector3(0.12, 0.2, 0.08)
    _mesh_part(visual_root, radio, Vector3(0.28, 1.55, 0.18), rubber)
    var radio_antenna := CylinderMesh.new()
    radio_antenna.top_radius = 0.012
    radio_antenna.bottom_radius = 0.012
    radio_antenna.height = 0.16
    _mesh_part(visual_root, radio_antenna, Vector3(0.28, 1.73, 0.18), metal)
    # Field technician harness and padded service backpack.
    var backpack := CapsuleMesh.new()
    backpack.radius = 0.205
    backpack.height = 0.72
    backpack.radial_segments = 20
    _mesh_part(visual_root, backpack, Vector3(0, 1.42, 0.36), navy_light)
    var pack_front := BoxMesh.new()
    pack_front.size = Vector3(0.38, 0.27, 0.12)
    _mesh_part(visual_root, pack_front, Vector3(0, 1.28, 0.51), navy)
    for side in [-1.0, 1.0]:
        var strap := CapsuleMesh.new()
        strap.radius = 0.065
        strap.height = 0.72
        _mesh_part(visual_root, strap, Vector3(side * 0.245, 1.45, 0.015), orange, Vector3(0, 0, side * -0.10))
        var pack_pocket := CapsuleMesh.new()
        pack_pocket.radius = 0.09
        pack_pocket.height = 0.32
        _mesh_part(visual_root, pack_pocket, Vector3(side * 0.16, 1.38, 0.49), navy_light)
        var belt_pouch := BoxMesh.new()
        belt_pouch.size = Vector3(0.2, 0.23, 0.13)
        _mesh_part(visual_root, belt_pouch, Vector3(side * 0.34, 0.91, -0.015), navy_light)
        var pouch_lid := BoxMesh.new()
        pouch_lid.size = Vector3(0.205, 0.055, 0.145)
        _mesh_part(visual_root, pouch_lid, Vector3(side * 0.34, 1.025, -0.02), orange)
    var chest_radio_clip := BoxMesh.new()
    chest_radio_clip.size = Vector3(0.12, 0.055, 0.035)
    _mesh_part(visual_root, chest_radio_clip, Vector3(0.28, 1.68, -0.30), metal)
    var shoulder_patch := BoxMesh.new()
    shoulder_patch.size = Vector3(0.2, 0.16, 0.035)
    _mesh_part(left_arm_pivot, shoulder_patch, Vector3(0, -0.19, -0.12), navy)
    var patch_mark := BoxMesh.new()
    patch_mark.size = Vector3(0.11, 0.035, 0.012)
    _mesh_part(left_arm_pivot, patch_mark, Vector3(0, -0.19, -0.142), reflective)
    # Reinforced work trousers, visible seams and high-ankle safety boots.
    for leg_pivot in [left_leg_pivot, right_leg_pivot]:
        var outer_seam := BoxMesh.new()
        outer_seam.size = Vector3(0.025, 0.58, 0.025)
        _mesh_part(leg_pivot, outer_seam, Vector3(0.135, -0.38, -0.105), navy_light)
        var boot_cuff := CylinderMesh.new()
        boot_cuff.top_radius = 0.15
        boot_cuff.bottom_radius = 0.16
        boot_cuff.height = 0.12
        _mesh_part(leg_pivot, boot_cuff, Vector3(0, -0.72, -0.01), navy_light)
    # High-visibility workwear details: reflective sleeve/leg bands, seams and reinforced panels.
    for arm_pivot in [left_arm_pivot, right_arm_pivot]:
        var upper_reflector := TorusMesh.new()
        upper_reflector.inner_radius = 0.112
        upper_reflector.outer_radius = 0.145
        upper_reflector.rings = 8
        upper_reflector.ring_segments = 18
        _mesh_part(arm_pivot, upper_reflector, Vector3(0, -0.48, 0), reflective)
        var lower_reflector := TorusMesh.new()
        lower_reflector.inner_radius = 0.088
        lower_reflector.outer_radius = 0.112
        lower_reflector.rings = 8
        lower_reflector.ring_segments = 18
        _mesh_part(arm_pivot, lower_reflector, Vector3(0, -0.91, 0), reflective)
        var sleeve_seam := BoxMesh.new()
        sleeve_seam.size = Vector3(0.018, 0.38, 0.018)
        _mesh_part(arm_pivot, sleeve_seam, Vector3(0.125, -0.34, -0.045), navy_light)
        var glove_cuff := CylinderMesh.new()
        glove_cuff.top_radius = 0.112
        glove_cuff.bottom_radius = 0.112
        glove_cuff.height = 0.055
        _mesh_part(arm_pivot, glove_cuff, Vector3(0, -0.965, 0), orange)
    for leg_pivot in [left_leg_pivot, right_leg_pivot]:
        var thigh_reflector := TorusMesh.new()
        thigh_reflector.inner_radius = 0.118
        thigh_reflector.outer_radius = 0.15
        thigh_reflector.rings = 8
        thigh_reflector.ring_segments = 18
        _mesh_part(leg_pivot, thigh_reflector, Vector3(0, -0.22, 0), reflective)
        var calf_reflector := TorusMesh.new()
        calf_reflector.inner_radius = 0.12
        calf_reflector.outer_radius = 0.15
        calf_reflector.rings = 8
        calf_reflector.ring_segments = 18
        _mesh_part(leg_pivot, calf_reflector, Vector3(0, -0.58, 0), reflective)
        var boot_toe := SphereMesh.new()
        boot_toe.radius = 0.14
        boot_toe.height = 0.16
        _mesh_part(leg_pivot, boot_toe, Vector3(0, -0.81, -0.24), metal, Vector3(0, 0, 0))
        var boot_heel := BoxMesh.new()
        boot_heel.size = Vector3(0.25, 0.11, 0.12)
        _mesh_part(leg_pivot, boot_heel, Vector3(0, -0.83, 0.13), rubber)
    # Helmet hardware, chin strap and ear protection.
    for side in [-1.0, 1.0]:
        var ear_guard := SphereMesh.new()
        ear_guard.radius = 0.095
        ear_guard.height = 0.16
        _mesh_part(visual_root, ear_guard, Vector3(side * 0.245, 2.28, 0.015), navy_light)
        var guard_mount := CylinderMesh.new()
        guard_mount.top_radius = 0.025
        guard_mount.bottom_radius = 0.025
        guard_mount.height = 0.13
        _mesh_part(visual_root, guard_mount, Vector3(side * 0.23, 2.30, 0.015), metal, Vector3(0, 0, PI / 2.0))
    var chin_strap := CylinderMesh.new()
    chin_strap.top_radius = 0.012
    chin_strap.bottom_radius = 0.012
    chin_strap.height = 0.34
    _mesh_part(visual_root, chin_strap, Vector3(0, 2.08, 0.11), rubber, Vector3(PI / 2.0, 0, 0))
    var helmet_ridge := BoxMesh.new()
    helmet_ridge.size = Vector3(0.045, 0.035, 0.34)
    _mesh_part(visual_root, helmet_ridge, Vector3(0, 2.425, 0), reflective)
    # Back jacket panel and embroidered company identification.
    var back_panel := BoxMesh.new()
    back_panel.size = Vector3(0.54, 0.25, 0.035)
    _mesh_part(visual_root, back_panel, Vector3(0, 1.48, 0.315), orange)
    var back_wordmark := Label3D.new()
    back_wordmark.text = "FIBERNET"
    back_wordmark.font_size = 30
    back_wordmark.pixel_size = 0.0025
    back_wordmark.position = Vector3(0, 1.45, 0.34)
    back_wordmark.modulate = Color.WHITE
    visual_root.add_child(back_wordmark)
    var chest_zip := BoxMesh.new()
    chest_zip.size = Vector3(0.018, 0.48, 0.012)
    _mesh_part(visual_root, chest_zip, Vector3(0, 1.39, -0.382), metal)
    var vest_hem := BoxMesh.new()
    vest_hem.size = Vector3(0.62, 0.045, 0.025)
    _mesh_part(visual_root, vest_hem, Vector3(0, 1.045, -0.35), navy)

    var tool_bag := BoxMesh.new()
    tool_bag.size = Vector3(0.34, 0.34, 0.18)
    _mesh_part(visual_root, tool_bag, Vector3(0, 1.12, 0.31), navy_light)

func play_work_animation(kind: String) -> void:
    work_animation_kind = kind
    work_animation_time = 0.0
    if is_instance_valid(handheld_tester):
        handheld_tester.visible = kind == "repair"
    if is_instance_valid(handheld_cleaver):
        handheld_cleaver.visible = kind == "fiber_splice"

func _animate_character(delta: float) -> void:
    var horizontal_speed := Vector2(velocity.x, velocity.z).length()
    if work_animation_time < 2.25 and work_animation_kind != "":
        work_animation_time += delta
        var phase := clampf(work_animation_time / 2.25, 0.0, 1.0)
        var pulse := sin(phase * PI * 6.0)
        var left_target := -0.92
        var right_target := -1.12
        var left_roll := 0.12
        var right_roll := -0.12
        if work_animation_kind == "fiber_splice":
            left_target = -1.28 + pulse * 0.09
            right_target = -1.34 - pulse * 0.12
            left_roll = 0.24
            right_roll = -0.24
        elif work_animation_kind == "repair":
            left_target = -0.72 + sin(phase * PI * 2.0) * 0.08
            right_target = -1.42 + pulse * 0.07
            left_roll = 0.08
            right_roll = -0.08
        elif work_animation_kind == "mission":
            left_target = -1.0 + pulse * 0.06
            right_target = -0.96 - pulse * 0.08
        left_arm_pivot.rotation.x = lerpf(left_arm_pivot.rotation.x, left_target, delta * 10.0)
        right_arm_pivot.rotation.x = lerpf(right_arm_pivot.rotation.x, right_target, delta * 10.0)
        left_arm_pivot.rotation.z = lerpf(left_arm_pivot.rotation.z, left_roll, delta * 8.0)
        right_arm_pivot.rotation.z = lerpf(right_arm_pivot.rotation.z, right_roll, delta * 8.0)
        left_leg_pivot.rotation.x = lerpf(left_leg_pivot.rotation.x, -0.04, delta * 6.0)
        right_leg_pivot.rotation.x = lerpf(right_leg_pivot.rotation.x, 0.04, delta * 6.0)
        visual_root.position.y = sin(phase * PI) * 0.025
        if work_animation_time >= 2.25:
            work_animation_kind = ""
            if is_instance_valid(handheld_tester):
                handheld_tester.visible = false
            if is_instance_valid(handheld_cleaver):
                handheld_cleaver.visible = false
        return
    if climbing:
        gait_phase += delta * 7.0
        left_arm_pivot.rotation.x = -0.85 + sin(gait_phase) * 0.22
        right_arm_pivot.rotation.x = -0.85 - sin(gait_phase) * 0.22
        left_leg_pivot.rotation.x = sin(gait_phase) * 0.38
        right_leg_pivot.rotation.x = -sin(gait_phase) * 0.38
    elif horizontal_speed > 0.18:
        gait_phase += delta * (10.0 if sprinting else 7.0)
        var swing := sin(gait_phase) * (0.78 if sprinting else 0.48)
        left_leg_pivot.rotation.x = swing
        right_leg_pivot.rotation.x = -swing
        left_arm_pivot.rotation.x = -swing * 0.72
        right_arm_pivot.rotation.x = swing * 0.72
        visual_root.position.y = absf(sin(gait_phase * 2.0)) * (0.07 if sprinting else 0.035)
    else:
        left_leg_pivot.rotation.x = move_toward(left_leg_pivot.rotation.x, 0.0, delta * 5.0)
        right_leg_pivot.rotation.x = move_toward(right_leg_pivot.rotation.x, 0.0, delta * 5.0)
        left_arm_pivot.rotation.x = move_toward(left_arm_pivot.rotation.x, 0.0, delta * 5.0)
        right_arm_pivot.rotation.x = move_toward(right_arm_pivot.rotation.x, 0.0, delta * 5.0)
        visual_root.position.y = move_toward(visual_root.position.y, 0.0, delta * 0.3)

func _physics_process(delta: float) -> void:
    if on_pole_top:
        velocity = Vector3.ZERO
        _animate_character(delta)
        return
    if climbing:
        velocity = Vector3.ZERO
        velocity.y = 1.35
        move_and_slide()
        if global_position.y >= climb_top:
            global_position.y = climb_top
            velocity = Vector3.ZERO
            climbing = false
            on_pole_top = true
        _animate_character(delta)
        return
    var input_vector := Vector2(
        float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)),
        float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)) - float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP))
    )
    if joystick.length() > 0.12:
        input_vector = joystick
    input_vector = input_vector.limit_length()
    # Movement is camera-relative, not player-relative. Using the character's
    # rotating basis here makes the desired direction rotate with the character,
    # causing strafing inputs to spiral and the player to spin in place.
    var forward := Vector3(-sin(camera_yaw), 0.0, -cos(camera_yaw))
    var right := Vector3(cos(camera_yaw), 0.0, -sin(camera_yaw))
    var direction := (right * input_vector.x + forward * -input_vector.y).normalized()
    var target_speed := sprint_speed if sprinting else walk_speed
    if direction.length() > 0.01:
        velocity.x = move_toward(velocity.x, direction.x * target_speed, acceleration * delta)
        velocity.z = move_toward(velocity.z, direction.z * target_speed, acceleration * delta)
        rotation.y = lerp_angle(rotation.y, atan2(-direction.x, -direction.z), 10.0 * delta)
    else:
        velocity.x = move_toward(velocity.x, 0.0, acceleration * delta)
        velocity.z = move_toward(velocity.z, 0.0, acceleration * delta)
    if not is_on_floor():
        velocity.y -= gravity * delta
    else:
        velocity.y = -0.2
    move_and_slide()

    # CameraPivot is a child of the character. Keep its local yaw relative to
    # the character so the world-space camera heading remains camera_yaw.
    # Applying camera_yaw directly here compounds player rotation every frame
    # and makes the view spin while the character tries to turn.
    pivot.rotation.y = wrapf(camera_yaw - rotation.y, -PI, PI)
    _animate_character(delta)

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        camera_yaw -= event.relative.x * 0.003
        camera_pitch = clamp(camera_pitch - event.relative.y * 0.002, -0.75, 0.18)
        pivot.rotation.y = wrapf(camera_yaw - rotation.y, -PI, PI)
        pivot.rotation.x = camera_pitch
    elif event is InputEventScreenTouch:
        if event.pressed and event.position.x > get_viewport().get_visible_rect().size.x * 0.42:
            touch_look_id = event.index
        elif not event.pressed and event.index == touch_look_id:
            touch_look_id = -1
    elif event is InputEventScreenDrag and event.index == touch_look_id:
        camera_yaw -= event.relative.x * 0.004
        camera_pitch = clamp(camera_pitch - event.relative.y * 0.003, -0.75, 0.18)
        pivot.rotation.y = camera_yaw
        pivot.rotation.x = camera_pitch

func set_move_stick(value: Vector2) -> void:
    joystick = value.limit_length()

func interact() -> String:
    last_interaction = "Zlecenie rozpoczęte: przygotuj trasę kabla światłowodowego."
    return last_interaction

func set_sprint(enabled: bool) -> void:
    sprinting = enabled

func begin_climb(pole_position: Vector3) -> void:
    global_position.x = pole_position.x
    global_position.z = pole_position.z
    global_position.y = 0.0
    climb_top = 6.6
    climbing = true
    on_pole_top = false
    velocity = Vector3.ZERO

func is_climbing() -> bool:
    return climbing or on_pole_top

func finish_climb() -> void:
    climbing = false
    on_pole_top = false
    global_position.y = 0.0
    velocity = Vector3.ZERO
