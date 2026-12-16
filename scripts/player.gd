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

func _build_character() -> void:
    var body_mesh := MeshInstance3D.new()
    var capsule := CapsuleMesh.new()
    capsule.radius = 0.38
    capsule.height = 1.65
    body_mesh.mesh = capsule
    body_mesh.position.y = 1.05
    var material := StandardMaterial3D.new()
    material.albedo_color = Color(0.055, 0.16, 0.29)
    body_mesh.material_override = material
    add_child(body_mesh)

    var vest := MeshInstance3D.new()
    var vest_mesh := BoxMesh.new()
    vest_mesh.size = Vector3(0.82, 0.52, 0.48)
    vest.mesh = vest_mesh
    vest.position = Vector3(0, 1.18, 0)
    var vest_mat := StandardMaterial3D.new()
    vest_mat.albedo_color = Color(0.95, 0.31, 0.035)
    vest.material_override = vest_mat
    add_child(vest)

    for side in [-1.0, 1.0]:
        var leg := MeshInstance3D.new()
        var leg_mesh := CapsuleMesh.new()
        leg_mesh.radius = 0.14
        leg_mesh.height = 0.82
        leg.mesh = leg_mesh
        leg.position = Vector3(side * 0.19, 0.48, 0)
        var leg_mat := StandardMaterial3D.new()
        leg_mat.albedo_color = Color(0.055, 0.075, 0.11)
        leg.material_override = leg_mat
        add_child(leg)

        var boot := MeshInstance3D.new()
        var boot_mesh := BoxMesh.new()
        boot_mesh.size = Vector3(0.28, 0.16, 0.42)
        boot.mesh = boot_mesh
        boot.position = Vector3(side * 0.19, 0.09, -0.07)
        var boot_mat := StandardMaterial3D.new()
        boot_mat.albedo_color = Color(0.035, 0.04, 0.05)
        boot.material_override = boot_mat
        add_child(boot)

        var arm := MeshInstance3D.new()
        var arm_mesh := CapsuleMesh.new()
        arm_mesh.radius = 0.13
        arm_mesh.height = 0.82
        arm.mesh = arm_mesh
        arm.position = Vector3(side * 0.49, 1.18, 0)
        arm.rotation.z = side * -0.12
        var arm_mat := StandardMaterial3D.new()
        arm_mat.albedo_color = Color(0.94, 0.29, 0.035)
        arm.material_override = arm_mat
        add_child(arm)

        var hand := MeshInstance3D.new()
        var hand_mesh := SphereMesh.new()
        hand_mesh.radius = 0.12
        hand.mesh = hand_mesh
        hand.position = Vector3(side * 0.51, 0.76, 0)
        var hand_mat := StandardMaterial3D.new()
        hand_mat.albedo_color = Color(0.66, 0.42, 0.28)
        hand.material_override = hand_mat
        add_child(hand)

        var reflective := MeshInstance3D.new()
        var reflective_mesh := BoxMesh.new()
        reflective_mesh.size = Vector3(0.86, 0.055, 0.5)
        reflective.mesh = reflective_mesh
        reflective.position = Vector3(0, 1.02, 0)
        var reflective_mat := StandardMaterial3D.new()
        reflective_mat.albedo_color = Color(0.88, 0.88, 0.72)
        reflective.material_override = reflective_mat
        add_child(reflective)

    var head := MeshInstance3D.new()
    var head_mesh := SphereMesh.new()
    head_mesh.radius = 0.22
    head_mesh.height = 0.44
    head.mesh = head_mesh
    head.position.y = 2.0
    var head_mat := StandardMaterial3D.new()
    head_mat.albedo_color = Color(0.72, 0.48, 0.32)
    head.material_override = head_mat
    add_child(head)

    var helmet := MeshInstance3D.new()
    var helmet_mesh := SphereMesh.new()
    helmet_mesh.radius = 0.25
    helmet_mesh.height = 0.2
    helmet.mesh = helmet_mesh
    helmet.position.y = 2.18
    var helmet_mat := StandardMaterial3D.new()
    helmet_mat.albedo_color = Color(0.96, 0.78, 0.08)
    helmet.material_override = helmet_mat
    add_child(helmet)

func _physics_process(delta: float) -> void:
    if on_pole_top:
        velocity = Vector3.ZERO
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
        return
    var input_vector := Vector2(
        float(Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT)) - float(Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT)),
        float(Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN)) - float(Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP))
    )
    if joystick.length() > 0.12:
        input_vector = joystick
    input_vector = input_vector.limit_length()
    var forward := -global_transform.basis.z
    var right := global_transform.basis.x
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

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        camera_yaw -= event.relative.x * 0.003
        camera_pitch = clamp(camera_pitch - event.relative.y * 0.002, -0.75, 0.18)
        rotation.y = camera_yaw
        pivot.rotation.x = camera_pitch
    elif event is InputEventScreenTouch:
        if event.pressed and event.position.x > get_viewport().get_visible_rect().size.x * 0.42:
            touch_look_id = event.index
        elif not event.pressed and event.index == touch_look_id:
            touch_look_id = -1
    elif event is InputEventScreenDrag and event.index == touch_look_id:
        camera_yaw -= event.relative.x * 0.004
        camera_pitch = clamp(camera_pitch - event.relative.y * 0.003, -0.75, 0.18)
        rotation.y = camera_yaw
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
