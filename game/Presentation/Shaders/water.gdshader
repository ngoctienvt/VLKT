shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, diffuse_burley, specular_schlick_ggx;

// Authentic WC3-inspired turquoise moat & river water with animated surface texture
uniform sampler2D water_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform bool has_water_tex = false;
uniform vec3 shallow_color : source_color = vec3(0.14, 0.50, 0.58);
uniform vec3 deep_color : source_color = vec3(0.05, 0.24, 0.36);
uniform vec3 foam_color : source_color = vec3(0.70, 0.88, 0.92);
uniform float wave_speed = 0.35;
uniform float wave_height = 0.03;

varying vec3 v_world_pos;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
    vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    float w = vnoise(wp.xz * 0.4 + vec2(TIME * wave_speed * 0.5, TIME * wave_speed * 0.3));
    VERTEX.y += (w - 0.5) * wave_height;
    v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 uv1 = v_world_pos.xz * 0.22 + vec2(TIME * wave_speed * 0.14, TIME * wave_speed * 0.09);
    vec2 uv2 = v_world_pos.xz * 0.36 - vec2(TIME * wave_speed * 0.10, -TIME * wave_speed * 0.12);

    vec3 water_col;
    float foam;
    if (has_water_tex) {
        vec3 t1 = texture(water_tex, uv1).rgb;
        vec3 t2 = texture(water_tex, uv2).rgb;
        vec3 tex_mix = mix(t1, t2, 0.45);
        float bright = dot(tex_mix, vec3(0.333));
        water_col = mix(deep_color, shallow_color, clamp(0.25 + bright * 0.85, 0.0, 1.0));
        water_col = mix(water_col, water_col * (0.75 + tex_mix * 0.7), 0.55);
        foam = smoothstep(0.68, 0.92, bright) * 0.35;
    } else {
        float n = vnoise(uv1 * 2.5) * 0.6 + vnoise(uv2 * 2.5) * 0.4;
        water_col = mix(deep_color, shallow_color, clamp(0.3 + n * 0.6, 0.0, 1.0));
        foam = smoothstep(0.74, 0.94, n) * 0.28;
    }

    float fresnel = pow(1.0 - clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0), 3.0);
    ALBEDO = mix(water_col, foam_color, clamp(foam + fresnel * 0.18, 0.0, 0.65));
    ALPHA = mix(0.76, 0.92, clamp(fresnel * 0.5 + foam, 0.0, 1.0));
    ROUGHNESS = 0.16;
    METALLIC = 0.05;
    SPECULAR = 0.65;
}
