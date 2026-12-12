// Hit flash: paints a sprite a solid colour (white by default) for a moment when it is hit.
//
// A *shader* is a small program the graphics card runs for every pixel it draws. "canvas_item" shaders are
// the kind used by 2D nodes (sprites, labels, anything under a CanvasLayer). The fragment() function below
// runs once per pixel and decides that pixel's final colour.
//
// A *uniform* is a setting the game can change from code while the shader runs: HitReaction sets
// `flash` from 1 (all white) down to 0 (normal) with a tween, so the white fades out over a few frames.
// We can't do this with the sprite's Modulate colour, because Modulate *multiplies*: a black pixel times
// any colour stays black, so multiplying can never turn a dark sprite white.
shader_type canvas_item;

uniform float flash : hint_range(0.0, 1.0) = 0.0;
uniform vec4 flash_colour : source_color = vec4(1.0, 1.0, 1.0, 1.0);

void fragment() {
	// TEXTURE/UV give the sprite's own pixel; COLOR already holds the node's Modulate tint.
	vec4 pixel = texture(TEXTURE, UV) * COLOR;
	// mix(a, b, t) blends from a (t = 0) to b (t = 1). Alpha is kept, so see-through pixels stay see-through.
	pixel.rgb = mix(pixel.rgb, flash_colour.rgb, flash);
	COLOR = pixel;
}
