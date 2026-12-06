extends "res://ShionTheBruiser/scenes/fx/form_shift.gd"

## Slal plays Water (Cyan Emerald Burst): like his Form shapeshift (form_shift.gd), but he keeps spinning the whole
## time and shifts quickly from one power's icon to the next as their copies are played, without stopping.
## Spawned from C# (SlalVfx.StartFormStorm), then play(center, size), shift_to(icon, announce) once per power,
## and end() once Water is done: he morphs back into himself, slows down to face front and goes back to idle.
## Visual only: never touches the game state.

## Spins up to STORM_SPEED (radians per second) over STORM_SPIN_UP, turning white and shrinking over STORM_WHITE.
const STORM_SPIN_UP := 0.25
const STORM_SPEED := 4.0 * TAU
const STORM_WHITE := 0.18
## Each shift: STORM_MORPH to morph into the new icon (from his shape or the last icon), then STORM_COLOR to color it.
const STORM_MORPH := 0.14
const STORM_COLOR := 0.08
## end(): morphs back, slows down and stops facing front, white fades out at the end.
const STORM_END := 0.4
## Never spins forever if end() is never called.
const STORM_MAX := 30.0

var _angle := 0.0
var _speed := 0.0
## What he morphs from / into: an icon, or null for his own shape.
var _from: Texture2D = null
var _to: Texture2D = null
var _shift_start := -1000.0
var _announce := false
var _ending := false
var _end_start := 0.0
var _end_angle := 0.0
var _end_turn := 0.0


## Morphs into the power's icon. With announce, became_icon is emitted once he has its shape (buff sound).
func shift_to(texture: Texture2D, announce: bool) -> void:
	if _ending or texture == null:
		return
	_from = _to
	_to = texture
	_shift_start = _t
	_announce = announce


## Water is done: morph back into himself and slow down to a stop, facing front, then back to idle.
func end() -> void:
	if _ending:
		return
	_ending = true
	_end_start = _t
	_from = _to
	_to = null
	_shift_start = _t
	_announce = false
	# Decelerates as 1 - (1 - e)², which starts at 2 * turn / STORM_END: at least as fast as he's going now
	var min_turn := maxf(_speed * STORM_END * 0.5, PI)
	_end_angle = _angle
	_end_turn = ceilf((_angle + min_turn) / TAU) * TAU - _angle


func _process(delta: float) -> void:
	_t += delta
	if _t >= STORM_MAX:
		end()

	var white := smoothstep(0.0, STORM_WHITE, _t)
	if _ending:
		var e := clampf((_t - _end_start) / STORM_END, 0.0, 1.0)
		if e >= 1.0:
			_finish()
			return
		_angle = _end_angle + _end_turn * (1.0 - (1.0 - e) * (1.0 - e))
		white *= 1.0 - smoothstep(0.6, 1.0, e)
	else:
		_speed = STORM_SPEED * smoothstep(0.0, STORM_SPIN_UP, _t)
		_angle += _speed * delta

	var m := clampf((_t - _shift_start) / STORM_MORPH, 0.0, 1.0)
	if _body != null and is_instance_valid(_body):
		_body.scale = Vector2(_base_scale.x * _flip_angle(_angle), _base_scale.y) * lerpf(1.0, SHRINK, white)
		if _melt and _owns_sprite():
			_sprite.frame = _storm_melt_frame()
		# Hidden while an icon (or the morph toward one) covers him
		var covered := (_from != null or m > 0.001) if _to != null else (_from != null and m < 0.999)
		var hidden := _white != null and covered
		_body.self_modulate = Color(_base_self_modulate, 0.0 if hidden else _base_self_modulate.a)
		_update_storm_white(white, m)
	if _announce and _to != null and m >= 1.0:
		_announce = false
		became_icon.emit()


## Melts on the way in, unmelts on the way out (same frames and pace as the Form shapeshift).
func _storm_melt_frame() -> int:
	var time := _t
	if _ending:
		time = maxf(STORM_END - (_t - _end_start), 0.0)
	return _melt_frame(time)


## Shape side (morph 0) -> icon side (morph 1). Either side is his current frame or an icon.
func _update_storm_white(amount: float, m: float) -> void:
	if _white == null or not is_instance_valid(_white):
		return
	var frame_tex := _sprite.sprite_frames.get_frame_texture(_sprite.animation, _sprite.frame)
	var body_rect := _opaque_rect(_sprite.animation, _sprite.frame)
	var has_body := frame_tex != null and body_rect.size.x > 0.0

	var shape_icon: Texture2D = null
	var icon: Texture2D = null
	var morph := 0.0
	if _to != null:
		shape_icon = _from
		icon = _to
		morph = m
	elif _from != null:
		# Going back into himself: his shape on the shape side, the morph played backwards
		icon = _from
		morph = 1.0 - m

	_white.visible = amount > 0.001 and (has_body or shape_icon != null)
	if not _white.visible:
		return

	var shape_rect: Rect2
	if shape_icon != null:
		shape_rect = _icon_rect_for(shape_icon)
		var source := _source(shape_icon)
		_white_material.set_shader_parameter(&"shape_tex", source[0])
		_white_material.set_shader_parameter(&"shape_uv", source[1])
		_white_material.set_shader_parameter(&"shape_used", Vector4(0.0, 0.0, 1.0, 1.0))
	else:
		shape_rect = body_rect
		var frame_size := frame_tex.get_size()
		var used := Rect2(body_rect.position - _frame_origin(frame_size), body_rect.size)
		var source := _source(frame_tex)
		_white_material.set_shader_parameter(&"shape_tex", source[0])
		_white_material.set_shader_parameter(&"shape_uv", source[1])
		_white_material.set_shader_parameter(&"shape_used", Vector4(used.position.x / frame_size.x,
			used.position.y / frame_size.y, used.size.x / frame_size.x, used.size.y / frame_size.y))

	var icon_rect := shape_rect
	var area := shape_rect
	if icon != null:
		icon_rect = _icon_rect_for(icon)
		area = area.merge(icon_rect)
		var icon_source := _source(icon)
		_white_material.set_shader_parameter(&"icon_tex", icon_source[0])
		_white_material.set_shader_parameter(&"icon_uv", icon_source[1])
	area = area.grow(maxf(area.size.x, area.size.y) * MORPH_GOO)
	_white.position = area.get_center()
	_white.scale = area.size

	var tint := 0.0
	if _to != null and m >= 1.0:
		tint = smoothstep(STORM_MORPH, STORM_MORPH + STORM_COLOR, _t - _shift_start)
	_white_material.set_shader_parameter(&"shape_rect", _vec4(shape_rect))
	_white_material.set_shader_parameter(&"icon_rect", _vec4(icon_rect))
	_white_material.set_shader_parameter(&"area", _vec4(area))
	_white_material.set_shader_parameter(&"morph", morph)
	_white_material.set_shader_parameter(&"tint", tint)
	_white_material.set_shader_parameter(&"amount", amount)
