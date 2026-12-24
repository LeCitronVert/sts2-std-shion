extends Node2D

## Abby (or Mega Abby) called back when her player is KO'd: she turns solid white, shrinks into a small white ball,
## which flies back to the player and vanishes. release() brings her back out if the player is revived.
## Driven from C# (AbbyRecall.cs). Works on a copy of her current frame: the real sprite is only hidden.

const WHITEN := 0.35
const HOLD := 0.15
const SHRINK := 0.4
const LAND := 0.25
const FLY := 0.5
const VANISH := 0.15
const RELEASE := 0.35

const RADIUS := 15.0
## How high the ball's path to the player curves
const ARC := 70.0

const WHITE_SHADER := "shader_type canvas_item;
uniform float amount : hint_range(0.0, 1.0) = 0.0;
void fragment() { COLOR.rgb = mix(COLOR.rgb, vec3(1.0), amount); }"

var _body: AnimatedSprite2D
var _target: Control
var _copy: Sprite2D
var _material: ShaderMaterial
var _scale := Vector2.ONE
var _tween: Tween

var _ball_scale := 0.0:
	set(value):
		_ball_scale = value
		queue_redraw()
var _flight := 0.0:
	set(value):
		_flight = value
		queue_redraw()


## `body`: her sprite, a sibling of this node. `target`: the player's bounds, where the ball goes.
func recall(body: AnimatedSprite2D, target: Control) -> void:
	_body = body
	_target = target
	position = body.position
	_scale = body.scale

	_copy = Sprite2D.new()
	_copy.texture = body.sprite_frames.get_frame_texture(body.animation, body.frame)
	_copy.flip_h = body.flip_h
	_copy.offset = body.offset
	_copy.scale = _scale
	var shader := Shader.new()
	shader.code = WHITE_SHADER
	_material = ShaderMaterial.new()
	_material.shader = shader
	_copy.material = _material
	add_child(_copy)
	body.visible = false

	_tween = create_tween()
	_tween.tween_method(_set_white, 0.0, 1.0, WHITEN)
	_tween.tween_interval(HOLD)
	_tween.tween_property(_copy, "scale", Vector2.ZERO, SHRINK).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN)
	_tween.parallel().tween_property(self, "_ball_scale", 1.0, SHRINK * 0.4).set_delay(SHRINK * 0.6)
	_tween.tween_interval(LAND)
	_tween.tween_property(self, "_flight", 1.0, FLY).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_tween.tween_property(self, "_ball_scale", 0.0, VANISH)


## The player is back: so is she, where she was.
func release() -> void:
	if _tween:
		_tween.kill()
	_ball_scale = 0.0
	_set_white(1.0)
	_tween = create_tween()
	_tween.tween_property(_copy, "scale", _scale, RELEASE).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_tween.tween_method(_set_white, 1.0, 0.0, RELEASE)
	_tween.tween_callback(_finish_release)


func _finish_release() -> void:
	if is_instance_valid(_body):
		_body.visible = true
	queue_free()


func _set_white(amount: float) -> void:
	_material.set_shader_parameter("amount", amount)


## Read every frame: the game over screen moves the creatures to another layer
func _process(_delta: float) -> void:
	if _flight > 0.0 and _ball_scale > 0.0:
		queue_redraw()


func _ball_position() -> Vector2:
	if _flight <= 0.0 or not is_instance_valid(_target) or not _target.is_inside_tree():
		return Vector2.ZERO
	var end := to_local(_target.get_global_rect().get_center())
	return end * _flight + Vector2.UP * ARC * sin(_flight * PI)


func _draw() -> void:
	if _ball_scale <= 0.0:
		return
	draw_set_transform(_ball_position(), 0.0, Vector2.ONE * _ball_scale)
	draw_circle(Vector2.ZERO, RADIUS * 1.6, Color(1, 1, 1, 0.35), true, -1.0, true)
	draw_circle(Vector2.ZERO, RADIUS, Color.WHITE, true, -1.0, true)
