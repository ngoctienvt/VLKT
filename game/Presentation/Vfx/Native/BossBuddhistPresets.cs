using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Vật liệu Phật quang: chữ Vạn 卍 luôn quay mặt về camera (không bao giờ thấy bị ngược) và vòm vàng.</summary>
internal static class Dharma
{
    /// <summary>Nét chữ Vạn vàng có gờ nổi. Tấm vuông 1 đơn vị. INSTANCE_CUSTOM: r = seed, g = độ hiện, b = 1: chỉ quầng mờ.</summary>
    internal const string Van = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
void vertex(){
  inst = INSTANCE_CUSTOM;
  vec3 c = MODEL_MATRIX[3].xyz;
  float s = length(MODEL_MATRIX[0].xyz);
  vec3 w = c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s;
  POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(w, 1.0);
}
float bar(vec2 p, vec2 a, vec2 b){
  vec2 c = (a + b) * 0.5, h = abs(b - a) * 0.5 + 0.10;
  vec2 d = abs(p - c) - h;
  return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
}
float van(vec2 p){
  float d = min(bar(p, vec2(0.0, -0.62), vec2(0.0, 0.62)), bar(p, vec2(-0.62, 0.0), vec2(0.62, 0.0)));
  d = min(d, bar(p, vec2(-0.62, 0.62), vec2(0.0, 0.62)));
  d = min(d, bar(p, vec2(0.62, 0.0), vec2(0.62, 0.62)));
  d = min(d, bar(p, vec2(0.0, -0.62), vec2(0.62, -0.62)));
  return min(d, bar(p, vec2(-0.62, -0.62), vec2(-0.62, 0.0)));
}
void fragment(){
  vec2 p = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y * 2.0);
  float d = van(p), e = 0.012;
  vec2 g = vec2(van(p + vec2(e, 0.0)) - d, van(p + vec2(0.0, e)) - d) / e;
  float body = (1.0 - smoothstep(-0.01, 0.015, d)) * (1.0 - inst.b);
  float bevel = smoothstep(-0.075, -0.02, d);
  float lit = 0.72 + 0.45 * bevel * dot(g, normalize(vec2(-0.5, 0.8)));
  float shine = pow(max(0.0, 1.0 - abs(p.x + p.y - mod(clock * 1.6 + inst.r, 2.4) * 2.0 + 2.0) * 2.2), 3.0);
  vec3 gold = mix(vec3(1.0, 0.80, 0.34), vec3(0.93, 0.42, 0.05), bevel) * lit * 1.35 + vec3(1.0, 0.92, 0.65) * shine * 0.7;
  float halo = exp(-max(d, 0.0) * 11.0) * smoothstep(1.0, 0.7, max(abs(p.x), abs(p.y)));
  vec3 fire = vec3(1.0, 0.34, 0.05) * halo * (0.85 - 0.35 * inst.b);
  float a = max(body, halo * 0.35) * inst.g;
  if (a <= 0.004) discard;
  ALBEDO = mix(fire, gold, body) * inst.g;
  ALPHA = a;
}";

    /// <summary>Chuông vàng: vòm trong, rực ở viền, vân gợn chạy lên. INSTANCE_CUSTOM: r = seed, g = độ hiện, b = phần đã tan.</summary>
    internal const string Bell = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
uniform vec3 deep : source_color = vec3(0.85, 0.48, 0.10);
uniform vec3 high : source_color = vec3(1.0, 0.90, 0.55);
varying vec4 inst;
varying vec3 eye;
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM; obj = VERTEX; eye = (MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).xyz; NORMAL = normalize(MODEL_NORMAL_MATRIX * VERTEX); }
void fragment(){
  float fres = pow(1.0 - abs(dot(normalize(NORMAL), normalize(-eye))), 2.6);
  float n = fbm(obj.xz * 3.0 + vec2(obj.y * 4.0 - clock * 1.4, inst.r * 13.0));
  float wave = smoothstep(0.75, 1.0, 0.5 + 0.5 * sin((UV.y + (n - 0.5) * 0.12) * 34.0 - clock * 9.0)) * smoothstep(0.35, 0.65, n);
  float a = (0.05 + 0.52 * fres + 0.28 * wave + 0.25 * pow(1.0 - UV.y, 4.0)) * inst.g;
  a *= smoothstep(inst.b * 1.3 - 0.3, inst.b * 1.3, n + 0.12);
  if (a <= 0.004) discard;
  ALBEDO = mix(deep, high, clamp(fres + wave, 0.0, 1.0)) * 1.25;
  ALPHA = clamp(a, 0.0, 0.85);
}";

    internal static readonly Color Gold = new("ffcf62");
    internal static readonly PlumeLook Lotus = new(new("d8962a"), new("eab84a"), new("fff0b0"), new("fff8d8"));
}

/// <summary>Chữ Vạn vàng bật lên từ người trúng, một bóng chữ rơi lại phía dưới, hạt vàng bay theo.</summary>
public sealed class GoldenVanPreset : GuPreset
{
    private readonly BillboardBatch _van;
    private readonly SparkBatch _sparks;

    protected override float Fleck => 0;

    public GoldenVanPreset()
    {
        _van = Boards(3, Dharma.Van, "Van", 3);
        _sparks = Dust(26);
    }

    public override float Life => 0.95f;

    protected override void Draw(float t)
    {
        float pop = Smooth(t / 0.1f) * (1 + 0.35f * MathF.Exp(-t * 14)), fade = 1 - Smooth((t - 0.55f) / 0.4f);
        for (int i = 0; i < 3; i++)
        {
            float late = Math.Max(0, t - 0.06f * i), rise = 0.25f + 1.25f * (1 - MathF.Exp(-2.6f * late)) - 0.12f * i;
            _van.Emit(Vector3.Up * rise, (1.75f - 0.1f * i) * pop, 1, new Color(0.2f * i, fade * (i == 0 ? 1 : 0.4f / i), i == 0 ? 0 : 1, 0));
        }
        var rng = new VfxStream(Seed, 121);
        for (int i = 0, n = Budget.Count(26); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = 0.6f + 1.3f * rng.Next(), r = v * (1 - MathF.Exp(-3 * t));
            _sparks.Emit(new Vector3(MathF.Cos(a) * r, 0.3f + (0.6f + 1.6f * rng.Next()) * t, MathF.Sin(a) * r), Vector3.Up, 0.02f, 0.08f, Dharma.Gold, 1.9f * fade);
        }
    }
}

/// <summary>Bất Động Minh Vương: cột lửa vàng ở tâm, các chữ Vạn đi vòng đúng mép vùng, mỗi đợt cột lửa bùng cao và hào quang táp ra.</summary>
public sealed class VajraFlamePreset : FormationPreset
{
    private readonly SolidBatch _pillar, _petals;
    private readonly BillboardBatch _flames, _van, _haze;
    private readonly SparkBatch _sparks;

    public VajraFlamePreset(float radius, float interval) : base(radius, interval, new("ffbf55"))
    {
        _pillar = AddShaded(3, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "Pillar", 1);
        _petals = AddShaded(20, SongMeshes.Petal, SongShaders.Plume, "Lotus", 0);
        _petals.Material.SetShaderParameter("body", Dharma.Lotus.Body);
        _petals.Material.SetShaderParameter("alt", Dharma.Lotus.Alt);
        _petals.Material.SetShaderParameter("tip", Dharma.Lotus.Tip);
        _petals.Material.SetShaderParameter("rim", Dharma.Lotus.Rim);
        _flames = AddBillboards(Math.Max(20, Budget.Count(40)) + 6, ElementShaders.Flame, "Flames", 1);
        _van = AddBillboards(8, Dharma.Van, "Van", 3);
        _haze = AddSmoke(8, new("d8922c"), new("ffe08a"));
        _sparks = AddSparks(90);
    }

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        _pillar.Clear(); _petals.Clear(); _flames.Clear(); _van.Clear(); _haze.Clear(); _sparks.Clear();
        foreach (var b in new[] { _flames, _van, _haze }) b.Material.SetShaderParameter(Interned.Name("clock"), t);
        _pillar.Material.SetShaderParameter(Interned.Name("clock"), t);
        for (int i = 0; i < 3 && env > 0.01f; i++)
        {
            float r = (1.5f + 0.5f * i) * (0.85f + 0.3f * surge), tall = (7.5f - 1.6f * i) * (0.7f + 0.5f * surge) * env;
            _pillar.Emit(new Transform3D(Basis.FromScale(new Vector3(r, tall, r)), Vector3.Zero), new Color(i * 0.31f, 0.85f * env, t, (i % 2 == 0 ? 1 : -1) * 2.2f));
        }
        for (int i = 0; i < 6; i++)
            _flames.Emit(OnGround(i * 1.047f, 0.45f, 0.5f), (2.2f + 0.5f * surge) * env, (4.6f + 1.8f * surge - 0.3f * i) * env, new Color(i * 0.19f, 0.55f * env, 0.8f, 0));
        for (int i = 0; i < 20 && env > 0.01f; i++)
        {
            bool inner = i >= 10;
            float a = i * MathF.Tau / 10 + (inner ? 0.31f : 0) + t * 0.25f, pitch = inner ? 0.95f : 0.42f, len = (inner ? 1.25f : 1.6f) * env;
            var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var along = o * MathF.Cos(pitch) + Vector3.Up * MathF.Sin(pitch);
            var side = o.Cross(Vector3.Up).Normalized();
            _petals.Emit(new Transform3D(new Basis(along * len, side.Cross(along) * len, side * len), OnGround(a, 0.55f, 0.08f)), new Color(i * 0.13f, env, 0.25f + 0.6f * surge, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.Tau / 8 - t * 0.55f, y = 1.15f + 0.18f * MathF.Sin(t * 2.4f + i * 1.3f) + 0.35f * surge;
            _van.Emit(OnGround(a, FenceRadius - 0.45f, y), (0.95f + 0.25f * surge) * env, 1, new Color(i * 0.17f, env, 0, 0));
        }
        var rng = new VfxStream(Seed, 123);
        for (int i = 0, n = Math.Max(20, Budget.Count(40)); i < n; i++)
        {
            // Lửa táp từ tâm ra mép trong nửa giây đầu của mỗi đợt.
            float a = rng.Next() * MathF.Tau, u = rng.Next(), s = rng.Next(), front = Sat(age / 0.4f);
            float hot = MathF.Exp(-MathF.Pow((u - front) * 3.4f, 2)) * (1 - Smooth((age - 0.3f) / 0.35f)) * env;
            _flames.Emit(OnGround(a, 0.9f + u * (Radius - 1.4f)), (1.5f + s) * hot, (1.9f + 1.4f * s) * hot, new Color(s, 0.7f * hot, 0.6f, 0));
        }
        for (int i = 0; i < 8; i++)
            _haze.Emit(OnGround(i * 0.785f + t * 0.3f, Radius * 0.55f, 0.5f), 2.4f, 1, new Color(i * 0.15f, (0.13f + 0.18f * surge) * env, 0, 0));
        for (int i = 0, n = Budget.Count(90); i < n; i++)
        {
            float k = (rng.Next() + t * 0.6f) % 1, a = rng.Next() * MathF.Tau + t * 0.4f, r = Radius * MathF.Sqrt(rng.Next());
            _sparks.Emit(OnGround(a, r, 0.1f + 3.2f * k), Vector3.Up, 0.02f, i % 4 == 0 ? 0.6f : 0.1f, Dharma.Gold, (1.2f + surge) * (1 - k) * env);
        }
        _pillar.Flush(); _petals.Flush(); _flames.Flush(); _van.Flush(); _haze.Flush(); _sparks.Flush();
    }

    protected override float LightEnergy(float t, float surge) => 1.3f + 1.2f * surge;
}

/// <summary>Niệm kinh: chiếc mõ gỗ của bản gốc giữa vùng, dùi gõ đúng mỗi đợt, tiếng mõ thành vòm vàng lan tới mép.</summary>
public sealed class WoodFishFieldPreset : FormationPreset
{
    private const float Size = 2.1f;
    private readonly SolidBatch _fish, _mallet, _sound;
    private readonly BillboardBatch _van, _haze;
    private readonly SparkBatch _motes;

    public WoodFishFieldPreset(float radius, float interval) : base(radius, interval, new("ffcf7a"))
    {
        _fish = RelicMeshes.Batch(Root, 1, Relic.WoodFish, Dharma.Gold, 0.85f, 0.03f, 0.12f, shadows: true);
        _mallet = RelicMeshes.Batch(Root, 1, Relic.WoodFishMallet, Dharma.Gold, 0.85f, 0.03f, 0.12f, shadows: true);
        _sound = AddShaded(3, SongMeshes.Dome, Dharma.Bell, "Sound", 1);
        _van = AddBillboards(12, Dharma.Van, "Van", 3);
        _haze = AddSmoke(8, new("c98d34"), new("ffe6a0"));
        _motes = AddSparks(100);
    }

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        _fish.Clear(); _mallet.Clear(); _sound.Clear(); _van.Clear(); _haze.Clear(); _motes.Clear();
        _sound.Material.SetShaderParameter(Interned.Name("clock"), t);
        _van.Material.SetShaderParameter(Interned.Name("clock"), t);
        _haze.Material.SetShaderParameter(Interned.Name("clock"), t);
        if (env > 0.01f)
        {
            float shake = MathF.Sin(age * 60) * 0.03f * MathF.Exp(-age * 12), y = 0.35f + 0.06f * MathF.Sin(t * 2);
            // Dùi chạm mõ đúng lúc đợt nổ: nhấc lên giữa đợt, hạ nhanh ở cuối.
            float u = age / Interval, lift = MathF.Sin(MathF.PI * MathF.Pow(u, 0.6f)) * 0.75f;
            _fish.Emit(new Transform3D(new Basis(Vector3.Back, shake).Scaled(Vector3.One * (Size * env)), Vector3.Up * y), new Color(0.2f, 0.08f + 0.6f * surge, env, 0));
            _mallet.Emit(new Transform3D(new Basis(Vector3.Back, lift).Scaled(Vector3.One * (Size * env)), new Vector3(-1.46f, 0.96f, 0.38f) * Size + Vector3.Up * y), new Color(0.5f, 0.08f + 0.4f * surge, env, 0));
        }
        for (int i = 0; i < 3; i++)
        {
            float past = age + i * Interval, k = past / (Interval * 2.4f);
            if (wave < i || k >= 1) continue;
            float r = Radius * (0.12f + 0.88f * (1 - MathF.Pow(1 - k, 2)));
            _sound.Emit(new Transform3D(Basis.FromScale(new Vector3(r, 2.2f * MathF.Sqrt(1 - k) + 0.3f, r)), Vector3.Zero), new Color(((wave - i) * 0.37f) % 1, 0.75f * (1 - k) * env, k, 0));
        }
        for (int i = 0; i < 12; i++)
        {
            // Chữ kinh bay từ mõ ra mép, mỗi đợt ba chữ.
            int born = wave - i / 3;
            if (born < 0) continue;
            float k = (age + i / 3 * Interval) / (Interval * 4), a = born * 0.9f + i % 3 * MathF.Tau / 3;
            _van.Emit(OnGround(a + 0.5f * k, 0.8f + (Radius - 1.3f) * k, 1.6f + 0.5f * MathF.Sin(k * MathF.PI)), 0.75f * env, 1, new Color(i * 0.1f, Smooth(k * 8) * (1 - Smooth((k - 0.7f) / 0.3f)) * env, 0, 0));
        }
        for (int i = 0; i < 8; i++)
            _haze.Emit(OnGround(i * 0.785f + t * 0.2f, Radius * 0.6f, 0.45f), 2.8f, 1, new Color(i * 0.15f, (0.12f + 0.14f * surge) * env, 0, 0));
        var rng = new VfxStream(Seed, 125);
        for (int i = 0, n = Budget.Count(100); i < n; i++)
        {
            float k = (rng.Next() + t * 0.45f) % 1, a = rng.Next() * MathF.Tau + t * 0.25f, r = Radius * MathF.Sqrt(rng.Next());
            _motes.Emit(OnGround(a, r, 0.1f + 2.4f * k), Vector3.Up, 0.022f, 0.07f, Dharma.Gold, (1.1f + surge) * Smooth(k * 6) * (1 - k) * env);
        }
        _fish.Flush(); _mallet.Flush(); _sound.Flush(); _van.Flush(); _haze.Flush(); _motes.Flush();
    }

    protected override float LightEnergy(float t, float surge) => 1.1f + 1.3f * surge;
}

/// <summary>Đạt Ma: chuông vàng úp xuống, đất nứt sáng vàng, tia sáng phụt lên rồi bụi lắng.</summary>
public sealed class GoldenBellPreset : GuPreset
{
    private const float Radius = 3.75f;
    private readonly SolidBatch _bell, _cracks, _rays, _chips;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public GoldenBellPreset()
    {
        _bell = Shaded(2, SongMeshes.Dome, Dharma.Bell, "Bell", 1);
        _cracks = Shaded(2, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("ffc23a"));
        _rays = Shaded(14, ElementMeshes.Stroke, VolleyPreset.Tail, "Rays", 2);
        _rays.Material.SetShaderParameter("mid", new Color("e09a24"));
        _rays.Material.SetShaderParameter("high", new Color("fff4c0"));
        _chips = Solids(Budget.Count(16), ElementMeshes.Rock, new SolidLook(new("4a3a24"), new("8a6a34"), new("ffcf62"), 0, 0.9f, 7, 0.7f), "Chips");
        _dust = Mist(8, new("4f4028"), new("ffd36a"));
        _sparks = Dust(50);
        _light = AddLight(new("ffd070"), 7);
        if (_light != null) _light.Position = Vector3.Up * 1.4f;
    }

    public override float Life => 1.4f;

    protected override void Draw(float t)
    {
        float open = 1 - MathF.Pow(1 - Sat(t / 0.18f), 3), gone = Smooth((t - 0.45f) / 0.45f), fade = 1 - Smooth((t - 0.8f) / 0.6f);
        for (int i = 0; i < 2; i++)
            _bell.Emit(new Transform3D(new Basis(Vector3.Up, t + i).Scaled(Vector3.One * (Radius * open * (1 - 0.14f * i))), Vector3.Zero), new Color(i * 0.4f, (1 - gone) * (1 - 0.35f * i), gone, 0));
        for (int i = 0; i < 2; i++)
            _cracks.Emit(new Transform3D(new Basis(Vector3.Up, Seed % 7 + i * 2.2f).Scaled(Vector3.One * (Radius * (1 - 0.35f * i) / 3.125f)), Vector3.Zero), new Color(i * 0.4f + Seed % 5, fade * 1.3f, Sat(t / 0.16f) * 0.36f, 0));
        var rng = new VfxStream(Seed, 127);
        float beam = Smooth(t / 0.1f) * (1 - Smooth((t - 0.4f) / 0.5f));
        for (int i = 0; i < 14; i++)
        {
            float a = i * MathF.Tau / 14 + rng.Next() * 0.4f, r = Radius * (0.1f + 0.55f * rng.Next()), tall = (2.4f + 3.2f * rng.Next()) * beam, wide = 0.3f + 0.3f * rng.Next();
            if (tall < 0.05f) continue;
            var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var x = (Vector3.Down - o * 0.24f).Normalized();
            var y = x.Cross(o.Cross(Vector3.Up)).Normalized();
            _rays.Emit(new Transform3D(new Basis(x * tall, y * wide, x.Cross(y) * wide), o * r), new Color(0, 0.75f * beam, 0, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float a = i * 0.785f, r = Radius * (0.35f + 0.4f * (1 - MathF.Exp(-3 * t)));
            _dust.Emit(new Vector3(MathF.Cos(a) * r, 0.4f + 0.6f * t, MathF.Sin(a) * r), 1.8f + 1.2f * t, 1, new Color(i * 0.15f, 0.42f * fade * Smooth(t / 0.15f), Sat(t * 0.8f), 0));
        }
        for (int i = 0, n = Budget.Count(16); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = 1.4f + 2.4f * rng.Next(), s = rng.Next(), r = 0.5f + v * 0.8f * t;
            _chips.Emit(Tumble(new Vector3(MathF.Cos(a) * r, Math.Max(0.06f, v * 1.9f * t - 4.9f * t * t), MathF.Sin(a) * r), (0.12f + 0.2f * s) * fade, s, t, 8), new Color(s, 0.4f * fade, 1, 0));
        }
        for (int i = 0, n = Budget.Count(50); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = Radius * MathF.Sqrt(rng.Next()), v = 1 + 3 * rng.Next();
            _sparks.Emit(new Vector3(MathF.Cos(a) * r, 0.1f + v * t, MathF.Sin(a) * r), Vector3.Up, 0.02f, 0.13f, Dharma.Gold, 1.9f * fade);
        }
        if (_light != null) _light.LightEnergy = 2.4f * beam;
    }
}
