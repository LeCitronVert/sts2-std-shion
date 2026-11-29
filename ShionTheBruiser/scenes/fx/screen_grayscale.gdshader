shader_type canvas_item;

// Extra (Grey Emerald Power): the whole screen in black and white while its copies play in reverse.
// Drawn on a full screen ColorRect by EmeraldBurstVfx.cs. Same tone as grayscale.gdshader.

uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;
uniform float amount : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	vec3 c = textureLod(screen_texture, SCREEN_UV, 0.0).rgb;
	float gray = dot(c, vec3(0.299, 0.587, 0.114));
	gray = clamp((gray - 0.5) * 1.15 + 0.5, 0.0, 1.0);
	COLOR = vec4(mix(c, vec3(gray), amount), 1.0);
}
