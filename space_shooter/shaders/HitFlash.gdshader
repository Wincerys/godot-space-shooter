shader_type canvas_item;

uniform float flash_amount : hint_range(0.0, 1.0) = 0.0;
uniform bool remove_magenta = false;
uniform float fade_alpha : hint_range(0.0, 1.0) = 1.0;
uniform vec4 damage_tint : source_color = vec4(1.0);

void fragment()
{
    vec4 texture_color = texture(TEXTURE, UV);
    // Blocks.png uses both bright magenta and dark purple as background keys.
    // Match only those palette colours to preserve purple details in the artwork.
    bool background_key = distance(texture_color.rgb, vec3(1.0, 0.0, 1.0)) < 0.005
        || distance(texture_color.rgb, vec3(185.0 / 255.0, 0.0, 185.0 / 255.0)) < 0.005;
    if (remove_magenta && background_key) {
        texture_color.a = 0.0;
    }

    vec3 final_color = mix(
        texture_color.rgb * damage_tint.rgb,
        vec3(1.0),
        flash_amount
    );

    COLOR = vec4(final_color, texture_color.a * fade_alpha);
}
