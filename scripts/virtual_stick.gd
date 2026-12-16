extends Control
class_name VirtualStick

signal moved(value: Vector2)

var knob := Vector2.ZERO
var active := false
var pointer_id := -1
const RADIUS := 66.0

func _ready() -> void:
    custom_minimum_size = Vector2(160, 160)
    mouse_filter = Control.MOUSE_FILTER_STOP
    queue_redraw()

func _draw() -> void:
    var center := size * 0.5
    draw_circle(center, RADIUS + 10.0, Color(0.02, 0.05, 0.09, 0.38))
    draw_arc(center, RADIUS, 0.0, TAU, 48, Color(0.85, 0.92, 1.0, 0.65), 3.0)
    draw_circle(center + knob, 27.0, Color(0.12, 0.48, 0.9, 0.82))
    draw_arc(center + knob, 27.0, 0.0, TAU, 32, Color(1, 1, 1, 0.8), 2.0)

func _gui_input(event: InputEvent) -> void:
    if event is InputEventScreenTouch:
        if event.pressed and pointer_id == -1:
            pointer_id = event.index
            active = true
            _update_knob(event.position)
        elif not event.pressed and event.index == pointer_id:
            _release()
    elif event is InputEventScreenDrag and event.index == pointer_id:
        _update_knob(event.position)
    elif event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
        if event.pressed:
            active = true
            _update_knob(event.position)
        else:
            _release()
    elif event is InputEventMouseMotion and active and pointer_id == -1:
        _update_knob(event.position)

func _update_knob(local_position: Vector2) -> void:
    var delta := local_position - size * 0.5
    knob = delta.limit_length(RADIUS)
    # Keep the same axis convention as keyboard input: negative Y means forward.
    moved.emit(Vector2(knob.x / RADIUS, knob.y / RADIUS))
    queue_redraw()

func _release() -> void:
    active = false
    pointer_id = -1
    knob = Vector2.ZERO
    moved.emit(Vector2.ZERO)
    queue_redraw()
