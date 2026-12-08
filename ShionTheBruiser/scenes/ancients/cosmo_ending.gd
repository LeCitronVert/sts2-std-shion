extends ColorRect
## Cosmo's ending backdrop (cosmo_ending.gdshader): keeps the shader told of its size, and drifts the colors to a new
## random hue and saturation every few seconds. Visual only.

const SHIFT_MIN := 2.5
const SHIFT_MAX := 5.0

var _tween: Tween

func _ready() -> void:
	resized.connect(_update_size)
	_update_size()
	_shift()

func _update_size() -> void:
	(material as ShaderMaterial).set_shader_parameter("rect_size", size)

func _shift() -> void:
	if not is_inside_tree():
		return
	var mat := material as ShaderMaterial
	var time := randf_range(SHIFT_MIN, SHIFT_MAX)
	var from_hue: float = mat.get_shader_parameter("hue")
	# The shortest way around the color wheel
	var to_hue := from_hue + randf_range(-0.5, 0.5)
	_tween = create_tween().set_parallel()
	_tween.tween_method(func(h: float): mat.set_shader_parameter("hue", fposmod(h, 1.0)), from_hue, to_hue, time) \
		.set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_tween.tween_property(mat, "shader_parameter/saturation", randf_range(0.6, 1.3), time) \
		.set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	_tween.chain().tween_callback(_shift)
