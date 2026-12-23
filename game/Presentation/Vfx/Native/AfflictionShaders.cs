namespace VLKT.Presentation.Vfx.Native;

/// <summary>Shader riêng cho hình trạng thái bất lợi trên người: vòng khí xoáy, tinh thể băng, hộ thể nứt vỡ, vết chém.</summary>
public static class AfflictionShaders
{
    /// <summary>
    /// Khí xoáy hình phễu (lưới phẳng 2×2 chia nhỏ, tâm ở gốc): hai nhánh xoắn bị nhiễu xé mép, lòng trũng, vành ngoài tan vào không khí.
    /// Nhánh xoắn theo 1/r và quầng sáng lệch một bên chuyển từ vortexSingularity.js của Eteru-ThreeJS-VFX, SunneV (Apache-2.0).
    /// INSTANCE_CUSTOM: r = seed, g = độ đục, b = chiều quay (0 hoặc 1).
    /// </summary>
    public const string Swirl = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 deep : source_color = vec3(0.62, 0.30, 0.03);
uniform vec3 body : source_color = vec3(0.98, 0.66, 0.12);
uniform vec3 high : source_color = vec3(1.0, 0.94, 0.62);
uniform float clock = 0.0;
varying flat vec4 inst;
varying vec2 flat_at;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  flat_at = VERTEX.xz;
  float r = length(flat_at), a = atan(flat_at.y, flat_at.x);
  VERTEX.y += r * r * 0.42 + 0.10 * r * sin(a + clock * 1.7);
}
void fragment(){
  float r = length(flat_at);
  if (r >= 1.0) discard;
  float way = mix(-1.0, 1.0, inst.b);
  float a = atan(flat_at.y, flat_at.x) * way;
  float turn = a + 2.6 / (r + 0.32) - clock * 4.2;
  vec2 drift = vec2(cos(turn), sin(turn)) * r * 2.4 + inst.r * 17.0;
  float n = fbm(drift), fine = fbm(drift * 3.1 + 4.0);
  float arm = 0.5 + 0.5 * sin(turn * 2.0 + (n - 0.5) * 2.6);
  float strand = smoothstep(0.42, 0.95, arm + (fine - 0.5) * 0.45);
  float rim = smoothstep(0.02, 0.22, r) * (1.0 - smoothstep(0.55, 1.0, r + (n - 0.5) * 0.35));
  float lit = 0.72 + 0.28 * cos(a - clock * 1.1);
  float haze = 0.06 * rim;
  float al = clamp((strand * rim + haze) * lit, 0.0, 1.0) * inst.g;
  if (al <= 0.004) discard;
  vec3 col = mix(deep, body, smoothstep(0.1, 0.65, strand));
  col = mix(col, high, smoothstep(0.78, 1.0, strand * lit) * 0.75);
  ALBEDO = col * al * 1.45;
  ALPHA = al * 0.75;
}";

    /// <summary>
    /// Ba vết chém chéo trên ngực (tấm vuông quay về camera, đặt trước lớp áo để góc nào cũng thấy): lòng sẫm, mép rực, máu chảy dài từ vết.
    /// INSTANCE_CUSTOM: r = seed, g = độ đục, b = phần đã rạch, a = độ rực.
    /// </summary>
    public const string Gash = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 pit : source_color = vec3(0.09, 0.0, 0.0);
uniform vec3 blood : source_color = vec3(0.60, 0.015, 0.01);
uniform vec3 hot : source_color = vec3(1.0, 0.22, 0.10);
uniform float clock = 0.0;
varying flat vec4 inst;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  vec3 c = MODEL_MATRIX[3].xyz;
  float s = length(MODEL_MATRIX[0].xyz);
  vec3 toward = normalize(INV_VIEW_MATRIX[3].xyz - c);
  POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(c + toward * s * 0.62 + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s, 1.0);
}
void fragment(){
  vec2 p = vec2(UV.x - 0.5, 0.5 - UV.y) * 2.0;
  float seed = inst.r * 19.0, rough = fbm(p * 7.0 + seed) - 0.5;
  float cut = 0.0, core = 0.0, glow = 0.0, run = 0.0;
  for (int i = 0; i < 3; i++) {
    float k = float(i) - 1.0;
    // Trục vết: từ vai trên phải xuống hông trái, hơi cong.
    vec2 seat = vec2(0.06 * k, -0.30 * k + 0.08), o = p - seat;
    float along = dot(o, vec2(-0.80, -0.60)), off = dot(o, vec2(-0.60, 0.80)) + 0.16 * along * along + rough * 0.035;
    float half_long = 0.66 - 0.10 * abs(k), u = along / half_long;
    float open = step(u * 0.5 + 0.5, clamp(inst.b * 1.5 - 0.17 * float(i), 0.0, 1.0));
    float w = 0.074 * pow(max(0.0, 1.0 - u * u), 0.8) * open, d = abs(off);
    cut = max(cut, (1.0 - smoothstep(w * 0.72, w + 0.001, d)) * step(0.004, w));
    core = max(core, (1.0 - smoothstep(w * 0.2, w * 0.62 + 0.001, d)) * step(0.004, w));
    glow = max(glow, exp(-d * 17.0) * (1.0 - smoothstep(0.4, 1.1, abs(u))) * open);
    for (int j = 0; j < 2; j++) {
      // Máu chảy thẳng xuống từ hai chỗ trên mỗi vết.
      float q = (float(j) - 0.45) * 0.62 + 0.13 * k, len = 0.18 + 0.26 * hash(vec2(k + 3.0, float(j) + seed));
      vec2 from = seat + vec2(-0.80, -0.60) * q * half_long;
      float fall = from.y - p.y, side_off = abs(p.x - from.x + 0.012 * sin(p.y * 17.0));
      float thin = side_off - 0.008 * smoothstep(len * 0.7, len, fall);
      run = max(run, (1.0 - smoothstep(0.010, 0.022, thin)) * step(0.0, fall) * step(fall, len * smoothstep(0.4, 1.0, inst.b)));
    }
  }
  float solid = max(cut, run * 0.92), al = clamp(solid + glow * (0.22 + 0.35 * inst.a), 0.0, 1.0) * inst.g;
  if (al <= 0.004) discard;
  vec3 col = mix(blood, hot, clamp((cut - core) * (0.45 + 0.75 * inst.a), 0.0, 1.0));
  col = mix(col, pit, core * (0.8 - 0.35 * inst.a));
  col = mix(hot * 0.8, col, solid);
  ALBEDO = col * al * (1.0 + 0.5 * inst.a);
  ALPHA = max(solid * 0.95, glow * 0.12) * inst.g;
}";

    /// <summary>
    /// Tinh thể băng (lưới <see cref="ElementMeshes.Spike"/>): lòng xanh sâu, mặt vát bắt sáng khác nhau, gốc phủ sương trắng, cạnh sáng.
    /// Cách chia mặt sáng tối chuyển từ frost.js / iceRibbons.js của Eteru-ThreeJS-VFX, SunneV (Apache-2.0).
    /// INSTANCE_CUSTOM: r = seed, g = độ đục, b = phần đã phủ sương.
    /// </summary>
    public const string Ice = @"
shader_type spatial;
render_mode blend_mix, cull_back, depth_draw_always, shadows_disabled, specular_schlick_ggx;
uniform vec3 deep : source_color = vec3(0.10, 0.34, 0.58);
uniform vec3 pale : source_color = vec3(0.62, 0.86, 0.97);
uniform vec3 rime : source_color = vec3(0.93, 0.98, 1.0);
varying flat vec4 inst;
varying vec3 obj;
varying vec3 facet;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM; obj = VERTEX; facet = NORMAL; }
void fragment(){
  float n = fbm(obj.xy * 7.0 + obj.zx * 5.0 + inst.r * 19.0);
  float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
  float cut = 0.5 + 0.5 * dot(normalize(facet), normalize(vec3(0.5, 0.45, 0.6)));
  float vein = smoothstep(0.06, 0.0, abs(n - 0.5)) * 0.5;
  vec3 col = mix(deep, pale, clamp(cut * 0.75 + vein + obj.y * 0.25, 0.0, 1.0));
  float snow = smoothstep(0.42, 0.0, obj.y + (n - 0.5) * 0.4) * inst.b;
  col = mix(col, rime, clamp(snow + edge * 0.55, 0.0, 1.0));
  ALBEDO = col * 0.85;
  ROUGHNESS = mix(0.08, 0.7, snow);
  SPECULAR = 0.8;
  EMISSION = col * (0.16 + 0.35 * edge);
  ALPHA = clamp(mix(0.72, 0.96, max(edge, snow)) * inst.g, 0.0, 1.0);
}";

    /// <summary>
    /// Khí hộ thể đang nứt vỡ (lưới <see cref="GuMeshes.Shell"/>): mảnh theo ô Voronoi, cạnh rực đỏ, từng mảnh lần lượt bong mất rồi mới liền lại.
    /// Nhịp vỡ từng mảnh và ánh cạnh chuyển từ wardFracture.js của Eteru-ThreeJS-VFX, SunneV (Apache-2.0).
    /// INSTANCE_CUSTOM: r = seed, g = độ đục, b = nhịp loé.
    /// </summary>
    public const string Fracture = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 plate : source_color = vec3(0.72, 0.42, 0.16);
uniform vec3 crack : source_color = vec3(1.0, 0.20, 0.06);
uniform vec3 hot : source_color = vec3(1.0, 0.78, 0.45);
uniform float clock = 0.0;
varying flat vec4 inst;
const vec2 GRID = vec2(9.0, 6.0);
float hash1(vec2 p){ return fract(sin(dot(p, vec2(41.3, 289.1))) * 45758.5); }
vec2 seat(vec2 c){ c.x = mod(c.x, GRID.x); return 0.14 + 0.72 * vec2(hash1(c + 1.7), hash1(c + 8.3)); }
void vertex(){ inst = INSTANCE_CUSTOM; }
void fragment(){
  vec2 p = UV * GRID, base = floor(p), f = fract(p), near_cell = vec2(0.0);
  float d1 = 9.0, d2 = 9.0;
  for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
    vec2 g = vec2(float(i), float(j));
    float d = length(g + seat(base + g) - f);
    if (d < d1) { d2 = d1; d1 = d; near_cell = base + g; } else if (d < d2) d2 = d;
  }
  near_cell.x = mod(near_cell.x, GRID.x);
  float id = hash1(near_cell + inst.r * 7.0);
  float life = fract(clock * (0.16 + 0.1 * id) + id * 3.0);
  // Mảnh còn: 0..0.45; rực lên rồi bong: tới 0.55; khuyết: phần còn lại.
  float whole = smoothstep(0.0, 0.12, life) * (1.0 - smoothstep(0.47, 0.55, life));
  float snap = smoothstep(0.38, 0.47, life) * (1.0 - smoothstep(0.47, 0.56, life));
  float seam = 1.0 - smoothstep(0.015, 0.085, d2 - d1);
  float glow_seam = 1.0 - smoothstep(0.0, 0.24, d2 - d1);
  float rim = pow(1.0 - abs(dot(normalize(NORMAL), VIEW)), 1.6);
  float poles = smoothstep(0.03, 0.2, UV.y) * (1.0 - smoothstep(0.80, 0.97, UV.y));
  float heat = seam * (0.75 + 0.5 * snap + inst.b) + glow_seam * 0.22 + snap * 0.55;
  float skin = (0.12 + 0.34 * rim) * (0.7 + 0.5 * id);
  float al = clamp((skin + heat * 0.8) * whole, 0.0, 1.0) * poles * inst.g;
  if (al <= 0.004) discard;
  vec3 col = mix(plate, crack, clamp(heat, 0.0, 1.0));
  col = mix(col, hot, clamp(seam * snap + seam * inst.b, 0.0, 1.0) * 0.7);
  ALBEDO = col * al * (1.0 + 0.5 * heat);
  ALPHA = al * 0.62;
}";
}
