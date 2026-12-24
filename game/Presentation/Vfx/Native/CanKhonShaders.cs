using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Lưới và shader của Càn Khôn Đại Na Di: luồng lửa có khối, màn sáng, vỏ xoáy chuyển lực.
/// Cách xoắn vỏ, dải xoáy và viền sáng chuyển từ twinVortex.js, waterBarrier.js, vortexSingularity.js
/// của Eteru-ThreeJS-VFX, SunneV (Apache-2.0); đã đổi hình, màu và cách trộn cho nền sáng của Godot.
/// </summary>
public static class CanKhonShaders
{
    private static ArrayMesh? _stream;

    /// <summary>Ống rỗng nhiều đốt: UV.x quanh ống, UV.y từ đuôi (0) tới đầu (1); shader tự uốn theo quỹ đạo.</summary>
    public static ArrayMesh StreamMesh => _stream ??= BuildStream();

    private static ArrayMesh BuildStream()
    {
        const int sides = 16, rings = 46;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i <= rings; i++)
            for (int k = 0; k <= sides; k++)
            {
                float a = k * MathF.Tau / sides, v = i / (float)rings;
                st.SetUV(new Vector2(k / (float)sides, v));
                st.SetNormal(new Vector3(MathF.Cos(a), 0, MathF.Sin(a)));
                st.AddVertex(new Vector3(MathF.Cos(a), v * 2 - 1, MathF.Sin(a)));
            }
        for (int i = 0; i < rings; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = i * (sides + 1) + k, b = a + sides + 1;
                foreach (int x in new[] { a, a + 1, b, a + 1, b + 1, b }) st.AddIndex(x);
            }
        return st.Commit();
    }

    private const string Head = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
";

    /// <summary>
    /// Luồng lửa: đầu tròn sáng, thân cuộn, đuôi rách. INSTANCE_CUSTOM: r = seed, g = độ hiện, b = bề dày so với bán kính quỹ đạo,
    /// a = góc cung (rad); a = 0 thì luồng bay thẳng theo +X.
    /// </summary>
    public const string Stream = Head + @"
uniform vec3 low : source_color;
uniform vec3 mid : source_color;
uniform vec3 high : source_color;
uniform float cover = 0.5;
uniform float intensity = 1.5;
" + ElementShaders.Noise + @"
vec3 spine(float u, float span, float seed){
  if (abs(span) < 0.01) return vec3(u, 0.0, 0.0);
  float a = (u - 1.0) * span;
  float r = mix(1.18, 0.86, smoothstep(0.0, 1.0, u));
  return vec3(cos(a) * r, 0.10 * sin(a * 2.0 + clock * 2.1 + seed * 0.4) * (1.0 - 0.5 * u), sin(a) * r);
}
void vertex(){
  inst = INSTANCE_CUSTOM;
  float u = UV.y, seed = inst.r * 17.0, ring = UV.x * 6.28318;
  vec3 at = spine(u, inst.a, seed);
  vec3 along = normalize(spine(u + 0.01, inst.a, seed) - spine(u - 0.01, inst.a, seed));
  vec3 side = normalize(cross(along, vec3(0.0, 1.0, 0.0)));
  vec3 lift = cross(side, along);
  vec3 dir = side * cos(ring) + lift * sin(ring);
  float w = pow(max(u, 0.0), 0.62) * sqrt(max(0.0, 1.0 - pow(clamp((u - 0.82) / 0.18, 0.0, 1.0), 2.0)));
  float fringe = fbm(vec2(abs(UV.x * 2.0 - 1.0) * 3.0 + seed, u * 8.0 + clock * 3.4));
  w *= mix(0.25 + 1.8 * fringe, 0.55 + 0.95 * fringe, smoothstep(0.3, 1.0, u));
  VERTEX = at + dir * w * inst.b;
  NORMAL = dir;
}
void fragment(){
  float u = UV.y, seed = inst.r * 17.0;
  float mirror = abs(UV.x * 2.0 - 1.0);
  float facing = abs(dot(normalize(NORMAL), normalize(VIEW)));
  vec2 q = vec2(mirror * 2.4 + seed, u * 8.0 + clock * 4.6);
  float flow = fbm(q);
  float n = fbm(q * vec2(2.2, 1.5) + flow * 2.0) * 0.55 + flow * 0.45;
  float body = smoothstep(0.40, 0.66, n + 0.34 * u);
  // Rìa bị nhiễu ăn thành lưỡi lửa, không lộ ra cái ống tròn trịa.
  float rim = smoothstep(0.10, 0.62, facing + (n - 0.52) * 1.5);
  float a = body * rim * smoothstep(0.02, 0.30, facing) * smoothstep(0.0, 0.22, u) * inst.g;
  if (a <= 0.004) discard;
  float heat = clamp((n - 0.46) * 3.0 + 0.38 * u * u + 0.42 * facing - 0.16, 0.0, 1.0);
  vec3 col = mix(low, mid, smoothstep(0.08, 0.50, heat));
  col = mix(col, high, smoothstep(0.62, 1.0, heat));
  ALBEDO = col * intensity * a * (0.45 + 0.9 * heat);
  ALPHA = a * cover;
}";

    /// <summary>
    /// Màn sáng dựng quanh người (lưới <see cref="ElementMeshes.Tube"/>): tia dọc cao thấp không đều, tan dần lên trên và ở chân.
    /// Nửa gần máy quay mờ đi để không che người. INSTANCE_CUSTOM: r = seed, g = độ hiện, b = độ loe ở đỉnh, a = tốc độ xoay.
    /// </summary>
    public const string Curtain = Head + @"
uniform vec3 low : source_color = vec3(0.78, 0.27, 0.02);
uniform vec3 mid : source_color = vec3(1.0, 0.62, 0.10);
uniform vec3 high : source_color = vec3(1.0, 0.84, 0.46);
varying vec3 obj;
varying float near;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  float h = UV.y;
  obj = NORMAL;
  vec3 centre = MODEL_MATRIX[3].xyz;
  near = dot(normalize(mat3(MODEL_MATRIX) * NORMAL).xz, normalize((CAMERA_POSITION_WORLD - centre).xz));
  float sway = noise(NORMAL.xz * 2.2 + vec2(inst.r * 13.0, clock * 0.5 + h)) - 0.5;
  VERTEX.xz *= 1.0 + inst.b * h * h + 0.16 * sway * h;
}
void fragment(){
  float h = UV.y, seed = inst.r * 19.0;
  float turn = clock * inst.a + h * 0.20 * sign(inst.a);
  vec2 d = vec2(obj.x * cos(turn) - obj.z * sin(turn), obj.x * sin(turn) + obj.z * cos(turn));
  float veil = fbm(d * 1.9 + seed);
  float rays = fbm(d * 7.0 + vec2(seed * 1.7, h * 0.5 - clock * 0.35));
  float fine = noise(d * 23.0 + vec2(h * 0.8 - clock * 0.6, seed));
  float top = 0.18 + 1.15 * smoothstep(0.30, 0.68, veil * 0.55 + rays * 0.45);
  float beam = smoothstep(0.34, 0.72, rays) * (0.60 + 0.55 * fine);
  float a = beam * pow(1.0 - smoothstep(0.0, 1.0, h / top), 1.6) * smoothstep(0.08, 0.38, h);
  a *= mix(1.0, 0.12, smoothstep(-0.25, 0.45, near)) * inst.g;
  if (a <= 0.004) discard;
  float heat = clamp((1.0 - h / top) * 0.75 + (rays - 0.5) * 1.1, 0.0, 1.0);
  vec3 col = mix(low, mid, smoothstep(0.05, 0.45, heat));
  col = mix(col, high, smoothstep(0.66, 1.0, heat));
  ALBEDO = col * a * 1.35;
  ALPHA = a * 0.55;
}";

    /// <summary>
    /// Vỏ chuyển lực (lưới <see cref="GuMeshes.Shell"/>): hai dòng vàng và đỏ cuốn từ cực này sang cực kia, giữa trong veo để thấy rõ người.
    /// Bị đánh thì gợn sóng lan từ phía kẻ đánh. INSTANCE_CUSTOM: r = seed, g = độ hiện, b = tuổi gợn (0..1, 1 = hết), a = góc kẻ đánh (rad).
    /// </summary>
    public const string Shell = Head + @"
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  obj = VERTEX;
  float push = acos(clamp(dot(normalize(VERTEX), vec3(cos(inst.a), 0.0, sin(inst.a))), -1.0, 1.0));
  float dent = (1.0 - inst.b) * exp(-pow((push - inst.b * 2.6) * 3.2, 2.0));
  VERTEX *= 1.0 + 0.05 * (noise(VERTEX.xz * 3.0 + clock) - 0.5) + 0.12 * dent;
}
void fragment(){
  vec3 d = normalize(obj);
  float fres = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), 2.6);
  float turn = d.y * 2.7 - clock * 1.5;
  vec2 p = vec2(d.x * cos(turn) - d.z * sin(turn), d.x * sin(turn) + d.z * cos(turn));
  float warp = fbm(p * 1.8 + vec2(inst.r * 11.0, d.y * 1.6 + clock * 0.4));
  float tone = smoothstep(-0.10, 0.10, p.x + (warp - 0.5) * 0.7);
  float flow = fbm(vec2(p.y * 4.5 + warp * 2.4, d.y * 2.2 - clock * 0.9) + inst.r * 7.0);
  float band = smoothstep(0.44, 0.66, flow);
  float push = acos(clamp(dot(d, vec3(cos(inst.a), 0.0, sin(inst.a))), -1.0, 1.0));
  float ripple = (1.0 - inst.b) * exp(-pow((push - inst.b * 2.6) * 4.0, 2.0));
  float a = (band * (0.07 + 0.90 * fres) + ripple * (0.05 + 0.75 * band)) * inst.g;
  // Viền ngoài tan mềm để không thành bong bóng thuỷ tinh.
  a *= smoothstep(0.02, 0.26, abs(dot(normalize(NORMAL), normalize(VIEW))) + (flow - 0.5) * 0.35);
  a *= smoothstep(-0.98, -0.55, d.y);
  if (a <= 0.004) discard;
  vec3 gold = mix(vec3(0.95, 0.42, 0.06), vec3(1.0, 0.74, 0.28), band);
  vec3 red = mix(vec3(0.38, 0.02, 0.02), vec3(1.0, 0.24, 0.06), band);
  vec3 col = mix(mix(red, gold, tone), vec3(1.0, 0.80, 0.40), clamp(ripple * 0.8, 0.0, 1.0));
  ALBEDO = col * a * 1.5;
  ALPHA = a * 0.5;
}";
}
