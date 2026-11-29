extends Node2D

## Slal plays a Form: he loses his slime shape, spins on himself Paper Mario style (flipped on X) faster and faster
## while shrinking and turning white. Once fully white, his silhouette morphs into the shape of the new Form's icon
## (a white icon) at the peak of the spin, then back into him, and the white fades as the spin slows down and stops.
## Spawned from C# (SlalVfx.PlayFormShift) in the creature's visuals, then play(center, size) is called.
## The Form's icon comes right after (set_icon): without one, he doesn't morph. Only its shape is used.
## The card resolves while he turns back into himself (SlalVfx.FormShiftResolveTime).
## Visual only: never touches the game state.

const DURATION := 1.3

## Where the shapeshift frames come from. &"die": he melts (0 = squashed, 1 = slumped, 2 = shapeless goo).
## &"cast": he stays whole, with his "!" growing.
const SHAPE_ANIMATION := &"cast"
## Frames of SHAPE_ANIMATION shown one after the other at the start...
const MELT_FRAMES := [0, 1, 2]
const MELT_STEP := 0.07
## ...and backwards at the end, then back to idle.
const REFORM_START := 1.12
const REFORM_STEP := 0.06

## Spin: speeds up from SPIN_START to SPIN_PEAK, slows down until SPIN_END, and stops facing front.
const SPIN_START := 0.12
const SPIN_PEAK := 0.65
const SPIN_END := 1.25
const TURNS := 3.0
## Never fully flat, so he doesn't vanish mid-turn.
const MIN_WIDTH := 0.06

## Shrinks down to SHRINK of his size by the peak of the spin, then grows back by GROW_BACK
## (around his feet: stays on the ground).
const SHRINK := 0.8
const GROW_BACK := 1.2

## White: fades in until WHITE_FULL, fades out from WHITE_FADE as the spin slows down, gone by WHITE_GONE.
const WHITE_IN := 0.2
const WHITE_FULL := 0.38
const WHITE_FADE := 0.98
const WHITE_GONE := 1.22

## Morph (white silhouette -> icon): from WHITE_FULL to MORPH_FULL, stays the icon until MORPH_BACK,
## back into him by WHITE_FADE.
const MORPH_FULL := 0.6
const MORPH_BACK := 0.72
## How soft the shapes get halfway through the morph (gooey in-between), as a fraction of their size.
const MORPH_GOO := 0.06

## Size of the icon's shape, as a fraction of the creature's smallest side.
const ICON_SIZE := 0.62

## White silhouette morphing between his current frame and the icon. Drawn as a quad over `area` (in his own space).
## Both shapes are laid in the same rectangle, sliding from his to the icon's; their (blurred) alphas are blended
## and cut at half, which morphs one outline into the other like goo.
## Drawn over him rather than on his own material, which CreatureLook.cs handles (Nap, grayscale...).
const MORPH_SHADER := """
shader_type canvas_item;

uniform sampler2D shape_tex : filter_linear;
uniform vec4 shape_uv;     // his frame in its texture (atlas region), UV
uniform vec4 shape_used;   // the opaque part of his frame, as a fraction of the frame
uniform vec4 shape_rect;   // where that opaque part is drawn, in his space
uniform sampler2D icon_tex : filter_linear;
uniform vec4 icon_uv;      // the icon in its texture, UV
uniform vec4 icon_rect;    // where the icon is drawn, in his space
uniform vec4 area;         // what this quad covers, in his space
uniform float morph = 0.0;
uniform float amount = 0.0;
uniform float goo = 0.06;

float shape_alpha(vec2 q) {
	vec2 f = shape_used.xy + q * shape_used.zw;
	if (any(lessThan(f, vec2(0.0))) || any(greaterThan(f, vec2(1.0)))) return 0.0;
	return texture(shape_tex, shape_uv.xy + f * shape_uv.zw).a;
}

float icon_alpha(vec2 q) {
	if (any(lessThan(q, vec2(0.0))) || any(greaterThan(q, vec2(1.0)))) return 0.0;
	return texture(icon_tex, icon_uv.xy + q * icon_uv.zw).a;
}

float blended(vec2 q, float t) {
	return mix(shape_alpha(q), icon_alpha(q), t);
}

void fragment() {
	vec2 p = area.xy + UV * area.zw;
	vec4 r = mix(shape_rect, icon_rect, morph);
	vec2 q = (p - r.xy) / r.zw;
	float bend = sin(3.14159265 * morph);
	float radius = goo * bend;
	float a = blended(q, morph);
	if (radius > 0.001) {
		for (int i = 0; i < 8; i++) {
			float angle = float(i) * 0.785398;
			a += blended(q + vec2(cos(angle), sin(angle)) * radius, morph);
		}
		a /= 9.0;
	}
	// Both ends keep their own antialiased edges; the in-between is cut at half, like goo
	float cut = mix(a, smoothstep(0.42, 0.58, a), bend);
	COLOR = vec4(1.0, 1.0, 1.0, cut * amount);
}
"""

## Shared by every shapeshift, so they're only made once.
static var _morph_shader: Shader
static var _pixel: ImageTexture

var _center := Vector2.ZERO
## His origin (what he spins around and shrinks toward: his feet once pivoted), in our space.
var _feet := Vector2.ZERO
var _size := Vector2(200, 300)
var _t := 0.0
var _body: Node2D
var _sprite: AnimatedSprite2D
var _base_scale := Vector2.ONE
var _base_position := Vector2.ZERO
var _base_offset := Vector2.ZERO
var _base_self_modulate := Color.WHITE
var _melt := false
var _done := false

var _white: Sprite2D
var _white_material: ShaderMaterial
## Opaque part of his frames (in his space, with his current offset), by "animation/frame".
var _opaque_cache := {}

## The Form's icon, whose shape he morphs into.
var _icon: Texture2D


func _ready() -> void:
	set_meta(&"slal_form_shift", true)
	set_process(false)


func play(center: Vector2, size: Vector2) -> void:
	_center = center
	_size = size
	var visuals := get_parent()
	if visuals != null and visuals.has_method("GetCurrentBody"):
		_body = visuals.call("GetCurrentBody")
	elif visuals is Node2D:
		_body = visuals
	if _body != null:
		_base_scale = _body.scale
		_base_position = _body.position
		_base_self_modulate = _body.self_modulate
		_feet = to_local(_body.to_global(Vector2.ZERO))
	if _body is AnimatedSprite2D:
		_sprite = _body as AnimatedSprite2D
		var frames := _sprite.sprite_frames
		_melt = frames != null and frames.has_animation(SHAPE_ANIMATION) and frames.get_frame_count(SHAPE_ANIMATION) > MELT_FRAMES.max()
	if _melt:
		_sprite.stop()
		_sprite.animation = SHAPE_ANIMATION
		_sprite.frame = MELT_FRAMES[0]
		_pivot_on_goo()

	if _sprite != null:
		if _morph_shader == null:
			_morph_shader = Shader.new()
			_morph_shader.code = MORPH_SHADER
			var image := Image.create(1, 1, false, Image.FORMAT_RGBA8)
			image.fill(Color.WHITE)
			_pixel = ImageTexture.create_from_image(image)
		_white_material = ShaderMaterial.new()
		_white_material.shader = _morph_shader
		_white_material.set_shader_parameter(&"goo", MORPH_GOO)
		_white = Sprite2D.new()
		_white.texture = _pixel
		_white.material = _white_material
		_white.visible = false
		_sprite.add_child(_white)

	set_process(true)
	_process(0.0)


## His shape isn't in the middle of its frame: spin around it rather than around the frame's center
## (or it swings from side to side), shrink toward its bottom, and put the icon right over it.
## Its pivot is set through the sprite's offset, with its position moved back to match: nothing moves while unflipped.
func _pivot_on_goo() -> void:
	var shape := _opaque_rect(SHAPE_ANIMATION, MELT_FRAMES[-1])
	if shape.size.x <= 0.0:
		return
	# The icon covers his body: the goo itself, or his idle shape for cast (whose "!" would pull it up off him).
	# Measured before the pivot moves his offset.
	var body := shape if SHAPE_ANIMATION == &"die" else _opaque_rect(&"idle", 0)
	_base_offset = _sprite.offset
	var pivot := Vector2(shape.get_center().x, shape.end.y)
	_sprite.offset = _base_offset - pivot
	_sprite.position = _base_position + pivot * _base_scale
	_feet = to_local(_sprite.to_global(Vector2.ZERO))
	if body.size.x > 0.0:
		_center = to_local(_sprite.to_global(body.get_center() - pivot))
	# Measured with the old offset
	_opaque_cache.clear()


## Opaque part of one of his frames, in the sprite's own space (with its current offset). Empty if it can't be read.
func _opaque_rect(animation: StringName, frame: int) -> Rect2:
	var key := "%s/%d" % [animation, frame]
	if _opaque_cache.has(key):
		return _opaque_cache[key]
	var rect := Rect2()
	var frames := _sprite.sprite_frames
	if frames.has_animation(animation) and frames.get_frame_count(animation) > frame:
		var texture := frames.get_frame_texture(animation, frame)
		var image: Image = texture.get_image() if texture != null else null
		if image != null and not image.is_empty():
			var used := image.get_used_rect()
			if used.size.x > 0 and used.size.y > 0:
				rect = Rect2(used)
				rect.position += _frame_origin(Vector2(image.get_size()))
	_opaque_cache[key] = rect
	return rect


## Top-left corner of his frame in his space, with his current offset (centered sprites draw around their origin).
func _frame_origin(frame_size: Vector2) -> Vector2:
	return _sprite.offset - (frame_size * 0.5 if _sprite.centered else Vector2.ZERO)


## The Form's icon, to morph into.
func set_icon(texture: Texture2D) -> void:
	_icon = texture


## Another Form is played before this one ended: put the body back right away.
func finish_now() -> void:
	_finish()


func _finish() -> void:
	if _done:
		return
	_done = true
	_restore_body()
	queue_free()


func _exit_tree() -> void:
	# Never leave the body flipped, hidden or stuck on a melted frame
	_restore_body()


func _restore_body() -> void:
	if _body == null or not is_instance_valid(_body):
		return
	_body.scale = _base_scale
	_body.position = _base_position
	_body.self_modulate = _base_self_modulate
	if _white != null and is_instance_valid(_white):
		_white.queue_free()
	_white = null
	if _sprite != null and is_instance_valid(_sprite):
		_sprite.offset = _base_offset
	if _melt and _owns_sprite():
		_sprite.play(&"idle")
	_body = null


## False once something else took the sprite over (hit, death...): then it's left alone.
func _owns_sprite() -> bool:
	return _sprite != null and is_instance_valid(_sprite) and _sprite.animation == SHAPE_ANIMATION and not _sprite.is_playing()


func _process(delta: float) -> void:
	_t += delta
	if _t >= DURATION:
		_finish()
		return

	var morph := _morph()
	if _body != null and is_instance_valid(_body):
		_body.scale = Vector2(_base_scale.x * _flip(), _base_scale.y) * _shrink(_t)
		if _melt and _owns_sprite():
			_sprite.frame = _melt_frame(_t)
		# Hidden while his white silhouette moves away from his shape (it covers him entirely until then)
		var hidden := morph > 0.001 and _white != null
		_body.self_modulate = Color(_base_self_modulate, 0.0 if hidden else _base_self_modulate.a)
		_update_white(morph)


## Width of the spinning body: cos of the spin, never fully flat.
func _flip() -> float:
	var flip := cos(_spin_angle(_t))
	var x := signf(flip) * maxf(absf(flip), MIN_WIDTH)
	return x if x != 0.0 else MIN_WIDTH


## 1 -> SHRINK as the spin speeds up, back to 1 as it slows down.
func _shrink(t: float) -> float:
	return lerpf(1.0, SHRINK, smoothstep(SPIN_START, SPIN_PEAK, t) - smoothstep(SPIN_PEAK, GROW_BACK, t))


func _white_amount() -> float:
	return smoothstep(WHITE_IN, WHITE_FULL, _t) * (1.0 - smoothstep(WHITE_FADE, WHITE_GONE, _t))


## 0 = his own shape, 1 = the icon's. Needs the icon.
func _morph() -> float:
	if _icon == null:
		return 0.0
	return smoothstep(WHITE_FULL, MORPH_FULL, _t) * (1.0 - smoothstep(MORPH_BACK, WHITE_FADE, _t))


## His current frame as a white silhouette, morphing into the icon.
func _update_white(morph: float) -> void:
	if _white == null or not is_instance_valid(_white):
		return
	var amount := _white_amount()
	var texture := _sprite.sprite_frames.get_frame_texture(_sprite.animation, _sprite.frame)
	var shape := _opaque_rect(_sprite.animation, _sprite.frame)
	_white.visible = amount > 0.001 and texture != null and shape.size.x > 0.0
	if not _white.visible:
		return
	var frame_size := texture.get_size()
	var used := Rect2(shape.position - _frame_origin(frame_size), shape.size)

	var icon_rect := shape
	var area := shape
	if morph > 0.001:
		icon_rect = _icon_rect_in_body()
		area = area.merge(icon_rect)
	area = area.grow(maxf(area.size.x, area.size.y) * MORPH_GOO)
	_white.position = area.get_center()
	_white.scale = area.size

	var shape_source := _source(texture)
	_white_material.set_shader_parameter(&"shape_tex", shape_source[0])
	_white_material.set_shader_parameter(&"shape_uv", shape_source[1])
	_white_material.set_shader_parameter(&"shape_used", Vector4(used.position.x / frame_size.x,
		used.position.y / frame_size.y, used.size.x / frame_size.x, used.size.y / frame_size.y))
	_white_material.set_shader_parameter(&"shape_rect", _vec4(shape))
	if morph > 0.001:
		var icon_source := _source(_icon)
		_white_material.set_shader_parameter(&"icon_tex", icon_source[0])
		_white_material.set_shader_parameter(&"icon_uv", icon_source[1])
	_white_material.set_shader_parameter(&"icon_rect", _vec4(icon_rect))
	_white_material.set_shader_parameter(&"area", _vec4(area))
	_white_material.set_shader_parameter(&"morph", morph)
	_white_material.set_shader_parameter(&"amount", amount)


## Where the icon's shape goes, in his space: centered on his body.
func _icon_rect_in_body() -> Rect2:
	var tex_size := _icon.get_size()
	var size := tex_size * (ICON_SIZE * minf(_size.x, _size.y) / maxf(tex_size.x, tex_size.y)) / _base_scale.abs()
	var center := (_center - _feet) / _base_scale
	return Rect2(center - size * 0.5, size)


## A texture as (whole texture, its region in UV): atlas frames are a region of a bigger sheet.
static func _source(texture: Texture2D) -> Array:
	if texture is AtlasTexture:
		var atlas := texture as AtlasTexture
		if atlas.atlas != null:
			var full := atlas.atlas.get_size()
			var region := atlas.region
			return [atlas.atlas, Vector4(region.position.x / full.x, region.position.y / full.y,
				region.size.x / full.x, region.size.y / full.y)]
	return [texture, Vector4(0.0, 0.0, 1.0, 1.0)]


static func _vec4(rect: Rect2) -> Vector4:
	return Vector4(rect.position.x, rect.position.y, rect.size.x, rect.size.y)


func _melt_frame(t: float) -> int:
	var last: int = MELT_FRAMES.size() - 1
	if t >= REFORM_START:
		var back := int((t - REFORM_START) / REFORM_STEP)
		return MELT_FRAMES[maxi(last - back, 0)]
	return MELT_FRAMES[mini(int(t / MELT_STEP), last)]


## Angle of the spin at time t. Speed rises as s² up to the peak, then falls as (1 - s)²,
## so it ends exactly after TURNS full turns (facing front) and smoothly comes to a stop.
func _spin_angle(t: float) -> float:
	if t <= SPIN_START:
		return 0.0
	var up := SPIN_PEAK - SPIN_START
	var down := SPIN_END - SPIN_PEAK
	var peak_speed := 3.0 * TURNS * TAU / (SPIN_END - SPIN_START)
	if t <= SPIN_PEAK:
		var s := (t - SPIN_START) / up
		return peak_speed * up * s * s * s / 3.0
	var r := 1.0 - minf((t - SPIN_PEAK) / down, 1.0)
	return peak_speed * up / 3.0 + peak_speed * down * (1.0 - r * r * r) / 3.0
