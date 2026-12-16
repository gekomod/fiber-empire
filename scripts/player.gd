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

var worker_model: Node3D
var worker_skeleton: Skeleton3D
var worker_bones: Dictionary = {}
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
    # Use the authored, rigged GLB technician model instead of the old
    # primitive mesh mannequin. The model contains a 49-joint armature.
    var model_path := "res://assets/models/characters/Worker.glb"
    if not ResourceLoader.exists(model_path):
        push_error("Missing technician model: " + model_path)
        return
    var packed := load(model_path) as PackedScene
    if packed == null:
        push_error("Could not import technician GLB: " + model_path)
        return
    worker_model = packed.instantiate() as Node3D
    if worker_model == null:
        push_error("Technician GLB root is not Node3D.")
        return
    worker_model.name = "TechnicianVisual"
    worker_model.position = Vector3.ZERO
    worker_model.scale = Vector3.ONE
    add_child(worker_model)

    var skeleton_nodes := worker_model.find_children("*", "Skeleton3D", true, false)
    if skeleton_nodes.is_empty():
        push_warning("Worker.glb has no Skeleton3D; displaying the model without procedural animation.")
        return
    worker_skeleton = skeleton_nodes[0] as Skeleton3D
    for bone_name in ["UpperArm.L", "LowerArm.L", "UpperArm.R", "LowerArm.R", "UpperLeg.L", "LowerLeg.L", "UpperLeg.R", "LowerLeg.R"]:
        var bone_index := worker_skeleton.find_bone(bone_name)
        if bone_index >= 0:
            worker_bones[bone_name] = bone_index
    worker_skeleton.reset_bone_poses()

func _set_worker_bone(bone_name: String, angle: float) -> void:
    if worker_skeleton == null or not worker_bones.has(bone_name):
        return
    var index: int = worker_bones[bone_name]
    worker_skeleton.set_bone_pose_rotation(index, Quaternion(Vector3.RIGHT, angle))

func play_work_animation(kind: String) -> void:
    work_animation_kind = kind
    work_animation_time = 0.0
    if is_instance_valid(handheld_tester):
        handheld_tester.visible = kind == "repair"
    if is_instance_valid(handheld_cleaver):
        handheld_cleaver.visible = kind == "fiber_splice"

func _animate_character(delta: float) -> void:
    if worker_skeleton == null:
        return

    worker_skeleton.reset_bone_poses()
    var horizontal_speed := Vector2(velocity.x, velocity.z).length()
    if climbing:
        gait_phase += delta * 7.0
        var climb_swing := sin(gait_phase)
        _set_worker_bone("UpperArm.L", -0.75 + climb_swing * 0.32)
        _set_worker_bone("UpperArm.R", -0.75 - climb_swing * 0.32)
        _set_worker_bone("LowerArm.L", -0.62 - maxf(0.0, climb_swing) * 0.28)
        _set_worker_bone("LowerArm.R", -0.62 - maxf(0.0, -climb_swing) * 0.28)
        _set_worker_bone("UpperLeg.L", climb_swing * 0.42)
        _set_worker_bone("UpperLeg.R", -climb_swing * 0.42)
        _set_worker_bone("LowerLeg.L", 0.18 + maxf(0.0, -climb_swing) * 0.42)
        _set_worker_bone("LowerLeg.R", 0.18 + maxf(0.0, climb_swing) * 0.42)
    elif work_animation_time < 2.25 and work_animation_kind != "":
        work_animation_time += delta
        var phase := clampf(work_animation_time / 2.25, 0.0, 1.0)
        var pulse := sin(phase * PI * 6.0)
        if work_animation_kind == "fiber_splice":
            _set_worker_bone("UpperArm.L", -1.08 + pulse * 0.08)
            _set_worker_bone("UpperArm.R", -1.18 - pulse * 0.10)
            _set_worker_bone("LowerArm.L", -0.48 + pulse * 0.05)
            _set_worker_bone("LowerArm.R", -0.58 + pulse * 0.08)
        elif work_animation_kind == "repair":
            _set_worker_bone("UpperArm.L", -0.62 + sin(phase * PI * 2.0) * 0.08)
            _set_worker_bone("UpperArm.R", -1.22 + pulse * 0.06)
            _set_worker_bone("LowerArm.L", -0.38)
            _set_worker_bone("LowerArm.R", -0.72 + sin(phase * PI * 4.0) * 0.07)
        else:
            _set_worker_bone("UpperArm.L", -0.82 + pulse * 0.05)
            _set_worker_bone("UpperArm.R", -0.88 - pulse * 0.06)
            _set_worker_bone("LowerArm.L", -0.42)
            _set_worker_bone("LowerArm.R", -0.46)
        if work_animation_time >= 2.25:
            work_animation_kind = ""
            if is_instance_valid(handheld_tester):
                handheld_tester.visible = false
            if is_instance_valid(handheld_cleaver):
                handheld_cleaver.visible = false
    elif horizontal_speed > 0.18:
        gait_phase += delta * (10.0 if sprinting else 7.0)
        var swing := sin(gait_phase) * (0.72 if sprinting else 0.48)
        _set_worker_bone("UpperLeg.L", swing)
        _set_worker_bone("UpperLeg.R", -swing)
        _set_worker_bone("LowerLeg.L", maxf(0.0, -swing) * 0.72)
        _set_worker_bone("LowerLeg.R", maxf(0.0, swing) * 0.72)
        _set_worker_bone("UpperArm.L", -swing * 0.68)
        _set_worker_bone("UpperArm.R", swing * 0.68)
        _set_worker_bone("LowerArm.L", -0.12 + maxf(0.0, swing) * 0.22)
        _set_worker_bone("LowerArm.R", -0.12 + maxf(0.0, -swing) * 0.22)
    else:
        # reset_bone_poses() above returns the rig to its authored rest pose.
        pass

func _physics_process(delta: float) -> void:
    if on_pole_top:
        velocity = Vector3.ZERO
        _animate_character(delta)
        return
    if climbing:
        velocity = Vector3.ZERO
        velocity.y = 1.75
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
        pivot.rotation.y = wrapf(camera_yaw - rotation.y, -PI, PI)
        pivot.rotation.x = camera_pitch

func set_move_stick(value: Vector2) -> void:
    joystick = value.limit_length()

func interact() -> String:
    last_interaction = "Zlecenie rozpoczęte: przygotuj trasę kabla światłowodowego."
    return last_interaction

func set_sprint(enabled: bool) -> void:
    sprinting = enabled

func begin_climb(pole_position: Vector3) -> void:
    # Align the capsule with the ladder mounted on the front side of the pole.
    # The character stands just off the timber so the climb animation is visible
    # and the capsule cannot start intersecting the pole.
    global_position = Vector3(pole_position.x, 0.08, pole_position.z + 0.72)
    rotation.y = 0.0
    climb_top = 7.12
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
