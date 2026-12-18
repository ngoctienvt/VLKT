shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// Authentic Warcraft III 16-Tile Autotile Splatting + 1920x1920 Baked Shadow Map + Cliff Texturing
uniform sampler2DArray tile_atlas : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D tile_map : filter_nearest, repeat_disable;
uniform sampler2D shadow_map : filter_linear, repeat_disable;
uniform sampler2D cliff_tex : source_color, filter_linear_mipmap, repeat_enable;

uniform bool has_atlas = false;
uniform bool has_shadow_map = false;
uniform bool has_cliff_tex = false;

uniform float offset_x = -480.0;
uniform float offset_y = -480.0;
uniform float cell_size = 2.0;
uniform int cells_x = 480;
uniform int cells_y = 480;
uniform float cliff_slope_threshold = 0.68;

varying vec3 v_world_pos;
varying vec3 v_world_normal;

const vec2 SLOT_SIZE = vec2(0.125, 0.25); // 8x4 normalized tile sheet (512x256)
const vec2 HALF_TEXEL = vec2(0.5 / 512.0, 0.5 / 256.0);

vec4 sample_slot(int tile_idx, int col, int row, vec2 local_uv, vec2 grad_x, vec2 grad_y) {
    vec2 clamped = clamp(local_uv, vec2(0.008), vec2(0.992));
    vec2 origin = vec2(float(col), float(row)) * SLOT_SIZE;
    vec2 uv = origin + HALF_TEXEL + clamped * (SLOT_SIZE - HALF_TEXEL * 2.0);
    return textureGrad(tile_atlas, vec3(uv, float(tile_idx)), grad_x, grad_y);
}

vec4 sample_solid(int tile_idx, int variation, vec2 local_uv, vec2 grad_x, vec2 grad_y) {
    int col;
    int row;
    if (variation == 16) {
        col = 3;
        row = 3;
    } else if (variation >= 17) {
        col = 0;
        row = 0;
    } else {
        int v = clamp(variation, 0, 15);
        col = 4 + (v & 3);
        row = v >> 2;
    }
    return sample_slot(tile_idx, col, row, local_uv, grad_x, grad_y);
}

void vertex() {
    v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    v_world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
    vec3 col;
    if (has_atlas) {
        float fx = (v_world_pos.x - offset_x) / cell_size;
        float fy = (-v_world_pos.z - offset_y) / cell_size;

        int cx = clamp(int(floor(fx)), 0, cells_x - 1);
        int cy = clamp(int(floor(fy)), 0, cells_y - 1);

        // Local cell UV: u = 0..1 (West->East), v = 0..1 (North/Top -> South/Bottom)
        vec2 local_uv = vec2(fx - float(cx), 1.0 - (fy - float(cy)));
        vec2 cont_uv = vec2(fx, -fy);
        vec2 grad_x = dFdx(cont_uv) * SLOT_SIZE;
        vec2 grad_y = dFdy(cont_uv) * SLOT_SIZE;

        vec4 c00 = texelFetch(tile_map, ivec2(cx,     cy),     0); // BL (South-West)
        vec4 c10 = texelFetch(tile_map, ivec2(cx + 1, cy),     0); // BR (South-East)
        vec4 c01 = texelFetch(tile_map, ivec2(cx,     cy + 1), 0); // TL (North-West)
        vec4 c11 = texelFetch(tile_map, ivec2(cx + 1, cy + 1), 0); // TR (North-East)

        int f00 = int(round(c00.a * 255.0));
        int f10 = int(round(c10.a * 255.0));
        int f01 = int(round(c01.a * 255.0));
        int f11 = int(round(c11.a * 255.0));

        // Boundary darkening (WC3 map boundary flags bits 3 & 4 = 24)
        bool is_boundary = ((f00 & f10 & f01 & f11) & 24) != 0;

        int t00 = clamp(int(round(c00.r * 255.0)), 0, 15);
        int t10 = clamp(int(round(c10.r * 255.0)), 0, 15);
        int t01 = clamp(int(round(c01.r * 255.0)), 0, 15);
        int t11 = clamp(int(round(c11.r * 255.0)), 0, 15);
        int gv00 = int(round(c00.g * 255.0));

        // Layer 0 (Base): lowest tile index drawn solid with cell variation
        int t_cur = min(min(t00, t10), min(t01, t11));
        col = sample_solid(t_cur, gv00, local_uv, grad_x, grad_y).rgb;

        // Layers 1..3: composite higher-index tiles in ascending order via WC3 4-corner bitmask
        for (int pass = 0; pass < 3; pass++) {
            int t_next = 99;
            if (t00 > t_cur) t_next = min(t_next, t00);
            if (t10 > t_cur) t_next = min(t_next, t10);
            if (t01 > t_cur) t_next = min(t_next, t01);
            if (t11 > t_cur) t_next = min(t_next, t11);
            if (t_next >= 16) break;

            int mask = (t10 >= t_next ? 1 : 0)
                     | (t00 >= t_next ? 2 : 0)
                     | (t11 >= t_next ? 4 : 0)
                     | (t01 >= t_next ? 8 : 0);

            vec4 overlay = sample_slot(t_next, mask & 3, mask >> 2, local_uv, grad_x, grad_y);
            col = mix(col, overlay.rgb, overlay.a);
            t_cur = t_next;
        }

        // Cliff faces: blend authentic WC3 cliff texture on steep cliff steps (non-ramp)
        int l00 = int(round(c00.b * 255.0));
        int l10 = int(round(c10.b * 255.0));
        int l01 = int(round(c01.b * 255.0));
        int l11 = int(round(c11.b * 255.0));
        bool is_ramp = ((f00 | f10 | f01 | f11) & 1) != 0;
        bool is_cliff_cell = !is_ramp && (l00 != l10 || l00 != l01 || l00 != l11);
        float slope = clamp(v_world_normal.y, 0.0, 1.0);
        float cliff_mask = is_cliff_cell
            ? (1.0 - smoothstep(cliff_slope_threshold - 0.10, cliff_slope_threshold + 0.14, slope))
            : 0.0;

        if (cliff_mask > 0.01) {
            vec3 cliff_col = vec3(0.38, 0.35, 0.31);
            if (has_cliff_tex) {
                vec2 cliff_uv = vec2((v_world_pos.x + v_world_pos.z) * 0.25, -v_world_pos.y * 0.35);
                cliff_col = texture(cliff_tex, cliff_uv).rgb;
            }
            col = mix(col, cliff_col, cliff_mask);
        }

        // Crisp 1920x1920 WC3 baked shadow map (buildings, trees, walls)
        if (has_shadow_map) {
            vec2 shd_uv = clamp(vec2(fx / float(cells_x), fy / float(cells_y)), vec2(0.0), vec2(1.0));
            float shd = texture(shadow_map, shd_uv).r;
            col *= mix(1.0, 0.56, shd);
        }

        if (is_boundary) {
            col *= 0.12;
        }
    } else {
        col = COLOR.rgb;
    }

    ALBEDO = col;
    ROUGHNESS = 0.90;
    METALLIC = 0.0;
    SPECULAR = 0.18;
}
