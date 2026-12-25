using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Da rồng: lưng, bụng, viền rực; độ tự sáng của vảy, độ kim loại.</summary>
public sealed record DragonLook(Color Back, Color Belly, Color Glow, float Molten = 0.25f, float Metal = 0.35f)
{
    public static readonly DragonLook Gold = new(new("b8650e"), new("ffd873"), new("ffb12e"), 0.38f, 0.45f);
    public static readonly DragonLook Azure = new(new("15508f"), new("9fdcf5"), new("58c4ff"), 0.36f, 0.4f);
    public static readonly DragonLook Flame = new(new("a5240a"), new("ffb347"), new("ff7a1a"), 0.62f, 0.2f);
    public static readonly DragonLook Tide = new(new("0d5562"), new("b6ece6"), new("6fe6e0"), 0.3f, 0.5f);
}

/// <summary>
/// Rồng của model gốc (<see cref="Relic.LongDragon"/>) nhưng thân uốn thật: mỗi đốt được đặt lên một đường cong tính trong shader,
/// nên con rồng vừa bay vừa lượn sóng, hoặc cuộn thành vòng quanh người. Đầu ở +X. Vảy, bờm lưng và bụng tô bằng công thức.
/// Cách trải thân dọc đường cong theo blocks/duel/waterSerpent.js và tidalCrest.js của Eteru (SunneV, Apache-2.0).
/// INSTANCE_CUSTOM: r = seed (pha lượn), g = độ rực, b = phần đã hiện tính từ đầu xuống đuôi, a = góc của đầu khi cuộn (rad).
/// </summary>
public static class DragonBody
{
    /// <param name="length">Chiều dài thân (mét).</param>
    /// <param name="girth">Thân to hơn tỉ lệ gốc bao nhiêu lần.</param>
    /// <param name="wave">Biên độ lượn (mét).</param>
    /// <param name="coil">Bán kính vòng cuộn (mét); 0 = bay thẳng.</param>
    /// <param name="rise">Khi cuộn: đầu cao hơn đuôi bao nhiêu mét.</param>
    public static SolidBatch Batch(Node3D root, int capacity, DragonLook look, float length, float girth, float wave, float coil = 0, float rise = 0)
    {
        var mat = new ShaderMaterial { Shader = NativeVfxShaders.Get(Shader) };
        mat.SetShaderParameter("back", look.Back);
        mat.SetShaderParameter("belly", look.Belly);
        mat.SetShaderParameter("glow", look.Glow);
        mat.SetShaderParameter("molten", look.Molten);
        mat.SetShaderParameter("metal", look.Metal);
        mat.SetShaderParameter("size", length);
        mat.SetShaderParameter("girth", girth);
        mat.SetShaderParameter("wave", wave);
        mat.SetShaderParameter("coil", coil);
        mat.SetShaderParameter("rise", rise);
        var batch = new SolidBatch(capacity, RelicMeshes.MeshOf(Relic.LongDragon), mat, "Dragon", NativeVfxJuice.Budget.Detail >= 1);
        batch.Node.ExtraCullMargin = length;
        root.AddChild(batch.Node);
        return batch;
    }

    private const string Shader = @"
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform vec3 back : source_color;
uniform vec3 belly : source_color;
uniform vec3 glow : source_color;
uniform float molten = 0.3;
uniform float metal = 0.3;
uniform float size = 6.0;
uniform float girth = 1.0;
uniform float wave = 0.5;
uniform float coil = 0.0;
uniform float rise = 0.0;
uniform float clock = 0.0;
varying vec4 inst;
varying vec3 obj;
" + ElementShaders.Noise + @"
vec3 spine(float s){
  float k = clamp(-s / size, 0.0, 1.0), ph = inst.r * 6.28318;
  float amp = wave * mix(0.30, 1.0, smoothstep(0.0, 0.45, k));
  float w = s * 7.6 / size + clock * 7.0 + ph;
  if (coil < 0.01) return vec3(s, amp * 0.8 * sin(w), amp * sin(w * 0.73 + ph * 1.7));
  float a = s / coil + inst.a;
  float r = coil * (1.0 - 0.26 * smoothstep(0.35, 1.0, k)) + amp * 0.35 * sin(w);
  return vec3(cos(a) * r, rise * (1.0 - k) + amp * 0.6 * sin(w * 0.8), -sin(a) * r);
}
void vertex(){
  inst = INSTANCE_CUSTOM; obj = VERTEX;
  float s = (VERTEX.x - 0.5) * size, e = size * 0.012;
  vec3 at = spine(s);
  vec3 along = normalize(spine(s + e) - spine(s - e));
  vec3 side = normalize(cross(along, vec3(0.0, 1.0, 0.0)));
  vec3 up = cross(side, along);
  VERTEX = at + (up * VERTEX.y + side * VERTEX.z) * size * girth;
  NORMAL = normalize(along * NORMAL.x * girth + up * NORMAL.y + side * NORMAL.z);
}
void fragment(){
  float down = 0.5 - obj.x;
  float n = fbm(vec2(obj.x * 40.0, obj.y * 60.0 + obj.z * 47.0) + inst.r * 11.0);
  float left = inst.b * 1.12 - down - 0.12 * n;
  if (left < 0.0) discard;
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  // Vảy lợp so le: mỗi hàng lệch nửa vảy, mép vảy sáng, gốc vảy tối.
  float around = atan(obj.z, obj.y) * 3.2;
  vec2 q = vec2(obj.x * 92.0, around * 2.0);
  q.y += 0.5 * mod(floor(q.x), 2.0);
  vec2 c = vec2(fract(q.x), fract(q.y) - 0.5);
  float lip = length(vec2(c.x - 0.2, c.y * 1.25));
  float scale = smoothstep(0.75, 0.35, lip) , seam = smoothstep(0.52, 0.68, lip) * (1.0 - smoothstep(0.68, 0.84, lip));
  float top = smoothstep(-0.35, 0.55, normalize(vec2(obj.y, abs(obj.z) + 0.004)).x);
  vec3 base = mix(belly, back, top) * (0.55 + 0.65 * scale + 0.4 * n);
  float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.2);
  float flow = smoothstep(0.42, 0.75, fbm(vec2(obj.x * 16.0 + clock * 2.6, around * 1.3) + inst.r * 7.0));
  float crest = smoothstep(0.020, 0.052, obj.y);
  float burn = (1.0 - smoothstep(0.0, 0.08, left)) * step(inst.b, 0.99);
  ALBEDO = mix(base, belly, crest * 0.5);
  METALLIC = metal; ROUGHNESS = mix(0.55, 0.26, scale);
  EMISSION = base * molten + glow * (inst.g * (0.75 * edge + 0.35 * flow * seam + 0.55 * crest * flow) + burn * 2.5);
}";
}
