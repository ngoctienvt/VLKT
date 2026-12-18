shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_disabled, diffuse_burley, specular_schlick_ggx;

// Nước semi-realistic: màu theo độ sâu thật (đọc depth buffer), khúc xạ đáy hồ, sóng nhỏ bằng normal nhiễu
// trôi theo thời gian, bọt ở mép bờ và phản chiếu bầu trời theo fresnel. Mặt nước vẫn là lưới nước WC3 của chunk.

uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;

uniform vec3 shallow_color : source_color = vec3(0.17, 0.50, 0.60);
uniform vec3 deep_color : source_color = vec3(0.05, 0.27, 0.44);
uniform vec3 sky_color : source_color = vec3(0.45, 0.66, 0.80);
uniform vec3 foam_color : source_color = vec3(0.92, 0.96, 0.95);
uniform float depth_falloff = 1.8;       // 1/m: càng lớn càng nhanh chuyển sang màu sâu
uniform float clarity_depth = 1.1;       // mét: sâu hơn mức này thì không còn nhìn thấy đáy
uniform float refraction_strength = 0.035;
uniform float wave_scale = 0.35;         // tần số sóng nhỏ (1/m)
uniform float wave_speed = 0.06;
uniform float wave_normal_strength = 0.55;
uniform float foam_width = 0.18;         // mét độ sâu có bọt quanh bờ
uniform float vertex_wave_height = 0.04;

varying vec3 v_world;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
               mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x), u.y);
}

float wave_height(vec2 p) {
    return vnoise(p) * 0.5 + vnoise(p * 2.1 + 7.3) * 0.3 + vnoise(p * 4.3 - 3.1) * 0.2;
}

// Hai lớp sóng trôi ngược hướng; normal lấy từ đạo hàm sai phân của chiều cao.
vec3 wave_normal(vec2 xz, float t) {
    vec2 p1 = xz * wave_scale + vec2(t, t * 0.6);
    vec2 p2 = xz * wave_scale * 1.7 - vec2(t * 0.7, -t * 0.9);
    float e = 0.08;
    float h1 = wave_height(p1), h2 = wave_height(p2);
    float dx = (wave_height(p1 + vec2(e, 0.0)) - h1) + (wave_height(p2 + vec2(e, 0.0)) - h2);
    float dz = (wave_height(p1 + vec2(0.0, e)) - h1) + (wave_height(p2 + vec2(0.0, e)) - h2);
    return normalize(vec3(-dx / e * wave_normal_strength * 0.1, 1.0, -dz / e * wave_normal_strength * 0.1));
}

float scene_view_depth(vec2 uv, mat4 inv_proj) {
    float d = texture(depth_tex, uv).r;
    vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, d, 1.0);
    return -v.z / v.w;
}

void vertex() {
    vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    VERTEX.y += (vnoise(wp.xz * 0.25 + TIME * 0.15) - 0.5) * vertex_wave_height;
    v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float t = TIME * wave_speed;
    vec3 n_world = wave_normal(v_world.xz, t);
    NORMAL = normalize((VIEW_MATRIX * vec4(n_world, 0.0)).xyz);

    float surface_depth = -VERTEX.z;
    float thickness = max(scene_view_depth(SCREEN_UV, INV_PROJECTION_MATRIX) - surface_depth, 0.0);

    // Khúc xạ: lệch UV theo normal sóng; bỏ lệch nếu điểm mới nằm trước mặt nước (vật thể nhô lên).
    vec2 offset = n_world.xz * refraction_strength * clamp(thickness, 0.0, 1.0);
    vec2 ref_uv = SCREEN_UV + offset;
    float ref_thickness = scene_view_depth(ref_uv, INV_PROJECTION_MATRIX) - surface_depth;
    if (ref_thickness < 0.0) {
        ref_uv = SCREEN_UV;
        ref_thickness = thickness;
    }
    ref_thickness = max(ref_thickness, 0.0);
    vec3 below = textureLod(screen_tex, ref_uv, 0.0).rgb;

    float absorb = 1.0 - exp(-ref_thickness * depth_falloff);
    vec3 water = mix(shallow_color, deep_color, absorb);
    float see_bottom = 1.0 - smoothstep(0.0, clarity_depth, ref_thickness);
    vec3 col = mix(water, below * mix(vec3(1.0), shallow_color * 1.6, 0.5), see_bottom * 0.4);

    // Bọt ven bờ: dải mỏng nơi nước nông, vỡ theo nhiễu trôi.
    float foam_noise = vnoise(v_world.xz * 1.8 + vec2(t * 6.0, -t * 4.0)) * 0.6 + vnoise(v_world.xz * 4.5 - t * 9.0) * 0.4;
    float foam = (1.0 - smoothstep(0.0, foam_width, thickness)) * smoothstep(0.35, 0.65, foam_noise + 0.25);

    float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0);
    col = mix(col, sky_color, clamp(0.04 + fresnel * 0.5, 0.0, 0.6));
    col = mix(col, foam_color, foam * 0.8);

    ALBEDO = col;
    ALPHA = smoothstep(0.0, 0.12, thickness); // độ trong do khúc xạ screen_tex đảm nhận; mép bờ mờ dần để không lộ cạnh lưới
    ROUGHNESS = mix(0.06, 0.6, foam);
    METALLIC = 0.0;
    SPECULAR = 0.6;
}
