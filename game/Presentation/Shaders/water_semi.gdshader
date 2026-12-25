shader_type spatial;
render_mode blend_mix, depth_draw_always, cull_disabled, specular_schlick_ggx;

// Nước semi-realistic, tách theo đúng đường đi của ánh sáng:
// - Phần nhìn xuyên xuống đáy (EMISSION): ảnh cảnh dưới nước bị khúc xạ, thêm vân sáng caustic, rồi bị nước hấp thụ
//   (đỏ mất trước, lục và lam mất sau). Ảnh này đã được chiếu sáng nên không nhân đèn lần nữa.
// - Màu của khối nước và bọt (ALBEDO): nhận nắng, bóng đổ và đèn, nên tự tối đi khi về đêm.
// - Phản chiếu (RADIANCE): dò tia trong ảnh màn hình để soi bờ, cây, cầu; chỗ không trúng dùng bầu trời của khu.
// Sóng, hấp thụ và caustic dựa theo Water Shader Lab, https://github.com/dxu/water-shader-lab (giấy phép MIT, Copyright (c) 2026 dxu).
// Hàm hash2 theo "Hash without Sine", David Hoskins (giấy phép MIT).

uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;

uniform vec3 absorption = vec3(2.3, 0.72, 0.56); // 1/m, theo kênh đỏ, lục, lam
uniform vec3 scatter_color = vec3(0.012, 0.145, 0.150);
uniform vec3 foam_color = vec3(0.80, 0.88, 0.86);
uniform float wave_strength = 1.35;
uniform float refraction_strength = 1.0;
uniform float caustic_scale = 1.15;      // ô vân sáng trên 1 m
uniform float caustic_strength = 1.0;
uniform float reflectivity = 1.0;        // 0..1: 1 = phản chiếu 8% khi nhìn thẳng xuống
uniform float glint_strength = 1.0;
uniform float wave_shading = 2.4;        // sườn sóng sáng tối rõ tới đâu
uniform vec3 silt_color = vec3(0.92, 0.98, 0.80); // lớp phù sa phủ đáy, kéo cỏ dưới nước về màu bùn rêu
uniform float silt = 0.62;
uniform float foam_width = 0.075;        // độ sâu (m) còn có bọt quanh bờ
uniform float vertex_wave_height = 0.04;
uniform float rain_rate = 0.0;

const int SSR_STEPS = 14;

varying vec3 v_world;

vec2 hash2(vec2 p) {
    vec3 q = fract(p.xyx * vec3(0.1031, 0.11369, 0.13787));
    q += dot(q, q.yzx + 19.19);
    return fract((q.xx + q.yz) * q.zy);
}

// Nhiễu mượt kèm đạo hàm: x = giá trị 0..1, yz = độ dốc theo p.
vec3 noise_d(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f), du = 6.0 * f * (1.0 - f);
    float a = hash2(i).x, b = hash2(i + vec2(1.0, 0.0)).x;
    float c = hash2(i + vec2(0.0, 1.0)).x, d = hash2(i + vec2(1.0, 1.0)).x;
    float k = a - b - c + d;
    return vec3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y,
                du * vec2(b - a + k * u.y, c - a + k * u.x));
}

// Độ dốc mặt nước: vài sóng dài có hướng, cộng gợn gió nhỏ trôi khác chiều.
vec2 wave_slope(vec2 x, float t, float fine) {
    vec2 s = 0.030 * vec2(0.92, 0.39) * cos(dot(x, vec2(1.10, 0.47)) + t * 1.15);
    s += 0.026 * vec2(-0.45, 0.89) * cos(dot(x, vec2(-0.83, 1.65)) + t * 1.45);
    s += 0.020 * vec2(0.71, 0.70) * cos(dot(x, vec2(2.05, 2.02)) - t * 1.80);
    s += 0.050 * noise_d(x * 0.85 + t * vec2(0.17, -0.23)).yz;
    s += 0.055 * noise_d(x * vec2(1.7, 2.6) - t * vec2(0.42, 0.31)).yz;
    s += 0.040 * fine * noise_d(x * vec2(4.9, 6.3) + t * vec2(-0.55, 0.78)).yz;
    return s * wave_strength;
}

// Vân sáng dưới đáy: ranh giới giữa các ô Voronoi đang chuyển động.
float caustic(vec2 p, float t, float sharp) {
    vec2 g = floor(p), w = fract(p);
    float a = 8.0, b = 8.0;
    for (int j = -1; j <= 1; j++) {
        for (int i = -1; i <= 1; i++) {
            vec2 cell = vec2(float(i), float(j));
            vec2 d = cell + 0.5 + 0.382 * sin(TAU * hash2(g + cell) + t * 0.9) - w;
            float l = dot(d, d);
            b = min(b, max(a, l));
            a = min(a, l);
        }
    }
    float h = sqrt(b) - sqrt(a);
    return exp(-sharp * h) + 0.30 * exp(-5.0 * h);
}

vec3 scene_view_pos(vec2 uv, mat4 inv_proj) {
    float d = textureLod(depth_tex, uv, 0.0).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    d = d * 2.0 - 1.0; // OpenGL: NDC z từ -1 đến 1
#endif
    vec4 v = inv_proj * vec4(uv * 2.0 - 1.0, d, 1.0);
    return v.xyz / v.w;
}

vec2 project_uv(vec3 view_pos, mat4 proj) {
    vec4 q = proj * vec4(view_pos, 1.0);
    return q.xy / q.w * 0.5 + 0.5;
}

// Dò tia phản xạ trong ảnh màn hình. a = độ tin cậy, 0 khi tia ra khỏi màn hình hoặc không chạm gì.
vec4 trace_reflection(vec3 origin, vec3 dir, float jitter, mat4 proj, mat4 inv_proj) {
    float prev = 0.0, dist = 0.22 * (0.9 + 0.2 * jitter);
    for (int i = 0; i < SSR_STEPS; i++) {
        vec3 p = origin + dir * dist;
        vec2 uv = project_uv(p, proj);
        if (p.z > -0.3 || any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) break;
        float behind = scene_view_pos(uv, inv_proj).z - p.z;
        if (behind > 0.0 && behind < (dist - prev) * 1.2 + 0.4) {
            float lo = prev, hi = dist;
            for (int k = 0; k < 4; k++) {
                float mid = 0.5 * (lo + hi);
                vec3 m = origin + dir * mid;
                if (scene_view_pos(project_uv(m, proj), inv_proj).z > m.z) hi = mid; else lo = mid;
            }
            uv = project_uv(origin + dir * hi, proj);
            vec2 edge = smoothstep(vec2(0.0), vec2(0.08), min(uv, 1.0 - uv));
            float fade = edge.x * edge.y * (1.0 - smoothstep(12.0, 30.0, hi));
            return vec4(min(textureLod(screen_tex, uv, 1.0).rgb, vec3(4.0)), fade);
        }
        prev = dist;
        dist *= 1.42;
    }
    return vec4(0.0);
}

void vertex() {
    vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    VERTEX.y += (noise_d(wp.xz * 0.25 + TIME * 0.15).x - 0.5) * vertex_wave_height;
    v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    vec2 x = v_world.xz;
    float t = TIME;
    vec2 slope = wave_slope(x, t, 1.0 - smoothstep(35.0, 75.0, -VERTEX.z));
    if (rain_rate > 0.001) {
        vec2 cell = x * 1.3;
        vec2 seed = hash2(floor(cell));
        float age = fract(t * (1.35 + 0.58 * seed.x) + seed.y * 9.2);
        vec2 d = fract(cell) - 0.5 + 0.18 * cos(seed * 62.0);
        float r = length(d);
        float ring = (1.0 - smoothstep(0.0, 0.05, abs(r - 0.36 * age))) * (1.0 - age) * smoothstep(0.02, 0.22, age);
        slope += d / max(r, 0.01) * ring * rain_rate * 0.55;
    }
    vec3 n = normalize(vec3(-slope.x, 1.0, -slope.y));
    NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);

    // Khúc xạ: lệch điểm nhìn dưới đáy theo góc bẻ của tia; bỏ lệch nếu điểm mới nằm trên mặt nước.
    vec3 ray = normalize(v_world - CAMERA_POSITION_WORLD);
    vec3 bottom = (INV_VIEW_MATRIX * vec4(scene_view_pos(SCREEN_UV, INV_PROJECTION_MATRIX), 1.0)).xyz;
    float depth = max(v_world.y - bottom.y, 0.0);
    vec3 bend = refract(ray, n, 0.752) - refract(ray, vec3(0.0, 1.0, 0.0), 0.752);
    vec3 shifted = bottom + bend * min(length(bottom - v_world), 1.4) * refraction_strength;
    vec2 uv = project_uv((VIEW_MATRIX * vec4(shifted, 1.0)).xyz, PROJECTION_MATRIX);
    vec3 seen = (INV_VIEW_MATRIX * vec4(scene_view_pos(uv, INV_PROJECTION_MATRIX), 1.0)).xyz;
    if (seen.y > v_world.y || any(lessThan(uv, vec2(0.001))) || any(greaterThan(uv, vec2(0.999)))) {
        uv = SCREEN_UV;
        seen = bottom;
    }
    vec3 bed = textureLod(screen_tex, uv, 0.0).rgb;
    // Nén quãng đường ở chỗ sâu để nước không đục kịt, vẫn còn thấy lờ mờ đáy.
    float path = 1.25 * (1.0 - exp(-length(seen - v_world) / 1.25));
    bed = mix(bed, dot(bed, vec3(0.30, 0.50, 0.20)) * silt_color, silt * smoothstep(0.05, 0.45, depth));

    // Caustic chỉ nhân lên ánh sáng sẵn có dưới đáy, nên chỗ khuất bóng và ban đêm tự mờ theo.
    if (caustic_strength > 0.0 && depth < 3.0) {
        vec2 q = seen.xz + slope * 0.9;
        // Bẻ cong lưới ô ở hai cỡ, nếu không vân sáng đều như tổ ong.
        q += 0.30 * noise_d(q * 0.8 + 0.10 * t).yz + 0.11 * noise_d(q * 2.6 - 0.16 * t).yz
            + 0.05 * sin(q.yx * 6.1 + vec2(0.7, -0.54) * t);
        float patches = noise_d(q * 0.42 + vec2(0.09, -0.06) * t).x;
        float light = caustic(q * caustic_scale + vec2(0.05, -0.07) * t, t, mix(7.0, 17.0, patches));
        patches = 0.12 + 1.15 * smoothstep(0.25, 0.85, patches);
        bed *= 1.0 + vec3(0.95, 1.20, 1.10) * light * patches * caustic_strength
            * smoothstep(0.03, 0.35, depth) * (1.0 - smoothstep(1.6, 3.0, depth));
    }
    vec3 through = exp(-path * absorption);

    // Bọt: viền mảnh sát bờ, phập phồng và rách theo nhiễu.
    float lace = noise_d(x * 2.6 + t * vec2(0.16, -0.12)).x * 0.55 + noise_d(x * 7.5 - t * vec2(0.21, 0.17)).x * 0.45;
    float reach = foam_width * (0.75 + 0.35 * sin(t * 0.8 + 5.0 * noise_d(x * 0.4).x));
    float foam = (1.0 - smoothstep(0.0, reach, depth)) * smoothstep(0.46, 0.70, lace) * 0.5;

    float fresnel = 0.08 * reflectivity + 0.9 * pow(1.0 - clamp(dot(-ray, n), 0.0, 1.0), 5.0);
    vec3 reflected = reflect(normalize(VERTEX), NORMAL);
    float jitter = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
    RADIANCE = trace_reflection(VERTEX, reflected, jitter, PROJECTION_MATRIX, INV_PROJECTION_MATRIX);

    float shade = max(1.0 + dot(slope, vec2(-0.55, 0.84)) * wave_shading, 0.3);
    ALBEDO = mix(scatter_color * (1.0 - through) * shade, foam_color, foam);
    EMISSION = bed * through * shade * (1.0 - foam) * (1.0 - fresnel);
    ALPHA = smoothstep(0.0, 0.05, depth); // mép bờ mờ dần để không lộ cạnh lưới
    ROUGHNESS = mix(0.08, 0.8, foam);
    METALLIC = 0.0;
    SPECULAR = reflectivity * (1.0 - foam);
}

void light() {
    DIFFUSE_LIGHT += clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI;
    // Lóe nắng: phóng to độ nghiêng của gợn nhỏ, vì lưới sóng thưa hơn mặt nước thật.
    vec3 up = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
    vec3 n = normalize(NORMAL + (NORMAL - up) * 1.6);
    float s = max(dot(reflect(-VIEW, n), LIGHT), 0.0);
    float sparkle = smoothstep(0.52, 0.80, noise_d(v_world.xz * vec2(7.0, 15.0) + TIME * vec2(0.9, -1.3)).x);
    SPECULAR_LIGHT += LIGHT_COLOR * ATTENUATION * glint_strength * (1.0 - ROUGHNESS)
        * (0.05 * pow(s, 40.0) + sparkle * (0.35 * pow(s, 70.0) + 1.2 * pow(s, 500.0)));
}
