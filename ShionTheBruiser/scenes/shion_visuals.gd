extends AnimatedSprite2D

func _ready() -> void:
	animation_finished.connect(_on_animation_finished)
	animation_changed.connect(_on_animation_changed)

func _on_animation_finished() -> void:
	if animation != &"idle" and animation != &"merchant_idle" and animation != &"die":
		# Multi-hit attacks speed up the animation so each hit gets a full loop (see AnimationRestartPatch.cs)
		# Keeps Eleventh Hour, Nap... slowing her down (CreatureLook.cs)
		speed_scale = get_meta(&"fx_anim_speed", 1.0)
		play(&"idle")

## BaseLib's AnimationPlayer only sets `animation`, which doesn't resume a stopped sprite (Slal's Form shapeshift
## stops it to hold a melt frame). A hit/attack/cast landing then froze him on its first frame for good.
## Anything that wants to hold a frame must set `animation` first, then stop() (form_shift.gd does).
func _on_animation_changed() -> void:
	if not is_playing() and sprite_frames != null and sprite_frames.has_animation(animation):
		play()
