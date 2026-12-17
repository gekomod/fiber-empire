extends Node3D

const PLAYER_SCRIPT = preload("res://scripts/player.gd")
const STICK_SCRIPT = preload("res://scripts/virtual_stick.gd")
const VILLAGE_ART_SCRIPT = preload("res://scripts/village_art.gd")
var player: FiberPlayer
var mission_done := false
var cable_progress := 0
var mission_pole := Vector3(5.8, 0, -6.0)
var mission_house := Vector3(-10.0, 0, -28.0)
var mission_target := Vector3(5.8, 0, -6.0)
var mission_stage := 0
var mission_marker: MeshInstance3D
var status_label: Label
var stats_label: Label
var mission_label: Label
var money := 12500
var customers := 12
var contract_index := 1
var side_contract_active := false
var side_contract_stage := 0
var side_contract_target := Vector3.ZERO
var side_contract_house := Vector3.ZERO
var side_contract_pole := Vector3.ZERO
var contract_button: Button
var company_panel: PanelContainer
var company_info: Label
var cabinet_count := 0
var employee_count := 1
var fleet_level := 1
var passive_income_timer := 0.0
var olt_level := 0
var headquarters_built := false
var headquarters_city := 0
var current_city := 0
var unlocked_cities := [true, false, false]
var growth_missions_claimed := [false, false, false]
var headquarters_root: Node3D
var growth_mission_buttons: Array[Button] = []
const CITY_NAMES := ["Nowa Wieś", "Radom", "Warszawa"]
const CITY_ORIGINS := [0.0, 120.0, 240.0]
const CITY_UNLOCK_CUSTOMERS := [0, 20, 50]
const CITY_UNLOCK_COSTS := [0, 30000, 100000]
const HQ_MOVE_COSTS := [0, 25000, 75000]
var repair_active := false
var repair_stage := 0
var repair_house := Vector3.ZERO
var repair_pole := Vector3.ZERO
var repair_marker: MeshInstance3D
var selected_package := 0
var package_customers := [12, 0, 0, 0]
const PACKAGE_NAMES := ["300 Mb/s", "600 Mb/s", "1 Gb/s", "2.5 Gb/s"]
const PACKAGE_PRICES := [49, 69, 89, 119]
const PACKAGE_INCOME_TICK := [2, 3, 4, 5]

func _process(delta: float) -> void:
    if not game_started:
        return
    passive_income_timer += delta
    if passive_income_timer >= 60.0:
        passive_income_timer -= 60.0
        money += _passive_income_per_minute()
        _save_game()
        _refresh_hud()

var game_started := false
var menu_layer: CanvasLayer
var settings_panel: PanelContainer

func _ready() -> void:
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    _show_main_menu()

func _show_main_menu() -> void:
    if menu_layer != null and is_instance_valid(menu_layer):
        menu_layer.queue_free()
    menu_layer = CanvasLayer.new()
    menu_layer.layer = 20
    add_child(menu_layer)

    var root := Control.new()
    root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    menu_layer.add_child(root)

    var backdrop := TextureRect.new()
    backdrop.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    backdrop.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
    backdrop.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
    var menu_texture_path := "res://assets/menu/fiber_empire_menu.jpg"
    if ResourceLoader.exists(menu_texture_path):
        backdrop.texture = load(menu_texture_path) as Texture2D
    else:
        var fallback := GradientTexture2D.new()
        var gradient := Gradient.new()
        gradient.set_color(0, Color(0.035, 0.075, 0.12))
        gradient.set_color(1, Color(0.12, 0.24, 0.34))
        fallback.gradient = gradient
        backdrop.texture = fallback
    root.add_child(backdrop)

    var shade := ColorRect.new()
    shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    shade.color = Color(0.015, 0.035, 0.065, 0.28)
    root.add_child(shade)

    var left_gradient := ColorRect.new()
    left_gradient.anchor_left = 0.0
    left_gradient.anchor_top = 0.0
    left_gradient.anchor_right = 0.43
    left_gradient.anchor_bottom = 1.0
    left_gradient.color = Color(0.012, 0.028, 0.052, 0.88)
    root.add_child(left_gradient)

    var accent := ColorRect.new()
    accent.anchor_left = 0.0
    accent.anchor_right = 0.006
    accent.anchor_bottom = 1.0
    accent.color = Color(0.05, 0.62, 0.96, 0.95)
    root.add_child(accent)

    var menu_area := MarginContainer.new()
    menu_area.anchor_left = 0.055
    menu_area.anchor_top = 0.08
    menu_area.anchor_right = 0.39
    menu_area.anchor_bottom = 0.92
    menu_area.add_theme_constant_override("margin_left", 8)
    menu_area.add_theme_constant_override("margin_right", 22)
    menu_area.add_theme_constant_override("margin_top", 10)
    menu_area.add_theme_constant_override("margin_bottom", 10)
    root.add_child(menu_area)

    var content := VBoxContainer.new()
    content.alignment = BoxContainer.ALIGNMENT_CENTER
    content.add_theme_constant_override("separation", 13)
    menu_area.add_child(content)

    var eyebrow := Label.new()
    eyebrow.text = "SYMULATOR OPERATORA TELEKOMUNIKACYJNEGO"
    eyebrow.add_theme_font_size_override("font_size", 12)
    eyebrow.add_theme_color_override("font_color", Color(0.36, 0.76, 0.98))
    content.add_child(eyebrow)

    var brand := Label.new()
    brand.text = "FIBER EMPIRE"
    brand.add_theme_font_size_override("font_size", 48)
    brand.add_theme_color_override("font_color", Color(0.97, 0.99, 1.0))
    content.add_child(brand)

    var subtitle := Label.new()
    subtitle.text = "Zbuduj sieć. Rozwijaj firmę. Połącz całe miasto."
    subtitle.add_theme_font_size_override("font_size", 17)
    subtitle.add_theme_color_override("font_color", Color(0.76, 0.85, 0.93))
    content.add_child(subtitle)

    var divider := ColorRect.new()
    divider.custom_minimum_size = Vector2(0, 2)
    divider.color = Color(0.05, 0.58, 0.92, 0.9)
    content.add_child(divider)

    var gap := Control.new()
    gap.custom_minimum_size.y = 12
    content.add_child(gap)

    var new_game := _menu_button("NOWA GRA", true)
    new_game.pressed.connect(_start_new_game)
    content.add_child(new_game)

    var continue_game := _menu_button("KONTYNUUJ", false)
    var save := ConfigFile.new()
    continue_game.disabled = save.load("user://fiber_empire_save.cfg") != OK
    continue_game.pressed.connect(_continue_game)
    content.add_child(continue_game)

    var settings := _menu_button("USTAWIENIA", false)
    settings.pressed.connect(_show_settings)
    content.add_child(settings)

    var profile := _menu_button("PROFIL FIRMY", false)
    profile.pressed.connect(_show_profile)
    content.add_child(profile)

    var quit := _menu_button("ZAMKNIJ GRĘ", false)
    quit.pressed.connect(func(): get_tree().quit())
    content.add_child(quit)

    var footer := Label.new()
    footer.text = "FIBERNET  •  WERSJA 0.3  •  ANDROID"
    footer.add_theme_font_size_override("font_size", 11)
    footer.add_theme_color_override("font_color", Color(0.58, 0.69, 0.78))
    content.add_child(footer)

func _menu_button(caption: String, primary: bool) -> Button:
    var button := Button.new()
    button.text = caption
    button.custom_minimum_size = Vector2(0, 54)
    button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    button.add_theme_font_size_override("font_size", 17)
    var normal := StyleBoxFlat.new()
    normal.bg_color = Color(0.025, 0.34, 0.57, 0.96) if primary else Color(0.055, 0.105, 0.16, 0.88)
    normal.border_color = Color(0.12, 0.68, 0.98, 0.95) if primary else Color(0.34, 0.52, 0.65, 0.62)
    normal.set_border_width_all(1)
    normal.set_corner_radius_all(12)
    normal.content_margin_left = 24
    normal.content_margin_right = 24
    normal.content_margin_top = 12
    normal.content_margin_bottom = 12
    var hover := normal.duplicate() as StyleBoxFlat
    hover.bg_color = Color(0.04, 0.48, 0.75, 1.0) if primary else Color(0.09, 0.2, 0.29, 0.98)
    hover.border_color = Color(0.24, 0.74, 1.0, 1.0)
    var pressed := hover.duplicate() as StyleBoxFlat
    pressed.bg_color = Color(0.018, 0.18, 0.30, 1.0)
    button.add_theme_stylebox_override("normal", normal)
    button.add_theme_stylebox_override("hover", hover)
    button.add_theme_stylebox_override("pressed", pressed)
    button.add_theme_stylebox_override("focus", hover)
    button.add_theme_color_override("font_color", Color(0.97, 0.99, 1.0))
    button.add_theme_color_override("font_hover_color", Color.WHITE)
    button.alignment = HORIZONTAL_ALIGNMENT_LEFT
    return button


func _show_profile() -> void:
    if settings_panel != null and is_instance_valid(settings_panel):
        settings_panel.queue_free()
    settings_panel = PanelContainer.new()
    settings_panel.set_anchors_preset(Control.PRESET_CENTER)
    settings_panel.position = Vector2(-260, -205)
    settings_panel.custom_minimum_size = Vector2(520, 410)
    var panel_style := StyleBoxFlat.new()
    panel_style.bg_color = Color(0.018, 0.045, 0.075, 0.98)
    panel_style.border_color = Color(0.08, 0.56, 0.88, 0.95)
    panel_style.set_border_width_all(2)
    panel_style.set_corner_radius_all(8)
    panel_style.content_margin_left = 24
    panel_style.content_margin_right = 24
    panel_style.content_margin_top = 20
    panel_style.content_margin_bottom = 20
    settings_panel.add_theme_stylebox_override("panel", panel_style)
    menu_layer.add_child(settings_panel)
    var box := VBoxContainer.new()
    box.add_theme_constant_override("separation", 13)
    settings_panel.add_child(box)
    var title := Label.new()
    title.text = "PROFIL OPERATORA"
    title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    title.add_theme_font_size_override("font_size", 25)
    title.add_theme_color_override("font_color", Color(0.28, 0.76, 1.0))
    box.add_child(title)
    var save := ConfigFile.new()
    var has_save := save.load("user://fiber_empire_save.cfg") == OK
    var profile_info := Label.new()
    if has_save:
        profile_info.text = "FIBERNET  •  KARTA FIRMY\\nStan konta: %s PLN\\nAbonenci: %s\\nSzafy FTTH: %s\\nPoziom OLT: %s\\nSiedziba: %s" % [
            str(save.get_value("company", "money", 0)),
            str(save.get_value("company", "customers", 0)),
            str(save.get_value("company", "cabinet_count", 0)),
            str(save.get_value("company", "olt_level", 0)),
            CITY_NAMES[int(save.get_value("company", "headquarters_city", 0))]
        ]
    else:
        profile_info.text = "Nie rozpoczęto jeszcze kariery.\\nUtwórz nową grę, aby założyć firmę FiberNet."
    profile_info.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    profile_info.add_theme_font_size_override("font_size", 18)
    profile_info.add_theme_color_override("font_color", Color(0.83, 0.9, 0.96))
    box.add_child(profile_info)
    var back := _menu_button("POWRÓT", true)
    back.pressed.connect(func(): settings_panel.queue_free())
    box.add_child(back)

func _show_settings() -> void:
    if settings_panel != null and is_instance_valid(settings_panel):
        settings_panel.queue_free()
    settings_panel = PanelContainer.new()
    settings_panel.set_anchors_preset(Control.PRESET_CENTER)
    settings_panel.position = Vector2(-250, -190)
    settings_panel.custom_minimum_size = Vector2(500, 380)
    var panel_style := StyleBoxFlat.new()
    panel_style.bg_color = Color(0.018, 0.045, 0.075, 0.98)
    panel_style.border_color = Color(0.08, 0.56, 0.88, 0.95)
    panel_style.set_border_width_all(2)
    panel_style.set_corner_radius_all(8)
    panel_style.content_margin_left = 24
    panel_style.content_margin_right = 24
    panel_style.content_margin_top = 20
    panel_style.content_margin_bottom = 20
    settings_panel.add_theme_stylebox_override("panel", panel_style)
    menu_layer.add_child(settings_panel)
    var box := VBoxContainer.new()
    box.add_theme_constant_override("separation", 15)
    settings_panel.add_child(box)
    var title := Label.new()
    title.text = "USTAWIENIA"
    title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    title.add_theme_font_size_override("font_size", 26)
    title.add_theme_color_override("font_color", Color(0.28, 0.76, 1.0))
    box.add_child(title)

    var audio_label := Label.new()
    audio_label.text = "GŁOŚNOŚĆ"
    box.add_child(audio_label)
    var audio_slider := HSlider.new()
    audio_slider.min_value = 0.0
    audio_slider.max_value = 1.0
    audio_slider.step = 0.05
    audio_slider.value = db_to_linear(AudioServer.get_bus_volume_db(0))
    audio_slider.value_changed.connect(func(value: float):
        AudioServer.set_bus_volume_db(0, linear_to_db(maxf(value, 0.001)))
        var config := ConfigFile.new()
        config.set_value("audio", "master_volume", value)
        config.save("user://fiber_empire_settings.cfg")
    )
    box.add_child(audio_slider)

    var graphics_label := Label.new()
    graphics_label.text = "JAKOŚĆ GRAFIKI"
    box.add_child(graphics_label)
    var quality := OptionButton.new()
    quality.add_item("Wysoka jakość")
    quality.add_item("Maksymalna jakość")
    quality.selected = 1
    quality.item_selected.connect(func(index: int):
        var scale := 1.0 if index == 0 else 1.25
        get_viewport().scaling_3d_scale = scale
        var config := ConfigFile.new()
        config.set_value("graphics", "quality", index)
        config.save("user://fiber_empire_settings.cfg")
    )
    box.add_child(quality)

    var controls := Label.new()
    controls.text = "STEROWANIE\\nAndroid: joystick, kamera dotykowa i przyciski ekranowe\\nTelefon: orientacja pozioma"
    controls.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    controls.add_theme_color_override("font_color", Color(0.75, 0.83, 0.9))
    box.add_child(controls)
    var back := _menu_button("POWRÓT", true)
    back.pressed.connect(func(): settings_panel.queue_free())
    box.add_child(back)

    var config := ConfigFile.new()
    if config.load("user://fiber_empire_settings.cfg") == OK:
        audio_slider.set_value_no_signal(float(config.get_value("audio", "master_volume", audio_slider.value)))
        var saved_quality := int(config.get_value("graphics", "quality", 1))
        quality.select(clampi(saved_quality, 0, 1))
        get_viewport().scaling_3d_scale = 1.0 if saved_quality == 0 else 1.25
        AudioServer.set_bus_volume_db(0, linear_to_db(maxf(audio_slider.value, 0.001)))

func _start_new_game() -> void:
    money = 12500
    customers = 12
    mission_done = false
    mission_stage = 0
    contract_index = 1
    side_contract_active = false
    side_contract_stage = 0
    cabinet_count = 0
    employee_count = 1
    fleet_level = 1
    olt_level = 0
    headquarters_built = false
    headquarters_city = 0
    current_city = 0
    unlocked_cities = [true, false, false]
    growth_missions_claimed = [false, false, false]
    repair_active = false
    repair_stage = 0
    selected_package = 0
    package_customers = [12, 0, 0, 0]
    var save := ConfigFile.new()
    save.save("user://fiber_empire_save.cfg")
    _launch_game(false)

func _continue_game() -> void:
    _launch_game(true)

func _launch_game(load_saved_game: bool) -> void:
    if game_started:
        return
    game_started = true
    if menu_layer != null:
        menu_layer.queue_free()
    _create_world()
    var village_art: Node3D = VILLAGE_ART_SCRIPT.new()
    village_art.name = "FiberNetVisualUpgrade"
    add_child(village_art)
    village_art.build_world()
    _create_player()
    if load_saved_game:
        _load_game()
    player.global_position = Vector3(CITY_ORIGINS[current_city], 0, 12)
    _restore_company_assets()
    _create_hud()
    _refresh_hud()
    if mission_stage >= 3 and not mission_done:
        mission_target = mission_house
        mission_marker.position = mission_house + Vector3(0, 0.06, -3.2)
    if mission_done:
        mission_marker.visible = false
        mission_label.text = "ZADANIE UKOŃCZONE  ✓\\nPierwszy odcinek światłowodu jest już gotowy."
    if repair_active:
        repair_marker.visible = true
        repair_marker.position = _repair_marker_position()
    if side_contract_active:
        mission_marker.visible = true
        mission_marker.position = _side_contract_marker_position()
        contract_button.text = "ZLECENIE AKTYWNE"
    elif mission_stage > 0:
        mission_label.text = "WZNÓW ZADANIE  •  Etap " + str(mission_stage) + "/3\\nWróć do oznaczonego słupa i kontynuuj pracę."

func _create_world() -> void:
    var env := WorldEnvironment.new()
    var environment := Environment.new()
    environment.background_mode = Environment.BG_SKY
    var sky := Sky.new()
    var sky_material := ProceduralSkyMaterial.new()
    sky_material.sky_top_color = Color(0.055, 0.105, 0.22)
    sky_material.sky_horizon_color = Color(0.96, 0.43, 0.24)
    sky_material.ground_bottom_color = Color(0.075, 0.095, 0.12)
    sky_material.ground_horizon_color = Color(0.48, 0.29, 0.25)
    sky_material.sun_angle_max = 24.0
    sky_material.use_debanding = true
    sky.sky_material = sky_material
    environment.sky = sky
    environment.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
    environment.ambient_light_sky_contribution = 0.82
    # Stronger cool skylight fill keeps shaded streets readable at sunset.
    environment.ambient_light_color = Color(0.52, 0.61, 0.76)
    environment.ambient_light_energy = 1.35
    environment.reflected_light_source = Environment.REFLECTION_SOURCE_BG
    environment.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    environment.tonemap_exposure = 1.0
    environment.tonemap_white = 5.0
    environment.fog_enabled = true
    environment.fog_light_color = Color(0.68, 0.40, 0.34)
    environment.fog_density = 0.00105
    environment.fog_sky_affect = 0.22
    environment.glow_enabled = true
    environment.glow_intensity = 0.42
    environment.glow_strength = 0.72
    environment.ssao_enabled = true
    environment.ssao_radius = 1.8
    environment.ssao_intensity = 0.82
    environment.ssao_power = 1.18
    environment.ssil_enabled = true
    environment.ssil_radius = 4.0
    environment.ssil_intensity = 0.58
    environment.adjustment_enabled = true
    environment.adjustment_contrast = 1.06
    environment.adjustment_saturation = 1.08
    env.environment = environment
    add_child(env)

    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-18, -32, 0)
    sun.light_energy = 1.22
    sun.shadow_enabled = true
    sun.directional_shadow_max_distance = 110.0
    sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
    sun.shadow_bias = 0.028
    sun.shadow_normal_bias = 1.0
    sun.light_color = Color(1.0, 0.68, 0.48)
    add_child(sun)

    var ground := _box("Trawa", Vector3(0, -0.35, 0), Vector3(100, 0.5, 100), Color(0.24, 0.43, 0.23))
    ground.material_override = _grass_material()
    var asphalt := _box("Asfalt", Vector3(0, -0.07, 0), Vector3(8, 0.12, 100), Color(0.13, 0.15, 0.17))
    asphalt.material_override = _asphalt_material()
    var sidewalk_left := _box("Chodnik lewy", Vector3(-5.1, -0.015, 0), Vector3(2.1, 0.16, 100), Color(0.48, 0.49, 0.47))
    sidewalk_left.material_override = _concrete_material()
    var sidewalk_right := _box("Chodnik prawy", Vector3(5.1, -0.015, 0), Vector3(2.1, 0.16, 100), Color(0.48, 0.49, 0.47))
    sidewalk_right.material_override = _concrete_material()
    _detail_box("Krawężnik lewy", Vector3(-4.05, 0.025, 0), Vector3(0.18, 0.22, 100), Color(0.68, 0.69, 0.65))
    _detail_box("Krawężnik prawy", Vector3(4.05, 0.025, 0), Vector3(0.18, 0.22, 100), Color(0.68, 0.69, 0.65))
    # Segmented paving gives the sidewalks a real slab layout; visual-only seams
    # preserve the clear walking surface and avoid adding hundreds of colliders.
    for side in [-1.0, 1.0]:
        for row in range(25):
            var slab_z := -48.0 + float(row) * 4.0
            for lane in range(2):
                var slab_x: float = float(side) * (4.62 + float(lane) * 0.96)
                var slab := _detail_box("Płyta chodnikowa", Vector3(slab_x, 0.071, slab_z), Vector3(0.91, 0.012, 1.91), Color(0.49, 0.51, 0.50))
                slab.material_override.roughness = 0.94
        for seam_z in range(-46, 49, 2):
            _detail_box("Szczelina dylatacyjna chodnika", Vector3(side * 5.1, 0.079, float(seam_z)), Vector3(1.86, 0.008, 0.018), Color(0.34, 0.36, 0.35))
    for z in range(-42, 48, 8):
        _box("Linia drogowa", Vector3(0, 0.005, z), Vector3(0.14, 0.025, 3.2), Color(0.91, 0.84, 0.57))
    _detail_box("Linia krawędziowa lewa", Vector3(-3.55, 0.006, 0), Vector3(0.055, 0.018, 100), Color(0.72, 0.75, 0.72))
    _detail_box("Linia krawędziowa prawa", Vector3(3.55, 0.006, 0), Vector3(0.055, 0.018, 100), Color(0.72, 0.75, 0.72))
    for z in [-24.0, -2.0, 20.0, 42.0]:
        _telecom_handhole(Vector3(4.05, 0.015, z))
    _pedestrian_crossing(11.0)
    _detail_box("Linia zatrzymania", Vector3(0, 0.009, 9.35), Vector3(6.7, 0.018, 0.12), Color(0.91, 0.92, 0.88))
    for z in [-30.0, -4.0, 22.0]:
        _road_manhole(Vector3(2.55, 0.012, z))
    for z in [-34.0, -10.0, 14.0, 38.0]:
        _road_drain(Vector3(-3.72, 0.08, z))
        _road_drain(Vector3(3.72, 0.08, z))
    # Detailed Streetlight.glb fixtures are placed by village_art.gd.
    # Avoid layering the older primitive streetlights on top of the authored models.

    for i in range(6):
        var z := -28.0 + float(i) * 11.0
        var left_house_pos := Vector3(-13.0, 0, z)
        var right_house_pos := Vector3(14.0, 0, z + 4)
        _house(left_house_pos, Color(0.82, 0.68, 0.49) if i % 2 == 0 else Color(0.78, 0.78, 0.68))
        _house(right_house_pos, Color(0.73, 0.76, 0.68))
        _garden_fence(left_house_pos, -1.0)
        _garden_fence(right_house_pos, 1.0)
        _pole(Vector3(5.8, 0, z))
        _pole(Vector3(5.8, 0, z - 7.0))
        _distribution_cabinet(Vector3(5.8, 0, z + 2.2))
        _cable(Vector3(5.8, 7.0, z), Vector3(5.8, 7.0, z - 7.0), Color(0.035, 0.035, 0.04))

    # Replaced by the detailed FiberNet van from village_art.gd.
    _mission_marker()
    _create_repair_marker()
    _create_expansion_city(1)
    _create_expansion_city(2)
    _tree(Vector3(-17, 0, -12))
    _tree(Vector3(17, 0, -18))
    _tree(Vector3(-16, 0, 22))
    _tree(Vector3(17, 0, 30))
    _box("Szpula światłowodu", Vector3(7.5, 0.65, 7), Vector3(1.3, 1.3, 1.0), Color(0.58, 0.34, 0.15))

func _road_sign(pos: Vector3, sign_text: String, sign_color: Color) -> void:
    var post := MeshInstance3D.new()
    var post_mesh := CylinderMesh.new()
    post_mesh.top_radius = 0.035
    post_mesh.bottom_radius = 0.05
    post_mesh.height = 2.45
    post.mesh = post_mesh
    post.position = pos + Vector3(0, 1.225, 0)
    var post_mat := StandardMaterial3D.new()
    post_mat.albedo_color = Color(0.25, 0.28, 0.3)
    post_mat.metallic = 0.7
    post_mat.roughness = 0.38
    post.material_override = post_mat
    add_child(post)
    var board := _detail_box("Tarcza znaku drogowego", pos + Vector3(0, 2.15, -0.035), Vector3(0.78, 0.78, 0.075), Color(0.94, 0.94, 0.91))
    board.material_override.roughness = 0.36
    var face := _detail_box("Lico znaku " + sign_text, pos + Vector3(0, 2.15, -0.08), Vector3(0.66, 0.66, 0.018), sign_color)
    face.material_override.roughness = 0.4
    var text_plate := _detail_box("Oznaczenie " + sign_text, pos + Vector3(0, 2.15, -0.095), Vector3(0.48, 0.2, 0.012), Color(0.96, 0.96, 0.93))
    text_plate.material_override.emission_enabled = true
    text_plate.material_override.emission = Color(0.08, 0.08, 0.08)

func _telecom_handhole(pos: Vector3) -> void:
    var frame := MeshInstance3D.new()
    var frame_mesh := BoxMesh.new()
    frame_mesh.size = Vector3(0.82, 0.065, 0.62)
    frame.mesh = frame_mesh
    frame.position = pos
    var frame_mat := StandardMaterial3D.new()
    frame_mat.albedo_color = Color(0.17, 0.19, 0.2)
    frame_mat.metallic = 0.62
    frame_mat.roughness = 0.52
    frame.material_override = frame_mat
    add_child(frame)
    var lid := _detail_box("Pokrywa studni teletechnicznej", pos + Vector3(0, 0.04, 0), Vector3(0.72, 0.045, 0.52), Color(0.31, 0.34, 0.35))
    lid.material_override.metallic = 0.72
    lid.material_override.roughness = 0.48
    for rib in range(5):
        _detail_box("Żebro pokrywy studni", pos + Vector3(-0.25 + float(rib) * 0.125, 0.067, 0), Vector3(0.025, 0.012, 0.42), Color(0.18, 0.21, 0.22))
    _detail_box("Oznaczenie sieci światłowodowej", pos + Vector3(0, 0.071, -0.17), Vector3(0.22, 0.012, 0.075), Color(0.035, 0.34, 0.78))

func _pedestrian_crossing(center_z: float) -> void:
    for stripe_index in range(8):
        var x := -3.0 + float(stripe_index) * 0.86
        _detail_box("Pas przejścia dla pieszych", Vector3(x, 0.012, center_z), Vector3(0.52, 0.022, 2.45), Color(0.9, 0.91, 0.87))
    _detail_box("Płyta fakturowa przejścia lewa", Vector3(-3.35, 0.018, center_z), Vector3(0.42, 0.035, 2.8), Color(0.72, 0.68, 0.56))
    _detail_box("Płyta fakturowa przejścia prawa", Vector3(3.35, 0.018, center_z), Vector3(0.42, 0.035, 2.8), Color(0.72, 0.68, 0.56))
    for side in [-1.0, 1.0]:
        for tactile_index in range(5):
            _detail_box("Wypustka płyty ostrzegawczej", Vector3(side * 3.35, 0.04, center_z - 1.0 + float(tactile_index) * 0.5), Vector3(0.22, 0.035, 0.08), Color(0.83, 0.77, 0.62))

func _grass_material() -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D grass_tex : source_color, repeat_enable, filter_linear_mipmap;
varying vec3 world_position;
void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    vec3 grass = texture(grass_tex, world_position.xz * 0.34).rgb;
    ALBEDO = grass;
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("grass_tex", load("res://assets/textures/grass.svg"))
    return material

func _asphalt_material() -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D asphalt_tex : source_color, repeat_enable, filter_linear_mipmap;
varying vec3 world_position;
void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    vec3 texel = texture(asphalt_tex, world_position.xz * 0.42).rgb;
    ALBEDO = texel;
    ROUGHNESS = 0.98;
    METALLIC = 0.0;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("asphalt_tex", load("res://assets/textures/asphalt.svg"))
    return material

func _concrete_material() -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D concrete_tex : source_color, repeat_enable, filter_linear_mipmap;
varying vec3 world_position;
void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    ALBEDO = texture(concrete_tex, world_position.xz * 0.52).rgb;
    ROUGHNESS = 0.96;
    METALLIC = 0.0;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("concrete_tex", load("res://assets/textures/concrete.svg"))
    return material

func _plaster_material(base_color: Color) -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec4 base_color : source_color;
uniform sampler2D plaster_tex : source_color, repeat_enable, filter_linear_mipmap;
varying vec3 world_position;
void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    vec3 texel = texture(plaster_tex, world_position.xz * 0.72).rgb;
    ALBEDO = texel * base_color.rgb * 1.22;
    ROUGHNESS = 0.94;
    METALLIC = 0.0;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("base_color", base_color)
    material.set_shader_parameter("plaster_tex", load("res://assets/textures/plaster.svg"))
    return material

func _roof_material(base_color: Color) -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform vec4 base_color : source_color;
uniform sampler2D roof_tex : source_color, repeat_enable, filter_linear_mipmap;
varying vec3 world_position;
void vertex() {
    world_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}
void fragment() {
    vec3 tile = texture(roof_tex, world_position.xz * 0.82).rgb;
    ALBEDO = tile * base_color.rgb * 1.45;
    ROUGHNESS = 0.88;
    METALLIC = 0.0;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    material.set_shader_parameter("base_color", base_color)
    material.set_shader_parameter("roof_tex", load("res://assets/textures/roof_tiles.svg"))
    return material

func _metal_finish(base_color: Color) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = base_color
    material.metallic = 0.78
    material.roughness = 0.29
    material.metallic_specular = 0.72
    return material

func _cabinet_material() -> ShaderMaterial:
    var shader := Shader.new()
    shader.code = """
shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
varying vec3 local_position;
void vertex() {
    local_position = VERTEX;
}
void fragment() {
    float panel = smoothstep(0.0, 0.025, abs(fract(local_position.y * 5.0) - 0.5));
    float grain = fract(sin(dot(floor(local_position.xz * 75.0), vec2(12.9898,78.233))) * 43758.5453);
    vec3 paint = vec3(0.43, 0.50, 0.54) + vec3((grain - 0.5) * 0.018);
    paint *= 0.97 + panel * 0.035;
    ALBEDO = paint;
    ROUGHNESS = 0.48;
    METALLIC = 0.34;
}
"""
    var material := ShaderMaterial.new()
    material.shader = shader
    return material

func _detail_box(label: String, pos: Vector3, size: Vector3, color: Color, parent: Node = null) -> MeshInstance3D:
    var part := MeshInstance3D.new()
    var mesh := BoxMesh.new()
    mesh.size = size
    part.mesh = mesh
    part.position = pos
    part.name = label
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.roughness = 0.78
    material.metallic = 0.18
    part.material_override = material
    var target_parent: Node = self if parent == null else parent
    target_parent.add_child(part)
    return part

func _road_manhole(pos: Vector3) -> void:
    var rim := MeshInstance3D.new()
    var rim_mesh := CylinderMesh.new()
    rim_mesh.top_radius = 0.47
    rim_mesh.bottom_radius = 0.47
    rim_mesh.height = 0.035
    rim.mesh = rim_mesh
    rim.position = pos
    var rim_material := StandardMaterial3D.new()
    rim_material.albedo_color = Color(0.19, 0.22, 0.23)
    rim_material.metallic = 0.68
    rim_material.roughness = 0.42
    rim.material_override = rim_material
    add_child(rim)
    var cover := MeshInstance3D.new()
    var cover_mesh := CylinderMesh.new()
    cover_mesh.top_radius = 0.405
    cover_mesh.bottom_radius = 0.405
    cover_mesh.height = 0.026
    cover.mesh = cover_mesh
    cover.position = pos + Vector3(0, 0.022, 0)
    var cover_material := StandardMaterial3D.new()
    cover_material.albedo_color = Color(0.31, 0.34, 0.34)
    cover_material.metallic = 0.42
    cover_material.roughness = 0.72
    cover.material_override = cover_material
    add_child(cover)
    for offset in [-0.2, -0.1, 0.0, 0.1, 0.2]:
        _detail_box("Szczelina włazu", pos + Vector3(0, 0.04, offset), Vector3(0.48, 0.008, 0.018), Color(0.09, 0.11, 0.12))

func _road_drain(pos: Vector3) -> void:
    _detail_box("Rama wpustu ulicznego", pos, Vector3(0.48, 0.055, 0.82), Color(0.2, 0.23, 0.24))
    for index in range(7):
        _detail_box("Żeliwna krata wpustu", pos + Vector3(-0.19 + float(index) * 0.063, 0.032, 0), Vector3(0.025, 0.012, 0.7), Color(0.075, 0.09, 0.1))

func _box(label: String, pos: Vector3, size: Vector3, color: Color, parent: Node = null) -> MeshInstance3D:
    var mesh_instance := MeshInstance3D.new()
    var mesh := BoxMesh.new()
    mesh.size = size
    mesh_instance.mesh = mesh
    mesh_instance.position = pos
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = 0.82
    mat.metallic = 0.0
    mat.specular_mode = BaseMaterial3D.SPECULAR_SCHLICK_GGX
    var surface_name := label.to_lower()
    if surface_name.contains("asfalt") or surface_name.contains("guma") or surface_name.contains("opona"):
        mat.roughness = 0.96
    elif surface_name.contains("szk") or surface_name.contains("szyb") or surface_name.contains("ekran"):
        mat.roughness = 0.2
        mat.metallic = 0.12
    elif surface_name.contains("metal") or surface_name.contains("stal") or surface_name.contains("uchwyt") or surface_name.contains("drabina") or surface_name.contains("złącze"):
        mat.roughness = 0.32
        mat.metallic = 0.72
    elif surface_name.contains("dach") or surface_name.contains("blacha"):
        mat.roughness = 0.58
        mat.metallic = 0.18
    elif surface_name.contains("kabel") or surface_name.contains("przewód") or surface_name.contains("izolac"):
        mat.roughness = 0.74
    mesh_instance.material_override = mat
    mesh_instance.name = label
    var target_parent: Node = self if parent == null else parent
    target_parent.add_child(mesh_instance)

    var body := StaticBody3D.new()
    body.name = label + "Collision"
    body.position = pos
    var collision := CollisionShape3D.new()
    var box_shape := BoxShape3D.new()
    box_shape.size = size
    collision.shape = box_shape
    body.add_child(collision)
    target_parent.add_child(body)
    return mesh_instance


func _gable_roof_mesh(width: float, height: float, depth: float) -> ArrayMesh:
    var st := SurfaceTool.new()
    st.begin(Mesh.PRIMITIVE_TRIANGLES)
    var x := width * 0.5
    var z := depth * 0.5
    var a := Vector3(-x, 0, -z)
    var b := Vector3(0, height, -z)
    var c := Vector3(x, 0, -z)
    var d := Vector3(-x, 0, z)
    var e := Vector3(0, height, z)
    var f := Vector3(x, 0, z)
    _roof_triangle(st, a, b, e)
    _roof_triangle(st, a, e, d)
    _roof_triangle(st, b, c, f)
    _roof_triangle(st, b, f, e)
    _roof_triangle(st, a, c, b)
    _roof_triangle(st, d, e, f)
    _roof_triangle(st, a, d, f)
    _roof_triangle(st, a, f, c)
    st.generate_normals()
    return st.commit()

func _roof_triangle(st: SurfaceTool, a: Vector3, b: Vector3, c: Vector3) -> void:
    st.add_vertex(a)
    st.add_vertex(b)
    st.add_vertex(c)

func _cylinder_at(label: String, at: Vector3, radius: float, length: float, color: Color, rotation: Vector3) -> void:
    var node := MeshInstance3D.new()
    node.name = label
    var mesh := CylinderMesh.new()
    mesh.top_radius = radius
    mesh.bottom_radius = radius
    mesh.height = length
    mesh.radial_segments = 16
    node.mesh = mesh
    node.position = at
    node.rotation = rotation
    node.material_override = _metal_finish(color)
    add_child(node)

func _gable_face_mesh(width: float, height: float) -> ArrayMesh:
    var st := SurfaceTool.new()
    st.begin(Mesh.PRIMITIVE_TRIANGLES)
    st.add_vertex(Vector3(-width * 0.5, 0, 0))
    st.add_vertex(Vector3(0, height, 0))
    st.add_vertex(Vector3(width * 0.5, 0, 0))
    st.generate_normals()
    return st.commit()


func _garden_fence(house_pos: Vector3, road_side: float) -> void:
    # Low metal garden boundary with masonry piers and a vehicle/pedestrian gate.
    var fence_x: float = house_pos.x - road_side * 3.95
    var z_center: float = house_pos.z
    var pier_mat := _plaster_material(Color(0.68, 0.66, 0.59))
    var metal_mat := _metal_finish(Color(0.12, 0.18, 0.22))
    for z_offset in [-4.25, -2.35, 2.35, 4.25]:
        var pier := BoxMesh.new()
        pier.size = Vector3(0.34, 1.05, 0.34)
        var node := MeshInstance3D.new()
        node.name = "Słupek ogrodzenia"
        node.mesh = pier
        node.position = Vector3(fence_x, 0.53, z_center + z_offset)
        node.material_override = pier_mat
        add_child(node)
        var cap := SphereMesh.new()
        cap.radius = 0.22
        cap.height = 0.12
        var cap_node := MeshInstance3D.new()
        cap_node.mesh = cap
        cap_node.scale = Vector3(1.0, 0.55, 1.0)
        cap_node.position = Vector3(fence_x, 1.12, z_center + z_offset)
        cap_node.material_override = pier_mat
        add_child(cap_node)
    # Fence rails and narrow vertical pickets, leaving the central gate clear.
    for segment in [[-3.3, -2.35], [2.35, 3.3]]:
        var mid_z: float = z_center + (segment[0] + segment[1]) * 0.5
        var length: float = segment[1] - segment[0]
        for y in [0.42, 0.88]:
            var rail := BoxMesh.new()
            rail.size = Vector3(0.075, 0.065, length)
            var rail_node := MeshInstance3D.new()
            rail_node.mesh = rail
            rail_node.position = Vector3(fence_x, y, mid_z)
            rail_node.material_override = metal_mat
            add_child(rail_node)
        for picket_i in range(7):
            var picket := BoxMesh.new()
            picket.size = Vector3(0.055, 0.72, 0.055)
            var picket_node := MeshInstance3D.new()
            picket_node.mesh = picket
            picket_node.position = Vector3(fence_x, 0.66, z_center + segment[0] + 0.12 + float(picket_i) * (length - 0.24) / 6.0)
            picket_node.material_override = metal_mat
            add_child(picket_node)
    # Two-leaf gate with visible hinge posts and cross-bracing.
    for leaf_side in [-1.0, 1.0]:
        var leaf := Node3D.new()
        leaf.name = "Brama wjazdowa"
        leaf.position = Vector3(fence_x, 0, z_center + leaf_side * 1.0)
        add_child(leaf)
        for y in [0.42, 0.88]:
            var bar := BoxMesh.new()
            bar.size = Vector3(0.075, 0.065, 1.0)
            var bar_node := MeshInstance3D.new()
            bar_node.mesh = bar
            bar_node.position = Vector3(0, y, -leaf_side * 0.5)
            bar_node.material_override = metal_mat
            leaf.add_child(bar_node)
        for k in range(6):
            var bar := BoxMesh.new()
            bar.size = Vector3(0.055, 0.72, 0.055)
            var bar_node := MeshInstance3D.new()
            bar_node.mesh = bar
            bar_node.position = Vector3(0, 0.66, -leaf_side * (0.08 + float(k) * 0.16))
            bar_node.material_override = metal_mat
            leaf.add_child(bar_node)
    # Paved path links the gate to the front entrance without blocking gameplay.
    var path := BoxMesh.new()
    path.size = Vector3(1.1, 0.045, 4.2)
    var path_node := MeshInstance3D.new()
    path_node.mesh = path
    path_node.position = Vector3(fence_x + road_side * 1.65, 0.035, z_center - 4.2)
    path_node.material_override = _concrete_material()
    add_child(path_node)

func _house(pos: Vector3, color: Color) -> void:
    # Replace the low-poly placeholder GLBs with authored residential buildings:
    # layered plaster facade, real gable roof planes, deep window reveals,
    # gutters, entrance canopy and individually framed glazing.
    var house := Node3D.new()
    house.name = "Dom_Architektura_3D_" + str(int(abs(pos.z)))
    house.position = pos
    add_child(house)

    var plaster := StandardMaterial3D.new()
    plaster.albedo_color = color
    plaster.albedo_texture = load("res://assets/textures/plaster.svg")
    plaster.roughness = 0.88
    plaster.uv1_scale = Vector3(2.2, 2.2, 2.2)
    var trim := StandardMaterial3D.new()
    trim.albedo_color = Color(0.88, 0.86, 0.79)
    trim.roughness = 0.78
    var roof_mat := StandardMaterial3D.new()
    roof_mat.albedo_color = Color(0.19, 0.23, 0.28)
    roof_mat.albedo_texture = load("res://assets/textures/roof.svg")
    roof_mat.roughness = 0.76
    roof_mat.uv1_scale = Vector3(2.8, 2.8, 2.8)
    var dark_metal := StandardMaterial3D.new()
    dark_metal.albedo_color = Color(0.075, 0.095, 0.11)
    dark_metal.metallic = 0.68
    dark_metal.roughness = 0.34
    var glass := StandardMaterial3D.new()
    glass.albedo_color = Color(0.055, 0.16, 0.22)
    glass.metallic = 0.28
    glass.roughness = 0.16
    glass.metallic_specular = 0.82
    var warm_glass := StandardMaterial3D.new()
    warm_glass.albedo_color = Color(0.92, 0.62, 0.30)
    warm_glass.emission_enabled = true
    warm_glass.emission = Color(0.52, 0.22, 0.055)
    warm_glass.emission_energy_multiplier = 0.48
    warm_glass.roughness = 0.22

    var foundation := _box("Cokół domu", Vector3(0, 0.28, 0), Vector3(9.0, 0.56, 8.35), Color(0.36, 0.39, 0.40), house)
    foundation.material_override = trim
    var body_mesh := _box("Tynkowana bryła domu", Vector3(0, 2.95, 0), Vector3(8.65, 5.35, 7.95), color, house)
    body_mesh.material_override = plaster
    var belt := _box("Gzyms między kondygnacjami", Vector3(0, 3.42, -4.015), Vector3(8.7, 0.13, 0.12), trim.albedo_color, house)
    belt.material_override = trim
    var roof_left := _box("Połać dachu lewa", Vector3(-2.20, 5.90, 0), Vector3(5.45, 0.24, 8.55), Color.WHITE, house)
    roof_left.rotation.z = -0.56
    roof_left.material_override = roof_mat
    var roof_right := _box("Połać dachu prawa", Vector3(2.20, 5.90, 0), Vector3(5.45, 0.24, 8.55), Color.WHITE, house)
    roof_right.rotation.z = 0.56
    roof_right.material_override = roof_mat
    # Individual overlapping roof courses add real shingle depth and catch
    # warm edge highlights instead of leaving two featureless roof slabs.
    var tile_mats: Array[StandardMaterial3D] = []
    for tile_color in [Color(0.13, 0.17, 0.22), Color(0.17, 0.21, 0.26), Color(0.20, 0.23, 0.27)]:
        var tile_mat := StandardMaterial3D.new()
        tile_mat.albedo_color = tile_color
        tile_mat.roughness = 0.82
        tile_mat.metallic = 0.04
        tile_mats.append(tile_mat)
    for roof_side in [-1.0, 1.0]:
        var roof_angle := -0.56 if roof_side < 0.0 else 0.56
        var roof_center := Vector3(roof_side * 2.20, 5.90, 0)
        for course in range(8):
            var local_x := -2.35 + float(course) * 0.67
            for tile_index in range(7):
                var local_z := -3.55 + float(tile_index) * 1.18
                var tile := BoxMesh.new()
                tile.size = Vector3(0.64, 0.055, 1.12)
                var local_offset := Vector3(local_x, 0.145, local_z)
                var rotated_offset := Vector3(
                    local_offset.x * cos(roof_angle) - local_offset.y * sin(roof_angle),
                    local_offset.x * sin(roof_angle) + local_offset.y * cos(roof_angle),
                    local_offset.z
                )
                var tile_node := _box("Dachowka ceramiczna", roof_center + rotated_offset, tile.size, Color.WHITE, house)
                tile_node.rotation.z = roof_angle
                tile_node.material_override = tile_mats[(course + tile_index + int(roof_side)) % tile_mats.size()]
    var ridge := _box("Kalenica dachu", Vector3(0, 7.34, 0), Vector3(0.20, 0.20, 8.72), dark_metal.albedo_color, house)
    ridge.material_override = dark_metal
    for side in [-1.0, 1.0]:
        var fascia := _box("Deska okapowa", Vector3(side * 4.38, 4.78, 0), Vector3(0.16, 0.16, 8.62), trim.albedo_color, house)
        fascia.material_override = trim
        var gutter := _box("Rynna dachowa", Vector3(side * 4.43, 4.68, -0.05), Vector3(0.13, 0.13, 8.68), dark_metal.albedo_color, house)
        gutter.material_override = dark_metal
        var downpipe := _box("Rura spustowa", Vector3(side * 4.34, 2.42, -3.88), Vector3(0.075, 4.55, 0.075), dark_metal.albedo_color, house)
        downpipe.material_override = dark_metal

    # Street-facing facade: two full-height window bays, lintels and stone sills.
    for floor_y in [1.95, 4.12]:
        for window_x in [-2.45, 2.45]:
            var reveal := _box("Wneka okienna", Vector3(window_x, floor_y, -4.035), Vector3(1.82, 1.48, 0.13), Color(0.78, 0.77, 0.70), house)
            reveal.material_override = trim
            var pane := _box("Szklo okienne", Vector3(window_x, floor_y, -4.115), Vector3(1.52, 1.18, 0.045), Color.WHITE, house)
            pane.material_override = warm_glass if (int(abs(pos.z)) + int(window_x * 10.0)) % 3 == 0 else glass
            for frame_x in [-0.81, 0.81]:
                var jamb := _box("Rama okienna pionowa", Vector3(window_x + frame_x, floor_y, -4.16), Vector3(0.075, 1.34, 0.075), dark_metal.albedo_color, house)
                jamb.material_override = dark_metal
            for frame_y in [-0.64, 0.64]:
                var rail := _box("Rama okienna pozioma", Vector3(window_x, floor_y + frame_y, -4.16), Vector3(1.68, 0.075, 0.075), dark_metal.albedo_color, house)
                rail.material_override = dark_metal
            var mullion := _box("Szpros okienny", Vector3(window_x, floor_y, -4.18), Vector3(0.045, 1.20, 0.045), trim.albedo_color, house)
            mullion.material_override = trim
            var sill := _box("Parapet kamienny", Vector3(window_x, floor_y - 0.73, -4.19), Vector3(1.94, 0.11, 0.24), trim.albedo_color, house)
            sill.material_override = trim

    # Recessed entrance, glazed door, canopy and wall-mounted exterior lamp.
    var entry_reveal := _box("Obramowanie wejscia", Vector3(0, 1.34, -4.08), Vector3(1.48, 2.75, 0.18), trim.albedo_color, house)
    entry_reveal.material_override = trim
    var door := _box("Drzwi wejsciowe", Vector3(0, 1.27, -4.19), Vector3(1.12, 2.42, 0.055), Color.WHITE, house)
    door.material_override = glass
    var door_panel := _box("Panel drzwi", Vector3(0, 0.86, -4.225), Vector3(0.82, 0.82, 0.025), Color(0.08, 0.20, 0.25), house)
    door_panel.material_override = glass
    var handle := _box("Klamka drzwi", Vector3(0.39, 1.35, -4.25), Vector3(0.045, 0.34, 0.035), dark_metal.albedo_color, house)
    handle.material_override = dark_metal
    var canopy := _box("Daszek nad wejsciem", Vector3(0, 2.72, -4.48), Vector3(2.25, 0.14, 0.85), roof_mat.albedo_color, house)
    canopy.material_override = roof_mat
    for step in range(3):
        var stair := _box("Stopien wejściowy", Vector3(0, 0.10 + float(step) * 0.14, -4.55 - float(step) * 0.34), Vector3(2.0 - float(step) * 0.18, 0.20, 0.42), trim.albedo_color, house)
        stair.material_override = trim
    var porch_light := OmniLight3D.new()
    porch_light.position = Vector3(0, 2.42, -4.60)
    porch_light.light_color = Color(1.0, 0.72, 0.42)
    porch_light.light_energy = 0.32
    porch_light.omni_range = 4.0
    house.add_child(porch_light)

    # Side elevation details prevent the building from reading as a flat facade.
    for side in [-1.0, 1.0]:
        for window_z in [-2.1, 2.0]:
            var side_pane := _box("Okno boczne", Vector3(side * 4.36, 2.35, window_z), Vector3(0.045, 1.20, 1.55), Color.WHITE, house)
            side_pane.material_override = glass
            for bar_y in [1.72, 2.98]:
                var side_bar := _box("Podzial okna bocznego", Vector3(side * 4.40, bar_y, window_z), Vector3(0.07, 0.055, 1.62), dark_metal.albedo_color, house)
                side_bar.material_override = dark_metal

    # Chimney, roof vent stacks and discreet facade lighting.
    var chimney := _box("Kominek murowany", Vector3(2.55, 6.42, 1.65), Vector3(0.72, 1.55, 0.78), Color(0.40, 0.22, 0.18), house)
    chimney.material_override = _architectural_material(Color(0.40, 0.22, 0.18), "res://assets/textures/plaster.svg", 0.9)
    var chimney_cap := _box("Czapka komina", Vector3(2.55, 7.22, 1.65), Vector3(0.90, 0.12, 0.94), dark_metal.albedo_color, house)
    chimney_cap.material_override = dark_metal

    var body := StaticBody3D.new()
    body.name = "HouseCollision"
    body.position = pos + Vector3(0, 2.8, 0)
    var collision := CollisionShape3D.new()
    var shape := BoxShape3D.new()
    shape.size = Vector3(8.8, 6.4, 8.0)
    collision.shape = shape
    body.add_child(collision)
    add_child(body)

func _architectural_material(color: Color, texture_path: String, roughness: float) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    if ResourceLoader.exists(texture_path):
        material.albedo_texture = load(texture_path)
    material.roughness = roughness
    material.uv1_scale = Vector3(2.4, 2.4, 2.4)
    return material


func _spawn_glb(path: String, at: Vector3, model_scale: Vector3 = Vector3.ONE, parent: Node = null) -> Node3D:
    if not ResourceLoader.exists(path):
        push_warning("Brak modelu GLB: " + path)
        return null
    var packed := load(path) as PackedScene
    if packed == null:
        push_warning("Nie udało się zaimportować GLB jako PackedScene: " + path)
        return null
    var model := packed.instantiate() as Node3D
    if model == null:
        push_warning("GLB nie zawiera głównego Node3D: " + path)
        return null
    model.position = at
    model.scale = model_scale
    if parent == null:
        add_child(model)
    else:
        parent.add_child(model)
    return model

func _pole(pos: Vector3) -> void:
    var pole := MeshInstance3D.new()
    var cylinder := CylinderMesh.new()
    cylinder.top_radius = 0.12
    cylinder.bottom_radius = 0.2
    cylinder.height = 8.0
    pole.mesh = cylinder
    pole.position = pos + Vector3(0, 4, 0)
    var timber := StandardMaterial3D.new()
    timber.albedo_color = Color(0.28, 0.18, 0.11)
    timber.roughness = 0.94
    pole.material_override = timber
    add_child(pole)
    _box("Metalowa obejma słupa", pos + Vector3(0, 6.95, 0), Vector3(0.42, 0.12, 0.42), Color(0.24, 0.27, 0.29))
    _box("Poprzecznik energetyczny", pos + Vector3(0, 7.2, 0), Vector3(1.8, 0.14, 0.18), Color(0.22, 0.19, 0.16))
    var porcelain := StandardMaterial3D.new()
    porcelain.albedo_color = Color(0.78, 0.81, 0.79)
    porcelain.roughness = 0.35
    for insulator_x in [-0.72, 0.0, 0.72]:
        var insulator := MeshInstance3D.new()
        var insulator_mesh := CylinderMesh.new()
        insulator_mesh.top_radius = 0.09
        insulator_mesh.bottom_radius = 0.14
        insulator_mesh.height = 0.38
        insulator.mesh = insulator_mesh
        insulator.position = pos + Vector3(insulator_x, 7.46, 0)
        insulator.material_override = porcelain
        add_child(insulator)
        _box("Uchwyt kabla na poprzeczniku", pos + Vector3(insulator_x, 7.68, 0), Vector3(0.12, 0.08, 0.12), Color(0.18, 0.2, 0.22))
    var ladder_mat := StandardMaterial3D.new()
    ladder_mat.albedo_color = Color(0.2, 0.23, 0.26)
    ladder_mat.metallic = 0.72
    ladder_mat.roughness = 0.32
    for side in [-0.28, 0.28]:
        var rail := MeshInstance3D.new()
        var rail_mesh := BoxMesh.new()
        rail_mesh.size = Vector3(0.075, 7.25, 0.075)
        rail.mesh = rail_mesh
        rail.position = pos + Vector3(side, 3.68, 0.24)
        rail.material_override = ladder_mat
        add_child(rail)
    for rung in range(13):
        var step := MeshInstance3D.new()
        var step_mesh := CylinderMesh.new()
        step_mesh.top_radius = 0.035
        step_mesh.bottom_radius = 0.035
        step_mesh.height = 0.62
        step.mesh = step_mesh
        step.rotation.z = PI / 2.0
        step.position = pos + Vector3(0, 0.55 + float(rung) * 0.56, 0.24)
        step.material_override = ladder_mat
        add_child(step)

func _distribution_cabinet(pos: Vector3) -> void:
    _box("Fundament szafy FTTH", pos + Vector3(0, 0.13, 0), Vector3(1.12, 0.26, 0.84), Color(0.25, 0.28, 0.3))
    var cabinet_body := _box("Korpus szafy FTTH", pos + Vector3(0, 1.08, 0), Vector3(1.0, 1.78, 0.72), Color(0.48, 0.54, 0.58))
    cabinet_body.material_override = _cabinet_material()
    var cabinet_roof := _box("Daszek przeciwdeszczowy", pos + Vector3(0, 2.0, 0), Vector3(1.12, 0.12, 0.84), Color(0.29, 0.34, 0.38))
    cabinet_roof.material_override = _metal_finish(Color(0.29, 0.34, 0.38))
    var cabinet_door := _box("Drzwi szafy FTTH", pos + Vector3(0, 1.08, -0.38), Vector3(0.88, 1.58, 0.055), Color(0.22, 0.29, 0.34))
    cabinet_door.material_override = _metal_finish(Color(0.22, 0.29, 0.34))
    _box("Panel portów optycznych", pos + Vector3(0, 1.18, -0.415), Vector3(0.66, 0.42, 0.035), Color(0.035, 0.055, 0.07))
    for port in range(8):
        var px := -0.28 + float(port) * 0.08
        _box("Adapter SC/APC " + str(port + 1), pos + Vector3(px, 1.2, -0.44), Vector3(0.052, 0.075, 0.025), Color(0.05, 0.72, 0.28))
        _box("Osłona adaptera " + str(port + 1), pos + Vector3(px, 1.15, -0.455), Vector3(0.04, 0.025, 0.02), Color(0.11, 0.14, 0.16))
    _box("Tabliczka FiberNet", pos + Vector3(0, 1.78, -0.42), Vector3(0.56, 0.13, 0.025), Color(0.025, 0.24, 0.58))
    _box("Etykieta ostrzegawcza laser", pos + Vector3(-0.28, 0.48, -0.42), Vector3(0.22, 0.16, 0.025), Color(0.96, 0.72, 0.06))
    _box("Zamek szafy", pos + Vector3(0.34, 1.08, -0.43), Vector3(0.07, 0.16, 0.06), Color(0.72, 0.75, 0.77))
    for hinge_y in [0.48, 1.05, 1.68]:
        _box("Zawias drzwi", pos + Vector3(-0.45, hinge_y, -0.425), Vector3(0.055, 0.16, 0.075), Color(0.7, 0.73, 0.75))
    for vent in range(5):
        _box("Szczelina wentylacyjna", pos + Vector3(0.0, 0.62 + float(vent) * 0.075, -0.42), Vector3(0.38, 0.025, 0.025), Color(0.08, 0.11, 0.13))
    var led := MeshInstance3D.new()
    var led_mesh := SphereMesh.new()
    led_mesh.radius = 0.045
    led_mesh.height = 0.09
    led.mesh = led_mesh
    led.position = pos + Vector3(0.34, 1.72, -0.455)
    var led_mat := StandardMaterial3D.new()
    led_mat.albedo_color = Color(0.04, 0.95, 0.38)
    led_mat.emission_enabled = true
    led_mat.emission = Color(0.02, 0.8, 0.24)
    led_mat.emission_energy_multiplier = 1.6
    led.material_override = led_mat
    add_child(led)

func _cable(a: Vector3, b: Vector3, color: Color) -> void:
    var mesh_instance := MeshInstance3D.new()
    var cylinder := CylinderMesh.new()
    cylinder.top_radius = 0.035
    cylinder.bottom_radius = 0.035
    cylinder.height = a.distance_to(b)
    mesh_instance.mesh = cylinder
    mesh_instance.position = (a + b) * 0.5
    mesh_instance.look_at(b, Vector3.UP)
    mesh_instance.rotate_object_local(Vector3.RIGHT, PI / 2.0)
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mesh_instance.material_override = mat
    add_child(mesh_instance)

func _street_light(pos: Vector3) -> void:
    var pole_mat := StandardMaterial3D.new()
    pole_mat.albedo_color = Color(0.16, 0.19, 0.22)
    pole_mat.metallic = 0.72
    pole_mat.roughness = 0.3
    var pole := MeshInstance3D.new()
    var pole_mesh := CylinderMesh.new()
    pole_mesh.top_radius = 0.055
    pole_mesh.bottom_radius = 0.09
    pole_mesh.height = 5.8
    pole.mesh = pole_mesh
    pole.position = pos + Vector3(0, 2.9, 0)
    pole.material_override = pole_mat
    add_child(pole)
    _box("Wysięgnik latarni", pos + Vector3(0.38, 5.65, 0), Vector3(0.82, 0.07, 0.07), Color(0.16, 0.19, 0.22))
    var lamp := MeshInstance3D.new()
    var lamp_mesh := BoxMesh.new()
    lamp_mesh.size = Vector3(0.38, 0.12, 0.22)
    lamp.mesh = lamp_mesh
    lamp.position = pos + Vector3(0.78, 5.57, 0)
    var lamp_mat := StandardMaterial3D.new()
    lamp_mat.albedo_color = Color(0.95, 0.84, 0.58)
    lamp_mat.emission_enabled = true
    lamp_mat.emission = Color(0.9, 0.68, 0.35)
    lamp_mat.emission_energy_multiplier = 0.5
    lamp.material_override = lamp_mat
    add_child(lamp)

func _tree(pos: Vector3) -> void:
    # Native high-detail foliage replaces the visibly faceted imported crowns.
    var tree := Node3D.new()
    tree.name = "Modern_Landscape_Tree_%d_%d" % [int(pos.x), int(pos.z)]
    tree.position = pos
    add_child(tree)
    var trunk_mat := StandardMaterial3D.new()
    trunk_mat.albedo_color = Color(0.19, 0.12, 0.085)
    trunk_mat.roughness = 0.96
    var branch_mat := StandardMaterial3D.new()
    branch_mat.albedo_color = Color(0.27, 0.17, 0.11)
    branch_mat.roughness = 0.94
    var trunk_mesh := CylinderMesh.new()
    trunk_mesh.top_radius = 0.19
    trunk_mesh.bottom_radius = 0.38
    trunk_mesh.height = 5.2
    trunk_mesh.radial_segments = 20
    var trunk := MeshInstance3D.new()
    trunk.mesh = trunk_mesh
    trunk.position.y = 2.6
    trunk.material_override = trunk_mat
    tree.add_child(trunk)
    var leaf_palette: Array[Color] = [
        Color(0.12, 0.24, 0.09), Color(0.18, 0.30, 0.11),
        Color(0.24, 0.34, 0.13), Color(0.31, 0.37, 0.16)
    ]
    for branch_index in range(6):
        var angle: float = TAU * float(branch_index) / 6.0 + float(int(abs(pos.x * 3.0))) * 0.31
        var direction := Vector3(cos(angle) * 1.45, 1.05, sin(angle) * 1.45)
        var branch_mesh := CylinderMesh.new()
        branch_mesh.top_radius = 0.045
        branch_mesh.bottom_radius = 0.14
        branch_mesh.height = direction.length()
        branch_mesh.radial_segments = 12
        var branch := MeshInstance3D.new()
        branch.mesh = branch_mesh
        branch.position = Vector3(0, 2.5 + float(branch_index % 3) * 0.7, 0) + direction * 0.5
        branch.quaternion = Quaternion(Vector3.UP, direction.normalized())
        branch.material_override = branch_mat
        tree.add_child(branch)
    for cluster in range(17):
        var angle: float = float(cluster) * 2.399963 + float(int(pos.z)) * 0.07
        var ring: float = 0.65 + float(cluster % 4) * 0.28
        var crown := SphereMesh.new()
        crown.radial_segments = 32
        crown.rings = 20
        crown.radius = 1.0
        crown.height = 1.8
        var foliage := MeshInstance3D.new()
        foliage.mesh = crown
        foliage.position = Vector3(cos(angle) * ring, 4.65 + float((cluster * 3) % 5) * 0.34, sin(angle) * ring)
        foliage.scale = Vector3(1.0 + float(cluster % 3) * 0.12, 0.9 + float(cluster % 2) * 0.16, 1.0 + float((cluster + 1) % 3) * 0.10)
        var leaf_mat := StandardMaterial3D.new()
        leaf_mat.albedo_color = leaf_palette[cluster % leaf_palette.size()]
        leaf_mat.roughness = 0.98
        foliage.material_override = leaf_mat
        tree.add_child(foliage)

func _van(pos: Vector3) -> void:
    _box("Podwozie busa", pos + Vector3(0, 0.72, 0), Vector3(2.16, 0.58, 4.45), Color(0.12, 0.14, 0.16))
    _box("Nadwozie busa FiberNet", pos + Vector3(0, 1.55, 0.05), Vector3(2.22, 1.55, 4.38), Color(0.91, 0.93, 0.94))
    _box("Maska busa", pos + Vector3(0, 1.15, -1.72), Vector3(2.12, 0.52, 1.05), Color(0.86, 0.89, 0.91))
    _box("Przednia szyba", pos + Vector3(0, 1.93, -2.16), Vector3(1.78, 0.72, 0.055), Color(0.055, 0.13, 0.19))
    _box("Zderzak przedni", pos + Vector3(0, 0.72, -2.27), Vector3(2.18, 0.24, 0.18), Color(0.19, 0.21, 0.23))
    _box("Pas niebieski FiberNet", pos + Vector3(1.125, 1.35, 0.1), Vector3(0.035, 0.42, 2.65), Color(0.025, 0.31, 0.78))
    _box("Logo boczne FiberNet", pos + Vector3(1.15, 1.72, 0.1), Vector3(0.04, 0.28, 1.25), Color(0.04, 0.42, 0.92))
    _box("Tylne drzwi busa", pos + Vector3(0, 1.58, 2.27), Vector3(1.7, 1.35, 0.05), Color(0.78, 0.82, 0.84))
    for wheel_z in [-1.48, 1.48]:
        for side in [-1.12, 1.12]:
            var wheel := MeshInstance3D.new()
            var wheel_mesh := CylinderMesh.new()
            wheel_mesh.top_radius = 0.43
            wheel_mesh.bottom_radius = 0.43
            wheel_mesh.height = 0.22
            wheel.mesh = wheel_mesh
            wheel.position = pos + Vector3(side, 0.52, wheel_z)
            wheel.rotation.z = PI / 2.0
            var rubber := StandardMaterial3D.new()
            rubber.albedo_color = Color(0.035, 0.04, 0.045)
            rubber.roughness = 0.96
            wheel.material_override = rubber
            add_child(wheel)
            var hub := MeshInstance3D.new()
            var hub_mesh := CylinderMesh.new()
            hub_mesh.top_radius = 0.19
            hub_mesh.bottom_radius = 0.19
            hub_mesh.height = 0.235
            hub.mesh = hub_mesh
            hub.position = wheel.position
            hub.rotation.z = PI / 2.0
            var metal := StandardMaterial3D.new()
            metal.albedo_color = Color(0.62, 0.66, 0.7)
            metal.metallic = 0.82
            metal.roughness = 0.28
            hub.material_override = metal
            add_child(hub)
    for light_x in [-0.78, 0.78]:
        _box("Reflektor przedni", pos + Vector3(light_x, 1.18, -2.245), Vector3(0.34, 0.18, 0.035), Color(0.92, 0.88, 0.67))
        _box("Lampa tylna", pos + Vector3(light_x, 1.08, 2.26), Vector3(0.22, 0.48, 0.035), Color(0.72, 0.055, 0.035))

    # Roof rack and secured extension ladder
    var rack_metal := StandardMaterial3D.new()
    rack_metal.albedo_color = Color(0.16, 0.19, 0.22)
    rack_metal.metallic = 0.78
    rack_metal.roughness = 0.32
    for rack_z in [-1.35, 1.35]:
        _box("Belka bagażnika dachowego", pos + Vector3(0, 2.42, rack_z), Vector3(1.95, 0.09, 0.12), Color(0.16, 0.19, 0.22))
    for rail_x in [-0.72, 0.72]:
        _box("Podłużnica drabiny dachowej", pos + Vector3(rail_x, 2.58, 0), Vector3(0.075, 0.12, 3.75), Color(0.68, 0.72, 0.75))
    for rung_id in range(9):
        _box("Szczebel drabiny dachowej", pos + Vector3(0, 2.58, -1.62 + float(rung_id) * 0.405), Vector3(1.38, 0.075, 0.07), Color(0.72, 0.75, 0.77))
    for clamp_z in [-1.18, 1.18]:
        _box("Uchwyt transportowy drabiny", pos + Vector3(0, 2.68, clamp_z), Vector3(1.52, 0.07, 0.12), Color(0.14, 0.17, 0.2))

    # Rear-mounted fiber cable reel with flanges and central axle
    var reel := MeshInstance3D.new()
    var reel_mesh := CylinderMesh.new()
    reel_mesh.top_radius = 0.42
    reel_mesh.bottom_radius = 0.42
    reel_mesh.height = 0.34
    reel.mesh = reel_mesh
    reel.position = pos + Vector3(0, 1.25, 2.53)
    reel.rotation.x = PI / 2.0
    var reel_mat := StandardMaterial3D.new()
    reel_mat.albedo_color = Color(0.12, 0.16, 0.2)
    reel_mat.roughness = 0.76
    reel.material_override = reel_mat
    add_child(reel)
    for flange_z in [2.34, 2.72]:
        var flange := MeshInstance3D.new()
        var flange_mesh := CylinderMesh.new()
        flange_mesh.top_radius = 0.48
        flange_mesh.bottom_radius = 0.48
        flange_mesh.height = 0.055
        flange.mesh = flange_mesh
        flange.position = pos + Vector3(0, 1.25, flange_z)
        flange.rotation.x = PI / 2.0
        flange.material_override = rack_metal
        add_child(flange)
    var axle := MeshInstance3D.new()
    var axle_mesh := CylinderMesh.new()
    axle_mesh.top_radius = 0.09
    axle_mesh.bottom_radius = 0.09
    axle_mesh.height = 0.52
    axle.mesh = axle_mesh
    axle.position = reel.position
    axle.rotation.x = PI / 2.0
    axle.material_override = rack_metal
    add_child(axle)

    # Warning beacons and side equipment cases
    for beacon_x in [-0.58, 0.58]:
        var beacon := MeshInstance3D.new()
        var beacon_mesh := CylinderMesh.new()
        beacon_mesh.top_radius = 0.11
        beacon_mesh.bottom_radius = 0.15
        beacon_mesh.height = 0.18
        beacon.mesh = beacon_mesh
        beacon.position = pos + Vector3(beacon_x, 2.36, -1.48)
        var beacon_mat := StandardMaterial3D.new()
        beacon_mat.albedo_color = Color(1.0, 0.34, 0.025)
        beacon_mat.emission_enabled = true
        beacon_mat.emission = Color(0.9, 0.16, 0.01)
        beacon_mat.emission_energy_multiplier = 0.8
        beacon.material_override = beacon_mat
        add_child(beacon)
    _box("Skrzynia sprzętu pomiarowego", pos + Vector3(1.18, 0.92, 0.78), Vector3(0.18, 0.58, 0.88), Color(0.12, 0.19, 0.25))
    _box("Pokrywa skrzyni pomiarowej", pos + Vector3(1.19, 1.23, 0.78), Vector3(0.2, 0.08, 0.9), Color(0.22, 0.3, 0.36))
    _box("Oznaczenie OTDR", pos + Vector3(1.3, 1.0, 0.78), Vector3(0.025, 0.18, 0.42), Color(0.04, 0.42, 0.82))

func _fusion_splicer(pos: Vector3) -> void:
    var case_mat := StandardMaterial3D.new()
    case_mat.albedo_color = Color(0.13, 0.18, 0.23)
    case_mat.roughness = 0.62
    var body := _box("Spawarka światłowodowa", pos + Vector3(0, 0.34, 0), Vector3(0.62, 0.2, 0.42), Color(0.14, 0.2, 0.25))
    var screen := _box("Ekran spawarki", pos + Vector3(0, 0.49, -0.12), Vector3(0.42, 0.025, 0.19), Color(0.035, 0.22, 0.28))
    screen.rotation.x = -0.18
    _box("Pokrywa spawarki", pos + Vector3(0, 0.62, 0.02), Vector3(0.58, 0.045, 0.28), Color(0.18, 0.24, 0.29))
    _box("Osłona piecyka grzewczego", pos + Vector3(0, 0.43, 0.25), Vector3(0.32, 0.12, 0.08), Color(0.24, 0.29, 0.32))
    for fiber_id in range(4):
        _box("Włókno w uchwycie spawarki", pos + Vector3(-0.2 + float(fiber_id) * 0.13, 0.48, 0.12), Vector3(0.1, 0.025, 0.025), Color(0.96, 0.68, 0.12) if fiber_id % 2 == 0 else Color(0.12, 0.68, 0.9))
    _box("Walizka spawarki", pos + Vector3(0, 0.12, 0.58), Vector3(0.82, 0.22, 0.58), Color(0.08, 0.12, 0.16))
    _box("Uchwyt walizki", pos + Vector3(0, 0.27, 0.58), Vector3(0.28, 0.05, 0.08), Color(0.25, 0.29, 0.31))

func _otdr_meter(pos: Vector3) -> void:
    _box("Reflektometr OTDR", pos + Vector3(0, 0.22, 0), Vector3(0.34, 0.46, 0.12), Color(0.12, 0.18, 0.22))
    _box("Wyświetlacz OTDR", pos + Vector3(0, 0.29, -0.067), Vector3(0.25, 0.18, 0.018), Color(0.035, 0.34, 0.38))
    _box("Przycisk testu OTDR", pos + Vector3(0.11, 0.09, -0.075), Vector3(0.055, 0.045, 0.025), Color(0.08, 0.78, 0.42))
    _box("Złącze optyczne OTDR", pos + Vector3(0, 0.12, 0.075), Vector3(0.1, 0.08, 0.055), Color(0.06, 0.55, 0.25))

func _mission_marker() -> void:
    mission_marker = MeshInstance3D.new()
    var ring := CylinderMesh.new()
    ring.top_radius = 1.45
    ring.bottom_radius = 1.45
    ring.height = 0.045
    mission_marker.mesh = ring
    mission_marker.position = mission_pole + Vector3(0, 0.06, 0)
    var marker_material := StandardMaterial3D.new()
    marker_material.albedo_color = Color(0.05, 0.72, 1.0, 0.8)
    marker_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    marker_material.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    mission_marker.material_override = marker_material
    add_child(mission_marker)

func _create_player() -> void:
    player = FiberPlayer.new()
    player.set_script(PLAYER_SCRIPT)
    var collision := CollisionShape3D.new()
    var shape := CapsuleShape3D.new()
    shape.radius = 0.38
    shape.height = 2.0
    collision.shape = shape
    collision.position.y = 1.0
    player.add_child(collision)

    var pivot := Node3D.new()
    pivot.name = "CameraPivot"
    pivot.position.y = 2.4
    player.add_child(pivot)
    var camera := Camera3D.new()
    camera.position = Vector3(0, 1.15, 7.8)
    camera.rotation_degrees.x = -10
    camera.fov = 72.0
    camera.current = true
    pivot.add_child(camera)
    player.position = Vector3(0, 0, 12)
    add_child(player)

func _create_hud() -> void:
    var layer := CanvasLayer.new()
    add_child(layer)
    var panel := PanelContainer.new()
    panel.position = Vector2(18, 16)
    panel.custom_minimum_size = Vector2(330, 116)
    panel.add_theme_stylebox_override("panel", _modern_panel_style(Color(0.018, 0.035, 0.055, 0.88), Color(0.22, 0.56, 0.76, 0.72), 14))
    layer.add_child(panel)
    var info := VBoxContainer.new()
    panel.add_child(info)
    var title := Label.new()
    title.text = "FIBER EMPIRE  |  FIBERNET"
    title.add_theme_font_size_override("font_size", 22)
    info.add_child(title)
    stats_label = Label.new()
    stats_label.add_theme_font_size_override("font_size", 15)
    info.add_child(stats_label)
    var quest_panel := PanelContainer.new()
    quest_panel.position = Vector2(18, 142)
    quest_panel.custom_minimum_size = Vector2(470, 112)
    var quest_style := StyleBoxFlat.new()
    quest_style.bg_color = Color(0.018, 0.035, 0.055, 0.91)
    quest_style.border_color = Color(0.12, 0.56, 0.88, 0.88)
    quest_style.set_border_width_all(1)
    quest_style.set_corner_radius_all(14)
    quest_style.content_margin_left = 16
    quest_style.content_margin_right = 16
    quest_style.content_margin_top = 10
    quest_style.content_margin_bottom = 10
    quest_panel.add_theme_stylebox_override("panel", quest_style)
    layer.add_child(quest_panel)
    mission_label = Label.new()
    mission_label.name = "QuestInstructions"
    mission_label.text = "ZADANIE 01  •  Rozbudowa sieci w Nowej Wsi\nPodejdź do oznaczonego słupa i wybierz INTERAKCJA."
    mission_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    mission_label.add_theme_font_size_override("font_size", 17)
    mission_label.add_theme_color_override("font_color", Color(0.94, 0.97, 1.0))
    quest_panel.add_child(mission_label)

    status_label = Label.new()
    status_label.text = "WASD / joystick: ruch    •    przeciągnij ekran: kamera"
    status_label.set_anchors_preset(Control.PRESET_BOTTOM_WIDE)
    status_label.position = Vector2(18, -48)
    status_label.add_theme_font_size_override("font_size", 16)
    layer.add_child(status_label)

    var stick = STICK_SCRIPT.new()
    stick.set_anchors_preset(Control.PRESET_BOTTOM_LEFT)
    stick.position = Vector2(24, -190)
    stick.custom_minimum_size = Vector2(160, 160)
    stick.moved.connect(player.set_move_stick)
    layer.add_child(stick)

    var climb_button := Button.new()
    climb_button.text = "WSPINAJ SIĘ"
    climb_button.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
    climb_button.position = Vector2(-190, -255)
    climb_button.custom_minimum_size = Vector2(170, 58)
    climb_button.pressed.connect(_on_climb)
    _style_hud_button(climb_button, false)
    layer.add_child(climb_button)

    var interact_button := Button.new()
    interact_button.text = "INTERAKCJA"
    interact_button.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
    interact_button.position = Vector2(-190, -105)
    interact_button.custom_minimum_size = Vector2(170, 64)
    interact_button.pressed.connect(_on_interact)
    _style_hud_button(interact_button, true)
    layer.add_child(interact_button)

    contract_button = Button.new()
    contract_button.text = "NOWE ZLECENIE"
    contract_button.set_anchors_preset(Control.PRESET_TOP_RIGHT)
    contract_button.position = Vector2(-210, 18)
    contract_button.custom_minimum_size = Vector2(190, 54)
    contract_button.pressed.connect(_on_contract_button)
    _style_hud_button(contract_button, true)
    layer.add_child(contract_button)

    var repair_button := Button.new()
    repair_button.text = "ZGŁOSZENIE AWARII"
    repair_button.set_anchors_preset(Control.PRESET_TOP_RIGHT)
    repair_button.position = Vector2(-210, 138)
    repair_button.custom_minimum_size = Vector2(190, 48)
    repair_button.pressed.connect(_on_repair_button)
    _style_hud_button(repair_button, false)
    layer.add_child(repair_button)

    var company_button := Button.new()
    company_button.text = "FIRMA"
    company_button.set_anchors_preset(Control.PRESET_TOP_RIGHT)
    company_button.position = Vector2(-210, 82)
    company_button.custom_minimum_size = Vector2(190, 48)
    company_button.pressed.connect(_toggle_company_panel)
    _style_hud_button(company_button, false)
    layer.add_child(company_button)

    company_panel = PanelContainer.new()
    company_panel.set_anchors_preset(Control.PRESET_CENTER)
    company_panel.position = Vector2(-230, -190)
    company_panel.custom_minimum_size = Vector2(460, 680)
    company_panel.add_theme_stylebox_override("panel", _modern_panel_style(Color(0.012, 0.026, 0.043, 0.97), Color(0.10, 0.42, 0.64, 0.92), 18))
    company_panel.visible = false
    layer.add_child(company_panel)
    var company_scroll := ScrollContainer.new()
    company_scroll.custom_minimum_size = Vector2(440, 660)
    company_panel.add_child(company_scroll)
    var company_box := VBoxContainer.new()
    company_box.add_theme_constant_override("separation", 8)
    company_scroll.add_child(company_box)
    var company_title := Label.new()
    company_title.text = "ZARZĄDZANIE FIBERNET"
    company_title.add_theme_font_size_override("font_size", 22)
    company_box.add_child(company_title)
    company_info = Label.new()
    company_box.add_child(company_info)
    var cabinet_buy := Button.new()
    cabinet_buy.text = "ZBUDUJ SZAFĘ FTTH  •  3 500 zł"
    cabinet_buy.pressed.connect(_buy_cabinet)
    company_box.add_child(cabinet_buy)
    var employee_buy := Button.new()
    employee_buy.text = "ZATRUDNIJ MONTERA  •  5 000 zł"
    employee_buy.pressed.connect(_hire_employee)
    company_box.add_child(employee_buy)
    var van_buy := Button.new()
    van_buy.text = "ULEPSZ FLOTĘ  •  7 500 zł"
    van_buy.pressed.connect(_upgrade_fleet)
    company_box.add_child(van_buy)
    var hq_buy := Button.new()
    hq_buy.text = "ZBUDUJ CENTRALĘ  •  15 000 zł"
    hq_buy.pressed.connect(_build_headquarters)
    company_box.add_child(hq_buy)
    var olt_buy := Button.new()
    olt_buy.text = "ROZBUDUJ OLT  •  12 000 zł / poziom"
    olt_buy.pressed.connect(_upgrade_olt)
    company_box.add_child(olt_buy)
    var package_title := Label.new()
    package_title.text = "PAKIETY DLA NOWYCH ABONENTÓW"
    company_box.add_child(package_title)
    for package_id in range(PACKAGE_NAMES.size()):
        var package_button := Button.new()
        package_button.text = PACKAGE_NAMES[package_id] + "  •  " + str(PACKAGE_PRICES[package_id]) + " zł/mies."
        package_button.pressed.connect(_select_package.bind(package_id))
        company_box.add_child(package_button)
    var city_title := Label.new()
    city_title.text = "MAPA FIRMY — MIASTA I SIEDZIBY"
    company_box.add_child(city_title)
    for city_id in range(CITY_NAMES.size()):
        var city_button := Button.new()
        city_button.text = CITY_NAMES[city_id] + " — PODRÓŻ"
        city_button.pressed.connect(_travel_to_city.bind(city_id))
        company_box.add_child(city_button)
        var hq_button := Button.new()
        hq_button.text = "PRZENIEŚ CENTRALĘ: " + CITY_NAMES[city_id] + " (" + str(HQ_MOVE_COSTS[city_id]) + " zł)"
        hq_button.pressed.connect(_relocate_headquarters.bind(city_id))
        company_box.add_child(hq_button)
        if city_id > 0:
            var unlock_button := Button.new()
            unlock_button.text = "ODBLOKUJ " + CITY_NAMES[city_id] + " — " + str(CITY_UNLOCK_COSTS[city_id]) + " zł / " + str(CITY_UNLOCK_CUSTOMERS[city_id]) + " klientów"
            unlock_button.pressed.connect(_unlock_city.bind(city_id))
            company_box.add_child(unlock_button)
    var mission_title := Label.new()
    mission_title.text = "MISJE ROZWOJOWE"
    company_box.add_child(mission_title)
    var mission_names := ["Podłącz 20 abonentów — premia 5 000 zł", "Zbuduj 2 szafy FTTH — premia 6 000 zł", "Rozbuduj OLT do poziomu 1 — premia 8 000 zł"]
    growth_mission_buttons.clear()
    for mission_id in range(mission_names.size()):
        var growth_button := Button.new()
        growth_button.text = ("✓ ODEBRANO: " if growth_missions_claimed[mission_id] else "ODBIERZ: ") + mission_names[mission_id]
        growth_button.pressed.connect(_claim_growth_mission.bind(mission_id))
        company_box.add_child(growth_button)
        growth_mission_buttons.append(growth_button)
    var close_company := Button.new()
    close_company.text = "ZAMKNIJ"
    close_company.pressed.connect(func(): company_panel.visible = false)
    company_box.add_child(close_company)
    for company_control in company_box.get_children():
        if company_control is Button:
            _style_hud_button(company_control as Button, company_control == cabinet_buy)

    var sprint_button := Button.new()
    sprint_button.text = "BIEG"
    sprint_button.set_anchors_preset(Control.PRESET_BOTTOM_RIGHT)
    sprint_button.position = Vector2(-190, -180)
    sprint_button.custom_minimum_size = Vector2(170, 58)
    sprint_button.toggle_mode = true
    sprint_button.toggled.connect(func(value: bool): player.set_sprint(value))
    _style_hud_button(sprint_button, false)
    layer.add_child(sprint_button)

func _modern_panel_style(background_color: Color, edge_color: Color, radius: int = 14) -> StyleBoxFlat:
    var style := StyleBoxFlat.new()
    style.bg_color = background_color
    style.border_color = edge_color
    style.set_border_width_all(1)
    style.set_corner_radius_all(radius)
    style.content_margin_left = 16
    style.content_margin_right = 16
    style.content_margin_top = 12
    style.content_margin_bottom = 12
    return style


func _style_hud_button(button: Button, primary: bool) -> void:
    button.add_theme_font_size_override("font_size", 15)
    button.add_theme_color_override("font_color", Color(0.91, 0.96, 1.0))
    button.add_theme_color_override("font_hover_color", Color.WHITE)
    button.add_theme_color_override("font_pressed_color", Color.WHITE)
    var normal := StyleBoxFlat.new()
    normal.bg_color = Color(0.025, 0.22, 0.36, 0.94) if primary else Color(0.025, 0.055, 0.085, 0.88)
    normal.border_color = Color(0.10, 0.57, 0.88, 0.92) if primary else Color(0.25, 0.40, 0.52, 0.62)
    normal.set_border_width_all(1)
    normal.set_corner_radius_all(10)
    normal.content_margin_left = 14
    normal.content_margin_right = 14
    normal.content_margin_top = 9
    normal.content_margin_bottom = 9
    var hover := normal.duplicate() as StyleBoxFlat
    hover.bg_color = Color(0.035, 0.34, 0.53, 0.98) if primary else Color(0.055, 0.13, 0.19, 0.98)
    hover.border_color = Color(0.24, 0.72, 1.0, 1.0)
    var pressed := hover.duplicate() as StyleBoxFlat
    pressed.bg_color = Color(0.018, 0.16, 0.27, 1.0)
    button.add_theme_stylebox_override("normal", normal)
    button.add_theme_stylebox_override("hover", hover)
    button.add_theme_stylebox_override("pressed", pressed)
    button.add_theme_stylebox_override("focus", hover)


func _on_interact() -> void:
    if repair_active:
        _on_repair_interact()
        return
    if mission_done:
        _on_side_contract_interact()
        return
    var distance := Vector2(player.global_position.x - mission_target.x, player.global_position.z - mission_target.z).length()
    if distance > 4.0:
        status_label.text = "Podejdź bliżej do oznaczonego słupa. Odległość: " + str(snapped(distance, 0.1)) + " m"
        return
    player.play_work_animation("mission")

    match mission_stage:
        0:
            mission_stage = 1
            _box("Skrzynka narzędziowa", mission_pole + Vector3(1.0, 0.32, 0.7), Vector3(0.75, 0.55, 0.48), Color(0.12, 0.16, 0.2))
            _box("Stożek BHP", mission_pole + Vector3(-0.9, 0.38, 0.9), Vector3(0.42, 0.72, 0.42), Color(0.95, 0.28, 0.035))
            mission_label.text = "ETAP 1/3  •  Stanowisko przygotowane\\nSprawdź słup i przygotuj osprzęt do montażu."
            status_label.text = "Rozłożono sprzęt monterski przy słupie."
        1:
            mission_stage = 2
            _box("Uchwyt kabla", mission_pole + Vector3(0, 5.8, 0.28), Vector3(0.9, 0.16, 0.42), Color(0.28, 0.3, 0.33))
            _box("Puszka zapasu kabla", mission_pole + Vector3(0.62, 6.2, 0.25), Vector3(0.55, 0.42, 0.32), Color(0.16, 0.2, 0.24))
            mission_label.text = "ETAP 2/3  •  Montaż osprzętu\\nZamocuj uchwyty i przygotuj tor kabla."
            status_label.text = "Uchwyty i osprzęt zostały zamontowane."
        2:
            if not player.is_climbing():
                status_label.text = "Najpierw wejdź na słup przyciskiem WSPINAJ SIĘ."
                return
            mission_stage = 3
            mission_label.text = "ETAP 3/3  •  Wciąganie kabla\\nOdcinek światłowodu został rozwieszony."
            status_label.text = "Kabel światłowodowy zamocowany na słupie!"
            _cable(mission_pole + Vector3(0, 7.0, 0), Vector3(5.8, 7.0, -17.0), Color(0.04, 0.04, 0.045))
            money += 850
            player.finish_climb()
            mission_stage = 3
            mission_target = mission_house
            mission_marker.position = mission_house + Vector3(0, 0.06, -3.2)
            mission_label.text = "NOWE ZLECENIE  •  Przyłącze domowe\\nPrzejdź do domu oznaczonego niebieskim znacznikiem."
            status_label.text = "Odcinek magistralny gotowy. Czas wykonać przyłącze do budynku."
            _cable(mission_pole + Vector3(0, 7.0, 0), mission_house + Vector3(0, 5.2, -3.2), Color(0.035, 0.035, 0.04))
        3:
            _box("Terminal ONT", mission_house + Vector3(0.0, 1.65, -3.42), Vector3(0.42, 0.55, 0.16), Color(0.78, 0.82, 0.86))
            _box("Kontrolka ONT", mission_house + Vector3(0.0, 1.72, -3.52), Vector3(0.12, 0.08, 0.025), Color(0.1, 0.9, 0.38))
            mission_stage = 4
            mission_label.text = "ETAP 2/2  •  Aktywacja ONT\\nUrządzenie abonenckie zamontowane. Zakończ instalację."
            status_label.text = "ONT zamontowany. Sprawdź połączenie i zakończ zlecenie."
        4:
            mission_done = true
            mission_marker.visible = false
            customers += 1
            package_customers[selected_package] += 1
            money += 450
            mission_label.text = "ZLECENIE UKOŃCZONE  ✓\\nKlient podłączony do FiberNet! +450 zł"
            status_label.text = "Nowy abonent aktywny. Przychody firmy wzrosły."
        _:
            status_label.text = "Zlecenie wykonane. Kolejne kontrakty wkrótce!"
    _save_game()
    _refresh_hud()

func _refresh_hud() -> void:
    if stats_label != null:
        stats_label.text = str(money) + " zł     •     " + str(customers) + " klientów     •     Sieć FTTH"
    _update_mission_guidance()

func _update_mission_guidance() -> void:
    if mission_label == null:
        return
    if repair_active:
        if repair_stage == 0:
            mission_label.text = "ZGŁOSZENIE AWARII  •  ETAP 1/3\nPodejdź do domu klienta. Użyj INTERAKCJA, aby sprawdzić ONT."
        elif repair_stage == 1:
            mission_label.text = "ZGŁOSZENIE AWARII  •  ETAP 2/3\nPodejdź do słupa, naciśnij WSPINAJ SIĘ, a na górze wybierz INTERAKCJA."
        else:
            mission_label.text = "ZGŁOSZENIE AWARII  •  ETAP 3/3\nWróć do domu klienta i wykonaj test końcowy przez INTERAKCJA."
        return
    if side_contract_active:
        mission_label.text = "KONTRAKT FTTH  •  ETAP " + str(side_contract_stage + 1) + "/4\n" + ["Podejdź do szafy i przygotuj port (INTERAKCJA).", "Podejdź do słupa, wejdź na górę i wykonaj spaw.", "Przejdź do domu klienta i zamontuj ONT.", "Wykonaj pomiar końcowy i aktywuj usługę."][clampi(side_contract_stage, 0, 3)]
        return
    if mission_done:
        mission_label.text = "PIERWSZE ZLECENIE UKOŃCZONE  ✓\nMożesz rozwijać firmę lub przyjąć NOWE ZLECENIE."
        return
    match mission_stage:
        0:
            mission_label.text = "ZADANIE 01  •  ETAP 1/5\nPodejdź do niebieskiego znacznika przy słupie i wybierz INTERAKCJA."
        1:
            mission_label.text = "ZADANIE 01  •  ETAP 2/5\nStanowisko gotowe. Przy słupie wybierz INTERAKCJA, aby zamontować osprzęt."
        2:
            mission_label.text = "ZADANIE 01  •  ETAP 3/5\nPodejdź do drabiny i naciśnij WSPINAJ SIĘ. Na górze wybierz INTERAKCJA, aby wciągnąć kabel."
        3:
            mission_label.text = "ZADANIE 01  •  ETAP 4/5\nPrzejdź do domu oznaczonego znacznikiem. Użyj INTERAKCJA, aby zamontować ONT."
        4:
            mission_label.text = "ZADANIE 01  •  ETAP 5/5\nONT zamontowany. Użyj INTERAKCJA, aby wykonać test i zakończyć instalację."
    if company_info != null:
        company_info.text = "Kapitał: " + str(money) + " zł\\nMiasto: " + CITY_NAMES[current_city] + " | Centrala: " + CITY_NAMES[headquarters_city] + "\\nOdblokowane miasta: " + str(int(unlocked_cities[0]) + int(unlocked_cities[1]) + int(unlocked_cities[2])) + "/" + str(CITY_NAMES.size()) + "\\nAbonenci: " + str(customers) + "\\n300 Mb/s: " + str(package_customers[0]) + " | 600 Mb/s: " + str(package_customers[1]) + "\\n1 Gb/s: " + str(package_customers[2]) + " | 2.5 Gb/s: " + str(package_customers[3]) + "\\nNowy klient: " + PACKAGE_NAMES[selected_package] + " — " + str(PACKAGE_PRICES[selected_package]) + " zł/mies.\\nSzafy FTTH: " + str(cabinet_count) + " | Monterzy: " + str(employee_count) + "\\nFlota: " + str(fleet_level) + " | OLT: " + str(olt_level) + "\\nPrzychód operacyjny: " + str(_passive_income_per_minute()) + " zł/min gry"
func _save_game() -> void:
    var save := ConfigFile.new()
    save.set_value("company", "money", money)
    save.set_value("company", "customers", customers)
    save.set_value("mission", "stage", mission_stage)
    save.set_value("mission", "done", mission_done)
    save.set_value("contracts", "index", contract_index)
    save.set_value("contracts", "active", side_contract_active)
    save.set_value("contracts", "stage", side_contract_stage)
    save.set_value("company", "cabinets", cabinet_count)
    save.set_value("company", "employees", employee_count)
    save.set_value("company", "fleet_level", fleet_level)
    save.set_value("company", "olt_level", olt_level)
    save.set_value("company", "headquarters_built", headquarters_built)
    save.set_value("company", "headquarters_city", headquarters_city)
    save.set_value("company", "current_city", current_city)
    save.set_value("company", "unlocked_cities", unlocked_cities)
    save.set_value("company", "growth_missions_claimed", growth_missions_claimed)
    save.set_value("company", "selected_package", selected_package)
    save.set_value("company", "package_customers", package_customers)
    save.set_value("repairs", "active", repair_active)
    save.set_value("repairs", "stage", repair_stage)
    save.set_value("repairs", "house_z", repair_house.z)
    save.set_value("repairs", "pole_z", repair_pole.z)
    save.save("user://fiber_empire_save.cfg")

func _load_game() -> void:
    var save := ConfigFile.new()
    if save.load("user://fiber_empire_save.cfg") != OK:
        return
    money = int(save.get_value("company", "money", money))
    customers = int(save.get_value("company", "customers", customers))
    mission_stage = int(save.get_value("mission", "stage", mission_stage))
    mission_done = bool(save.get_value("mission", "done", mission_done))
    contract_index = int(save.get_value("contracts", "index", contract_index))
    side_contract_active = bool(save.get_value("contracts", "active", side_contract_active))
    side_contract_stage = int(save.get_value("contracts", "stage", side_contract_stage))
    cabinet_count = int(save.get_value("company", "cabinets", cabinet_count))
    employee_count = int(save.get_value("company", "employees", employee_count))
    fleet_level = int(save.get_value("company", "fleet_level", fleet_level))
    olt_level = int(save.get_value("company", "olt_level", olt_level))
    headquarters_built = bool(save.get_value("company", "headquarters_built", headquarters_built))
    headquarters_city = clampi(int(save.get_value("company", "headquarters_city", 0)), 0, CITY_NAMES.size() - 1)
    current_city = clampi(int(save.get_value("company", "current_city", 0)), 0, CITY_NAMES.size() - 1)
    unlocked_cities = save.get_value("company", "unlocked_cities", unlocked_cities)
    growth_missions_claimed = save.get_value("company", "growth_missions_claimed", growth_missions_claimed)
    if unlocked_cities.size() != CITY_NAMES.size():
        unlocked_cities = [true, false, false]
    if growth_missions_claimed.size() != 3:
        growth_missions_claimed = [false, false, false]
    selected_package = clampi(int(save.get_value("company", "selected_package", selected_package)), 0, 3)
    if save.has_section_key("company", "package_customers"):
        package_customers = save.get_value("company", "package_customers", package_customers)
    else:
        package_customers = [customers, 0, 0, 0]
    if package_customers.size() != 4:
        package_customers = [customers, 0, 0, 0]
    repair_active = bool(save.get_value("repairs", "active", false))
    repair_stage = int(save.get_value("repairs", "stage", 0))
    repair_house = Vector3(CITY_ORIGINS[current_city] - 10.0, 0.0, float(save.get_value("repairs", "house_z", -28.0)))
    repair_pole = Vector3(CITY_ORIGINS[current_city] + 5.8, 0.0, float(save.get_value("repairs", "pole_z", -28.0)))
    if side_contract_active:
        _prepare_side_contract_target()

func _restore_company_assets() -> void:
    if headquarters_built:
        _create_headquarters_visuals()
    for i in range(cabinet_count):
        var z := -36.0 + float(i % 9) * 9.0
        _distribution_cabinet(Vector3(8.5, 0, z))

func _create_headquarters_visuals() -> void:
    if headquarters_root != null and is_instance_valid(headquarters_root):
        headquarters_root.queue_free()
    headquarters_root = Node3D.new()
    headquarters_root.name = "CentralaFiberNet_" + CITY_NAMES[headquarters_city]
    headquarters_root.position = Vector3(CITY_ORIGINS[headquarters_city], 0, 0)
    add_child(headquarters_root)
    _box("Centrala FiberNet", Vector3(-19, 2.2, 4), Vector3(9, 4.4, 7), Color(0.34, 0.4, 0.48), headquarters_root)
    _box("Wejście centrali", Vector3(-19, 1.1, 0.42), Vector3(1.4, 2.2, 0.12), Color(0.12, 0.18, 0.24), headquarters_root)
    _box("Logo centrali", Vector3(-19, 3.2, 0.38), Vector3(4.0, 0.55, 0.12), Color(0.05, 0.35, 0.85), headquarters_root)
    for rack in range(3):
        _box("Szafa serwerowa OLT " + str(rack + 1), Vector3(-21.8 + float(rack) * 2.8, 1.2, 1.0), Vector3(1.0, 2.2, 0.9), Color(0.12, 0.15, 0.19), headquarters_root)

func _build_headquarters() -> void:
    if headquarters_built:
        status_label.text = "Centrala FiberNet jest już zbudowana."
        return
    if money < 15000:
        status_label.text = "Budowa centrali kosztuje 15 000 zł."
        return
    money -= 15000
    headquarters_built = true
    headquarters_city = current_city
    _create_headquarters_visuals()
    status_label.text = "Centrala FiberNet uruchomiona. Możesz teraz rozbudowywać OLT."
    _save_game()
    _refresh_hud()

func _upgrade_olt() -> void:
    if not headquarters_built:
        status_label.text = "Najpierw zbuduj centralę FiberNet."
        return
    var cost := 12000 * (olt_level + 1)
    if money < cost:
        status_label.text = "Rozbudowa OLT kosztuje " + str(cost) + " zł."
        return
    olt_level += 1
    money -= cost
    status_label.text = "OLT rozbudowany do poziomu " + str(olt_level) + ". Wzrosła pojemność i przychód sieci."
    _save_game()
    _refresh_hud()

func _toggle_company_panel() -> void:
    company_panel.visible = not company_panel.visible
    _refresh_hud()

func _buy_cabinet() -> void:
    var cost := 3500
    if money < cost:
        status_label.text = "Za mało środków na budowę szafy FTTH. Brakuje " + str(cost - money) + " zł."
        return
    money -= cost
    cabinet_count += 1
    var z := -36.0 + float((cabinet_count - 1) % 9) * 9.0
    _distribution_cabinet(Vector3(8.5, 0, z))
    status_label.text = "Zbudowano nową szafę FTTH. Sieć zyskała kolejny punkt dystrybucyjny."
    _save_game()
    _refresh_hud()

func _hire_employee() -> void:
    var cost := 5000 * employee_count
    if money < cost:
        status_label.text = "Za mało środków na zatrudnienie montera. Koszt: " + str(cost) + " zł."
        return
    money -= cost
    employee_count += 1
    status_label.text = "Nowy monter dołączył do FiberNet."
    _save_game()
    _refresh_hud()

func _upgrade_fleet() -> void:
    var cost := 7500 * fleet_level
    if money < cost:
        status_label.text = "Za mało środków na rozbudowę floty. Koszt: " + str(cost) + " zł."
        return
    money -= cost
    fleet_level += 1
    status_label.text = "Flota ulepszona. Kolejny poziom pojazdów serwisowych odblokowany."
    _save_game()
    _refresh_hud()

func _on_contract_button() -> void:
    if not mission_done:
        status_label.text = "Ukończ pierwsze zlecenie, aby odblokować tablicę kontraktów."
        return
    if side_contract_active:
        status_label.text = "Masz aktywne zlecenie. Udaj się do niebieskiego znacznika."
        return
    side_contract_active = true
    side_contract_stage = 0
    _prepare_side_contract_target()
    mission_marker.visible = true
    mission_marker.position = _side_contract_marker_position()
    mission_label.text = "KONTRAKT FTTH  •  Etap 1/4\nPodejdź do szafki i przygotuj port optyczny."
    status_label.text = "Przyjęto zlecenie. Oznaczony dom czeka na instalację."
    contract_button.text = "ZLECENIE AKTYWNE"
    _save_game()

func _prepare_side_contract_target() -> void:
    var house_z := -28.0 + float((contract_index % 5)) * 11.0
    side_contract_house = Vector3(CITY_ORIGINS[current_city] - 10.0, 0.0, house_z)
    var pole_z := clampf(round((house_z + 42.0) / 8.0) * 8.0 - 42.0, -42.0, 38.0)
    side_contract_pole = Vector3(CITY_ORIGINS[current_city] + 5.8, 0.0, pole_z)
    side_contract_target = Vector3(CITY_ORIGINS[current_city] + 5.8, 0.0, pole_z + 2.2)

func _side_contract_marker_position() -> Vector3:
    if side_contract_stage == 0:
        return side_contract_target + Vector3(0, 0.06, 0)
    if side_contract_stage == 1:
        return side_contract_pole + Vector3(0, 0.06, 0)
    return side_contract_house + Vector3(0, 0.06, -3.2)

func _on_side_contract_interact() -> void:
    if not side_contract_active:
        status_label.text = "Tablica kontraktów: przyjmij NOWE ZLECENIE."
        return
    var target_position := side_contract_target
    if side_contract_stage == 1:
        target_position = side_contract_pole
    elif side_contract_stage >= 2:
        target_position = side_contract_house + Vector3(0, 0, -3.2)
    var distance := Vector2(player.global_position.x - target_position.x, player.global_position.z - target_position.z).length()
    if distance > 4.5:
        status_label.text = "Podejdź do oznaczonego punktu. Odległość: " + str(snapped(distance, 0.1)) + " m"
        return
    player.play_work_animation("fiber_splice")
    if side_contract_stage == 0:
        _box("Splitter optyczny kontrakt " + str(contract_index), side_contract_target + Vector3(0, 1.42, -0.48), Vector3(0.52, 0.42, 0.18), Color(0.12, 0.18, 0.24))
        _box("Port aktywny kontrakt " + str(contract_index), side_contract_target + Vector3(0.2, 1.42, -0.59), Vector3(0.07, 0.08, 0.025), Color(0.1, 0.9, 0.38))
        side_contract_stage = 1
        mission_marker.position = _side_contract_marker_position()
        mission_label.text = "KONTRAKT FTTH  •  Etap 2/4\\nPrzejdź do słupa i wykonaj spawanie włókna."
        status_label.text = "Port przygotowany. Teraz wykonaj spaw przy mufie na słupie."
    elif side_contract_stage == 1:
        _fusion_splicer(side_contract_pole + Vector3(0.9, 0.0, 0.8))
        _box("Mufa światłowodowa " + str(contract_index), side_contract_pole + Vector3(0.0, 5.7, 0.28), Vector3(0.58, 0.72, 0.32), Color(0.18, 0.22, 0.26))
        _box("Pokrywa mufy", side_contract_pole + Vector3(0.0, 5.7, 0.08), Vector3(0.48, 0.62, 0.06), Color(0.08, 0.1, 0.12))
        _box("Tacka spawów", side_contract_pole + Vector3(0.0, 5.72, -0.02), Vector3(0.34, 0.1, 0.035), Color(0.78, 0.78, 0.72))
        for fiber in range(4):
            _box("Włókno spawane " + str(fiber + 1), side_contract_pole + Vector3(-0.12 + float(fiber) * 0.08, 5.76, -0.045), Vector3(0.045, 0.025, 0.018), Color(0.1, 0.75, 0.92) if fiber % 2 == 0 else Color(0.95, 0.55, 0.12))
        _cable(side_contract_target + Vector3(0, 6.8, 0), side_contract_pole + Vector3(0, 5.7, 0.28), Color(0.035, 0.035, 0.04))
        side_contract_stage = 2
        mission_marker.position = _side_contract_marker_position()
        mission_label.text = "KONTRAKT FTTH  •  Etap 3/4\\nSpaw wykonany. Zamontuj ONT u abonenta."
        status_label.text = "Spaw włókien zakończony. Przejdź do domu klienta."
    elif side_contract_stage == 2:
        _box("ONT abonenta " + str(contract_index), side_contract_house + Vector3(0.0, 1.65, -3.42), Vector3(0.42, 0.55, 0.16), Color(0.78, 0.82, 0.86))
        _box("Kontrolka ONT " + str(contract_index), side_contract_house + Vector3(0.0, 1.72, -3.52), Vector3(0.12, 0.08, 0.025), Color(0.1, 0.9, 0.38))
        _cable(side_contract_pole + Vector3(0, 5.7, 0.28), side_contract_house + Vector3(0, 2.0, -3.2), Color(0.035, 0.035, 0.04))
        side_contract_stage = 3
        mission_marker.position = _side_contract_marker_position()
        mission_label.text = "KONTRAKT FTTH  •  Etap 4/4\\nONT zamontowany. Wykonaj test i aktywuj usługę."
        status_label.text = "ONT zamontowany. Wykonaj pomiar i aktywuj abonenta."
    else:
        _otdr_meter(side_contract_house + Vector3(0.8, 0.0, -2.4))
        side_contract_active = false
        side_contract_stage = 0
        contract_index += 1
        customers += 1
        package_customers[selected_package] += 1
        var contract_reward := 850 + (employee_count - 1) * 50 + (fleet_level - 1) * 75
        money += contract_reward
        mission_marker.visible = false
        contract_button.text = "NOWE ZLECENIE"
        mission_label.text = "KONTRAKT ZAKOŃCZONY  ✓\\nSpaw i pomiar poprawne. Premia: " + str(contract_reward) + " zł."
        status_label.text = "Usługa aktywna. Możesz przyjąć następny kontrakt."
    _save_game()
    _refresh_hud()

func _on_climb() -> void:
    if repair_active and repair_stage == 1:
        var repair_distance := Vector2(player.global_position.x - repair_pole.x, player.global_position.z - repair_pole.z).length()
        if repair_distance > 4.0:
            status_label.text = "Podejdź do słupa wskazanego czerwonym znacznikiem."
            return
        if player.is_climbing():
            status_label.text = "Jesteś już na słupie. Wykonaj naprawę mufy."
            return
        player.begin_climb(repair_pole)
        status_label.text = "Wchodzisz na słup, aby naprawić uszkodzoną mufę."
        return
    if mission_stage >= 3:
        status_label.text = "To zlecenie nie wymaga wspinania. Podejdź do domu."
        return
    var distance := Vector2(player.global_position.x - mission_pole.x, player.global_position.z - mission_pole.z).length()
    if distance > 4.0:
        status_label.text = "Podejdź do słupa, aby rozpocząć wspinanie."
        return
    if player.is_climbing():
        status_label.text = "Jesteś już na słupie. Dokończ montaż kabla."
        return
    player.begin_climb(mission_pole)
    status_label.text = "Wchodzisz na słup. Zabezpiecz stanowisko i przygotuj kabel."

func _passive_income_per_minute() -> int:
    var income := 0
    for package_id in range(package_customers.size()):
        income += int(package_customers[package_id]) * (PACKAGE_INCOME_TICK[package_id] + olt_level)
    if repair_active:
        income = int(float(income) * 0.7)
    return income

func _select_package(package_id: int) -> void:
    selected_package = clampi(package_id, 0, PACKAGE_NAMES.size() - 1)
    status_label.text = "Nowi abonenci będą otrzymywać pakiet " + PACKAGE_NAMES[selected_package] + " za " + str(PACKAGE_PRICES[selected_package]) + " zł miesięcznie."
    _save_game()
    _refresh_hud()

func _create_repair_marker() -> void:
    repair_marker = MeshInstance3D.new()
    var ring := CylinderMesh.new()
    ring.top_radius = 1.15
    ring.bottom_radius = 1.15
    ring.height = 0.06
    repair_marker.mesh = ring
    repair_marker.visible = false
    var mat := StandardMaterial3D.new()
    mat.albedo_color = Color(1.0, 0.16, 0.08, 0.9)
    mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
    mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
    repair_marker.material_override = mat
    add_child(repair_marker)

func _on_repair_button() -> void:
    if not mission_done:
        status_label.text = "Najpierw ukończ pierwsze przyłącze FTTH."
        return
    if repair_active:
        status_label.text = "Masz aktywne zgłoszenie. Kieruj się czerwonym znacznikiem."
        return
    var house_z := -28.0 + float((contract_index + 2) % 6) * 11.0
    repair_house = Vector3(CITY_ORIGINS[current_city] - 10.0, 0.0, house_z)
    repair_pole = Vector3(CITY_ORIGINS[current_city] + 5.8, 0.0, clampf(round((house_z + 42.0) / 8.0) * 8.0 - 42.0, -42.0, 38.0))
    repair_active = true
    repair_stage = 0
    repair_marker.visible = true
    repair_marker.position = _repair_marker_position()
    mission_label.text = "AWARIA FTTH  •  Etap 1/3\\nZgłoszono brak sygnału. Sprawdź ONT u abonenta."
    status_label.text = "Przyjęto zgłoszenie serwisowe. Przychód sieci jest chwilowo ograniczony."
    _save_game()
    _refresh_hud()

func _repair_marker_position() -> Vector3:
    if repair_stage == 1:
        return repair_pole + Vector3(0, 0.06, 0)
    if repair_stage == 2:
        return repair_house + Vector3(0, 0.06, -3.2)
    return repair_house + Vector3(0, 0.06, -3.2)

func _on_repair_interact() -> void:
    var target := repair_house + Vector3(0, 0, -3.2)
    if repair_stage == 1:
        target = repair_pole
    var distance := Vector2(player.global_position.x - target.x, player.global_position.z - target.z).length()
    if distance > 4.5:
        status_label.text = "Podejdź do czerwonego znacznika. Odległość: " + str(snapped(distance, 0.1)) + " m"
        return
    player.play_work_animation("repair")
    if repair_stage == 0:
        _box("ONT alarm awaria", repair_house + Vector3(0, 1.72, -3.56), Vector3(0.14, 0.09, 0.03), Color(1.0, 0.08, 0.04))
        repair_stage = 1
        repair_marker.position = _repair_marker_position()
        mission_label.text = "AWARIA FTTH  •  Etap 2/3\\nONT sprawdzony. Udaj się do mufy na słupie."
        status_label.text = "ONT działa, problem jest na odcinku napowietrznym. Sprawdź mufę."
    elif repair_stage == 1:
        if not player.is_climbing():
            status_label.text = "Podejdź do słupa i użyj WSPINAJ SIĘ przed naprawą mufy."
            return
        _box("Mufa naprawiona", repair_pole + Vector3(0, 5.72, 0.28), Vector3(0.62, 0.76, 0.34), Color(0.18, 0.24, 0.28))
        _box("Kontrolka naprawy", repair_pole + Vector3(0, 5.78, 0.08), Vector3(0.12, 0.08, 0.03), Color(0.1, 0.9, 0.35))
        player.finish_climb()
        repair_stage = 2
        repair_marker.position = _repair_marker_position()
        mission_label.text = "AWARIA FTTH  •  Etap 3/3\\nMufa naprawiona. Wróć do klienta i wykonaj test."
        status_label.text = "Połączenie na słupie przywrócone. Wykonaj test końcowy u abonenta."
    else:
        repair_active = false
        repair_stage = 0
        repair_marker.visible = false
        var reward := 500 + (employee_count - 1) * 40 + (fleet_level - 1) * 60
        money += reward
        mission_label.text = "AWARIA USUNIĘTA  ✓\\nSygnał FTTH przywrócony. Premia: " + str(reward) + " zł."
        status_label.text = "Zgłoszenie zamknięte. Pełny przychód sieci został przywrócony."
    _save_game()
    _refresh_hud()

func _create_expansion_city(city_id: int) -> void:
    var origin_x: float = CITY_ORIGINS[city_id]
    _box("Teren " + CITY_NAMES[city_id], Vector3(origin_x, -0.35, 0), Vector3(100, 0.5, 100), Color(0.28, 0.42, 0.27))
    _box("Aleja " + CITY_NAMES[city_id], Vector3(origin_x, -0.07, 0), Vector3(9, 0.12, 100), Color(0.15, 0.17, 0.19))
    for segment in range(10):
        _box("Oznakowanie drogi", Vector3(origin_x, 0.005, -45 + float(segment) * 10), Vector3(0.16, 0.025, 3.0), Color(0.92, 0.86, 0.62))
    for i in range(5):
        var z := -28.0 + float(i) * 13.0
        _house(Vector3(origin_x - 12, 0, z), Color(0.78, 0.72, 0.6) if i % 2 == 0 else Color(0.72, 0.77, 0.78))
        _house(Vector3(origin_x + 13, 0, z + 5), Color(0.76, 0.75, 0.66))
        _pole(Vector3(origin_x + 6.0, 0, z))
        _distribution_cabinet(Vector3(origin_x + 6.0, 0, z + 2.4))
    _box("Tablica miasta " + CITY_NAMES[city_id], Vector3(origin_x - 5, 2.0, 42), Vector3(5.5, 2.4, 0.25), Color(0.05, 0.25, 0.55))

func _travel_to_city(city_id: int) -> void:
    if city_id < 0 or city_id >= CITY_NAMES.size() or not unlocked_cities[city_id]:
        status_label.text = "To miasto nie jest jeszcze dostępne. Zrealizuj wymagania ekspansji."
        return
    current_city = city_id
    player.global_position = Vector3(CITY_ORIGINS[city_id], 0, 12)
    player.velocity = Vector3.ZERO
    company_panel.visible = false
    status_label.text = "Przyjechałeś do: " + CITY_NAMES[city_id] + "."
    _refresh_hud()

func _unlock_city(city_id: int) -> void:
    if city_id <= 0 or city_id >= CITY_NAMES.size() or unlocked_cities[city_id]:
        status_label.text = "To miasto jest już odblokowane."
        return
    var required_customers: int = CITY_UNLOCK_CUSTOMERS[city_id]
    var cost: int = CITY_UNLOCK_COSTS[city_id]
    var required_olt := 0 if city_id == 1 else 2
    if customers < required_customers or money < cost or olt_level < required_olt:
        status_label.text = "Ekspansja do " + CITY_NAMES[city_id] + " wymaga " + str(required_customers) + " klientów, OLT " + str(required_olt) + " i " + str(cost) + " zł."
        return
    money -= cost
    unlocked_cities[city_id] = true
    status_label.text = "Nowy oddział FiberNet otwarty w mieście: " + CITY_NAMES[city_id] + "!"
    _save_game()
    _refresh_hud()

func _relocate_headquarters(city_id: int) -> void:
    if city_id < 0 or city_id >= CITY_NAMES.size() or not unlocked_cities[city_id]:
        status_label.text = "Najpierw odblokuj miasto."
        return
    if not headquarters_built:
        status_label.text = "Najpierw zbuduj pierwszą centralę FiberNet."
        return
    if city_id == headquarters_city:
        status_label.text = "Centrala już znajduje się w: " + CITY_NAMES[city_id] + "."
        return
    var cost: int = HQ_MOVE_COSTS[city_id]
    if money < cost:
        status_label.text = "Przeniesienie centrali kosztuje " + str(cost) + " zł."
        return
    money -= cost
    headquarters_city = city_id
    _create_headquarters_visuals()
    status_label.text = "Centrala FiberNet została przeniesiona do: " + CITY_NAMES[city_id] + "."
    _save_game()
    _refresh_hud()

func _claim_growth_mission(mission_id: int) -> void:
    if mission_id < 0 or mission_id >= growth_missions_claimed.size():
        return
    if growth_missions_claimed[mission_id]:
        status_label.text = "Ta nagroda została już odebrana."
        return
    var complete := false
    var reward := 0
    match mission_id:
        0:
            complete = customers >= 20
            reward = 5000
        1:
            complete = cabinet_count >= 2
            reward = 6000
        2:
            complete = olt_level >= 1
            reward = 8000
    if not complete:
        status_label.text = "Misja nie jest jeszcze ukończona. Sprawdź wymagania w panelu firmy."
        return
    growth_missions_claimed[mission_id] = true
    if mission_id < growth_mission_buttons.size():
        growth_mission_buttons[mission_id].text = "✓ NAGRODA ODEBRANA"
        growth_mission_buttons[mission_id].disabled = true
    money += reward
    status_label.text = "Misja rozwojowa ukończona! Otrzymujesz " + str(reward) + " zł."
    _save_game()
    _refresh_hud()

