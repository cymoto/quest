// Small motion for the story scene pictures, with no extra frames drawn: lamps and glows flicker, stars
// twinkle, fog drifts across, and the storm gets the odd lightning flash.
//
// A canvas_item shader is a tiny program the graphics card runs for every pixel of a 2D node. Here the node
// is the TextureRect that shows the 96x54 picture. fragment() reads the picture's colour at this pixel
// (texture(TEXTURE, UV)), changes it, and writes the result to COLOR. UV is where we are in the picture,
// from (0, 0) at the top-left to (1, 1) at the bottom-right. TIME is seconds since the game started.
// Uniforms are settings the game sets from C# (StorySceneMotion.cs), so one shader serves every scene.
shader_type canvas_item;

uniform float flicker_strength = 0.18;
uniform float fog_amount = 0.0;
uniform vec4 fog_colour : source_color = vec4(0.78, 0.82, 0.9, 1.0);
uniform float lightning_every = 0.0;   // seconds between lightning flashes; 0 means none

// A repeatable pseudo-random number from 0 to 1 for a point: the same point always gives the same number.
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

// Smooth random hills and valleys ("value noise"): blends the hash of the four nearest whole points.
float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

// Warm lamp, candle and gold pixels, and the teal-green ghost glow, are the ones that flicker.
bool is_light(vec3 c) {
	bool warm = c.r > 0.9 && c.g > 0.8 && c.b < 0.75;
	bool ghostly = c.g > 0.85 && c.r < 0.6;
	return warm || ghostly;
}

bool is_star(vec3 c, vec2 uv) {
	return uv.y < 0.5 && distance(c, vec3(0.91, 0.886, 0.816)) < 0.03;
}

void fragment() {
	// When fragment() starts, COLOR already holds this pixel of the texture times the node's Modulate tint.
	// (Multiplying by texture(TEXTURE, UV) again would square every colour and darken the picture.)
	vec4 pixel = COLOR;
	// Work in whole picture pixels so every effect moves in crisp pixel steps, like the art.
	vec2 px = floor(UV / TEXTURE_PIXEL_SIZE);
	// Time stepped at 10 frames a second, so the flicker reads as hand-drawn frames, not a smooth blur.
	float t = floor(TIME * 10.0) / 10.0;

	if (is_light(pixel.rgb)) {
		float wobble = noise(vec2(px.x * 0.15 + px.y * 0.1, t * 6.0)) - 0.5;
		pixel.rgb *= 1.0 + flicker_strength * 2.0 * wobble;
	}
	if (is_star(pixel.rgb, UV)) {
		float twinkle = step(0.85, hash(px + floor(TIME * 2.0)));
		pixel.rgb *= 1.0 - 0.5 * twinkle;
	}
	if (fog_amount > 0.0) {
		// Two layers of noise sliding left at different speeds; thicker near the ground (bottom of the picture).
		float n = noise(vec2(px.x * 0.07 + TIME * 0.5, px.y * 0.2)) * 0.65
		        + noise(vec2(px.x * 0.15 + TIME * 0.9, px.y * 0.3 + 7.0)) * 0.35;
		float a = fog_amount * smoothstep(0.35, 0.8, n) * (0.3 + 0.7 * UV.y);
		a = floor(a * 12.0) / 12.0;       // a few fixed steps keep the fog pixel-art banded
		pixel.rgb = mix(pixel.rgb, fog_colour.rgb, a);
	}
	if (lightning_every > 0.0) {
		float since = mod(TIME, lightning_every);
		float flash = (since < 0.08 || (since > 0.16 && since < 0.22)) ? 1.0 : 0.0;
		pixel.rgb = mix(pixel.rgb, vec3(0.9, 0.95, 1.0), flash * 0.45);
	}
	COLOR = pixel;
}
