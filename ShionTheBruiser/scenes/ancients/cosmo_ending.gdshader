// Cosmo's ending: a dreamy backdrop like the Mystery Dungeon personality test. The two zigzag strips run down both
// sides of the screen (mirrored), scrolling at different speeds over a pale yellow fill. The whole picture's hue
// and saturation are driven by cosmo_ending.gd. The strips' white is their transparent part.
shader_type canvas_item;

uniform sampler2D light_strip : filter_nearest, repeat_enable;
uniform sampler2D dark_strip : filter_nearest, repeat_enable;
uniform vec4 base_color : source_color = vec4(0.973, 0.969, 0.757, 1.0);
uniform vec2 rect_size = vec2(1920.0, 1080.0);
// Screen pixels per sprite pixel
uniform float pixel_scale = 5.0;
uniform float light_speed = 45.0;
uniform float dark_speed = -28.0;
uniform float hue = 0.0;
uniform float saturation = 1.0;

const vec2 STRIP_SIZE = vec2(147.0, 192.0);

vec3 rgb2hsv(vec3 c) {
	vec4 K = vec4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
	vec4 p = mix(vec4(c.bg, K.wz), vec4(c.gb, K.xy), step(c.b, c.g));
	vec4 q = mix(vec4(p.xyw, c.r), vec4(c.r, p.yzx), step(p.x, c.r));
	float d = q.x - min(q.w, q.y);
	float e = 1.0e-10;
	return vec3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

vec3 hsv2rgb(vec3 c) {
	vec4 K = vec4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
	vec3 p = abs(fract(c.xxx + K.xyz) * 6.0 - K.www);
	return c.z * mix(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
}

// The strip's color at this spot, alpha 0 where it's white (or past its end)
vec4 strip(sampler2D tex, float from_edge, float y, float speed) {
	vec2 uv = vec2(from_edge, y + TIME * speed) / (STRIP_SIZE * pixel_scale);
	if (uv.x >= 1.0) return vec4(0.0);
	vec4 c = texture(tex, uv);
	float white = step(0.98, min(c.r, min(c.g, c.b)));
	return vec4(c.rgb, c.a * (1.0 - white));
}

void fragment() {
	vec2 px = UV * rect_size;
	float half_width = rect_size.x * 0.5;
	float from_edge = half_width - abs(px.x - half_width);
	vec3 col = base_color.rgb;
	vec4 light = strip(light_strip, from_edge, px.y, light_speed);
	col = mix(col, light.rgb, light.a);
	vec4 dark = strip(dark_strip, from_edge, px.y, dark_speed);
	col = mix(col, dark.rgb, dark.a);
	vec3 hsv = rgb2hsv(col);
	hsv.x = fract(hsv.x + hue);
	hsv.y = clamp(hsv.y * saturation, 0.0, 1.0);
	COLOR = vec4(hsv2rgb(hsv), 1.0);
}
