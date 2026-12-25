using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Hình Thái Cực dùng chung: đĩa có khối (bay, xoay) và vết mực loang trên đất.</summary>
internal static class TaiChi
{
    /// <summary>Đĩa bán kính 1 m, nằm phẳng, dày vừa đủ thấy cạnh.</summary>
    internal static readonly CylinderMesh Disc = new() { TopRadius = 1, BottomRadius = 1, Height = 0.1f, RadialSegments = 56, Rings = 1 };
    /// <summary>Một vạch của quẻ.</summary>
    internal static readonly BoxMesh Bar = new() { Size = Vector3.One };

    /// <summary>yang(p): 1 = nửa dương, 0 = nửa âm; p trong đĩa bán kính 1.</summary>
    internal const string Yang = @"
float yang(vec2 p, float soft){
  float u = length(p - vec2(0.0, 0.5)), d = length(p + vec2(0.0, 0.5));
  float s = smoothstep(-soft, soft, p.x);
  s = max(s, 1.0 - smoothstep(0.5 - soft, 0.5 + soft, u));
  s = min(s, smoothstep(0.5 - soft, 0.5 + soft, d));
  s = min(s, smoothstep(0.15 - soft, 0.15 + soft, u));
  return max(s, 1.0 - smoothstep(0.15 - soft, 0.15 + soft, d));
}
";

    /// <summary>Đĩa ngọc: nửa trắng sáng, nửa đen bóng, mép viền sáng. INSTANCE_CUSTOM: r = seed, g = sáng, b = phần đã hiện.</summary>
    internal const string Solid = @"
shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx, shadows_disabled;
uniform vec3 light : source_color = vec3(0.95, 0.97, 1.0);
uniform vec3 dark : source_color = vec3(0.02, 0.025, 0.04);
uniform vec3 rim : source_color = vec3(0.75, 0.9, 1.0);
varying vec4 inst;
varying vec3 obj;
" + ElementShaders.Noise + Yang + @"
void vertex(){ inst = INSTANCE_CUSTOM; obj = VERTEX; }
void fragment(){
  float left = inst.b * 1.15 - noise(obj.xz * 6.0 + inst.r * 17.0);
  if (left < 0.0) discard;
  float r = length(obj.xz), y = yang(obj.xz / 0.92, 0.02);
  float edge = smoothstep(0.90, 0.94, r);
  float grain = fbm(obj.xz * 5.0 + inst.r * 9.0);
  ALBEDO = mix(mix(dark, light, y) * (0.75 + 0.5 * grain), rim * 0.8, edge);
  ROUGHNESS = 0.35; METALLIC = 0.05;
  float burn = (1.0 - smoothstep(0.0, 0.12, left)) * step(inst.b, 0.98);
  EMISSION = (light * y * 0.35 + rim * edge * 0.9) * inst.g + rim * burn * 2.0;
}";

    /// <summary>Mực loang trên đất: mép xơ, hai nửa âm dương đậm nhạt, tự xoay chậm.</summary>
    internal const string Ink = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform float gain = 0.0;
uniform float reach = 1.0;
uniform float turn = 0.0;
uniform float seed = 0.0;
uniform float radius = 1.0;
varying vec2 at;
" + ElementShaders.Noise + Yang + @"
void vertex(){ at = VERTEX.xz / radius; }
void fragment(){
  vec2 p = at;
  float c = cos(turn), s = sin(turn);
  vec2 q = mat2(vec2(c, -s), vec2(s, c)) * p;
  float n = fbm(p * 5.0 + seed), fine = fbm(p * 19.0 - seed);
  vec2 w = q + (vec2(n, fbm(p * 5.0 - seed + 7.0)) - 0.5) * 0.10;
  float r = length(p) + (n - 0.5) * 0.24 + (fine - 0.5) * 0.10;
  float body = 1.0 - smoothstep(0.80, 0.98, r / max(reach, 0.01));
  float y = yang(w / 0.74, 0.035);
  float inside = 1.0 - smoothstep(0.72, 0.76, length(w));
  float ink = mix(0.72, mix(1.25, 0.12, y), inside) * (0.78 + 0.55 * fine);
  ALBEDO = mix(vec3(0.003, 0.003, 0.005), vec3(0.09, 0.10, 0.12), inside * y);
  ALPHA = clamp(body * max(ink, inside * y * 0.5) * gain, 0.0, 0.97);
}";
}

/// <summary>Đĩa Thái Cực trắng đen xoay tít bay thẳng, sao trắng rải lại phía sau phủ cả làn trúng.</summary>
public sealed class TaiChiDiscPreset : TravelPreset
{
    private const float HalfLane = 4.21875f;
    private readonly SolidBatch _disc, _wind;
    private readonly SparkBatch _stars;

    public TaiChiDiscPreset() : base(0.35f)
    {
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _wind = Qi(6, new(new("3f5f86"), new("b8d2ee"), new("ffffff")), 0.3f, sweep: true, name: "Wind");
        _stars = Dust(90);
    }

    protected override void Fly(float t, float gain)
    {
        float size = 1.35f * Smooth(t / 0.15f);
        var lean = new Basis(Vector3.Back, 0.32f + 0.08f * MathF.Sin(t * 6)) * new Basis(Vector3.Right, 0.18f * MathF.Sin(t * 4.3f));
        var at = new Vector3(0, 1.1f, 0);
        _disc.Emit(new Transform3D((lean * new Basis(Vector3.Up, t * 9)).Scaled(Vector3.One * size), at), new Color(0.3f, gain, gain, 0));
        for (int i = 0; i < 6; i++)
            Arc(_wind, at, lean, t * 13 + i * MathF.Tau / 6, 1.7f, size * (1.2f + 0.42f * (i % 3)), 0.12f, (0.75f - 0.17f * (i % 3)) * gain, 0.12f + 0.06f * (i % 3), i * 0.19f);
        var rng = new VfxStream(Seed, 111);
        for (int i = 0, n = Budget.Count(90); i < n; i++)
        {
            float k = (rng.Next() + t * 0.9f) % 1, side = rng.Next() * 2 - 1, back = 5 * k;
            if (back > Travelled + 1) continue;
            float twinkle = 0.5f + 0.5f * MathF.Sin(t * 17 + i * 2.3f);
            _stars.Emit(new Vector3(-back, 0.3f + 1.7f * rng.Next(), side * (1 + (HalfLane - 1) * MathF.Sqrt(k))), Vector3.Up, 0.045f, 0.07f, i % 3 == 0 ? new Color("bcd9ff") : Colors.White, 1.8f * (1 - k) * twinkle * gain);
        }
    }
}

/// <summary>Bánh xe Thái Cực nhỏ xoay lơ lửng ở chỗ sắp giáng trận.</summary>
public sealed class TaiChiWheelPreset : GuPreset
{
    private readonly SolidBatch _disc, _wind;
    private readonly SparkBatch _stars;

    public TaiChiWheelPreset()
    {
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _wind = Qi(4, new(new("3f5f86"), new("b8d2ee"), new("ffffff")), 0.28f, sweep: true, name: "Wind");
        _stars = Dust(36);
    }

    public override float Life => 0.9f;

    protected override void Draw(float t)
    {
        float gain = Smooth(t / 0.12f) * (1 - Smooth((t - 0.55f) / 0.35f)), size = 1.25f * Smooth(t / 0.16f);
        var at = Vector3.Up * (0.9f + 0.5f * t);
        var lean = new Basis(new Vector3(MathF.Cos(t * 3), 0, MathF.Sin(t * 3)), 0.16f);
        _disc.Emit(new Transform3D((lean * new Basis(Vector3.Up, t * 8 + Seed % 6)).Scaled(Vector3.One * size), at), new Color(Seed % 7 * 0.1f, gain, gain, 0));
        for (int i = 0; i < 4; i++)
            Arc(_wind, at, lean, t * 12 + i * MathF.PI / 2, 1.8f, size * (1.22f + 0.4f * (i % 2)), 0.1f, 0.7f * gain, 0.15f, i * 0.23f);
        var rng = new VfxStream(Seed, 113);
        for (int i = 0, n = Budget.Count(36); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau + t * 3, r = 0.6f + 1.8f * rng.Next(), k = (rng.Next() + t) % 1;
            _stars.Emit(new Vector3(MathF.Cos(a) * r, 0.2f + 1.9f * k, MathF.Sin(a) * r), Vector3.Up, 0.035f, 0.06f, i % 3 == 0 ? new Color("bcd9ff") : Colors.White, 1.7f * (1 - k) * gain);
        }
    }
}

/// <summary>Ấn Thái Cực lớn giáng xuống: đĩa trắng đen, tám quẻ nổi vây quanh đúng mép 4,22 m, chạm đất thì bụi và sao tung lên.</summary>
public sealed class TaiChiSealPreset : GuPreset
{
    private const float Radius = 4.21875f, Landing = 0.16f;
    /// <summary>Tám quẻ theo vòng Tiên Thiên, mỗi bit một hào (1 = liền).</summary>
    private static readonly int[] Trigrams = { 7, 3, 5, 1, 0, 4, 2, 6 };
    private readonly SolidBatch _disc, _bars;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _stars;
    private readonly OmniLight3D? _light;

    public TaiChiSealPreset()
    {
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _bars = Solids(48, TaiChi.Bar, new SolidLook(new("dfe8f2"), new("aebfd2"), new("e6f4ff"), 0.2f, 0.35f, 3), "Trigrams");
        _dust = Mist(10, new("8f98a4"), new("dfe9f5"));
        _stars = Dust(70);
        _light = AddLight(new("d6e6ff"), 7);
        if (_light != null) _light.Position = Vector3.Up * 1.8f;
    }

    public override float Life => 1.35f;

    protected override void Draw(float t)
    {
        float fall = Sat(t / Landing), hit = t - Landing, fade = 1 - Smooth((t - 0.85f) / 0.5f), y = 0.75f + 4.5f * (1 - fall) * (1 - fall) + 0.05f * MathF.Sin(t * 5);
        float turn = t * 1.6f + Seed % 6;
        const float inner = 2.75f;
        _disc.Emit(new Transform3D(new Basis(Vector3.Up, turn).Scaled(new Vector3(inner, inner * 0.8f, inner) * (0.5f + 0.5f * fall)), Vector3.Up * y), new Color(0.2f, 0.25f + 0.5f * MathF.Exp(-Math.Max(0, hit) * 7), fade, 0));
        for (int i = 0; i < 8; i++)
        {
            float a = -turn * 0.7f + i * MathF.Tau / 8, bob = 0.1f * MathF.Sin(t * 6 + i);
            var frame = new Basis(Vector3.Up, -a);
            for (int line = 0; line < 3; line++)
            {
                bool whole = (Trigrams[i] >> line & 1) == 1;
                float r = 3.2f + 0.4f * line;
                for (int half = 0; half < (whole ? 1 : 2); half++)
                {
                    float shift = whole ? 0 : half == 0 ? -0.42f : 0.42f;
                    var p = frame * new Vector3(r, 0, shift) * (0.4f + 0.6f * fall);
                    _bars.Emit(new Transform3D(frame.ScaledLocal(new Vector3(0.24f, 0.14f, whole ? 1.5f : 0.64f) * Math.Max(0.02f, fade)), p + Vector3.Up * (y + bob + 0.1f)), new Color(i * 0.12f, 0.55f + MathF.Exp(-Math.Max(0, hit) * 6), fade, 0));
                }
            }
        }
        if (_light != null) _light.LightEnergy = 1.4f * fade * fall;
        if (hit < 0) return;
        for (int i = 0; i < 10; i++)
        {
            float a = i * 0.628f + Seed % 5, r = Radius * (0.5f + 0.42f * (1 - MathF.Exp(-4 * hit)));
            _dust.Emit(new Vector3(MathF.Cos(a) * r, 0.35f + 0.5f * hit, MathF.Sin(a) * r), 1.7f + hit, 1, new Color(i * 0.13f, 0.42f * MathF.Exp(-2.2f * hit) * Smooth(hit / 0.06f), 0.3f, 0));
        }
        var rng = new VfxStream(Seed, 115);
        for (int i = 0, n = Budget.Count(70); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = Radius * MathF.Sqrt(rng.Next()), v = 0.8f + 2.6f * rng.Next();
            _stars.Emit(new Vector3(MathF.Cos(a) * r, 0.3f + v * hit, MathF.Sin(a) * r), Vector3.Up, 0.035f, 0.08f, i % 3 == 0 ? new Color("bcd9ff") : Colors.White, 1.8f * fade * (0.5f + 0.5f * MathF.Sin(t * 15 + i)));
        }
    }
}

/// <summary>Thái Cực vẽ bằng mực đen loang trên đất rồi bốc thành khói đen, đúng dáng Thiếu Âm của bản gốc.</summary>
public sealed class InkTaiChiPreset : FormationPreset
{
    private readonly MeshInstance3D _ink;
    private readonly ShaderMaterial _mat;
    private readonly BillboardBatch _smoke;
    private readonly SparkBatch _motes;
    private readonly int _puffs;

    public InkTaiChiPreset(float radius, bool motes = true) : base(radius, 60, new("7f93b8"))
    {
        _mat = new ShaderMaterial { Shader = NativeVfxShaders.Get(TaiChi.Ink), RenderPriority = 0 };
        _mat.SetShaderParameter("seed", (float)(Seed % 89));
        _mat.SetShaderParameter("radius", radius);
        _ink = new MeshInstance3D { Name = "Ink", MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        Root.AddChild(_ink);
        _puffs = Math.Max(12, Budget.Count(radius > 8 ? 34 : 18));
        _smoke = AddSmoke(_puffs, new("08090d"), new("1c2230"));
        _motes = motes ? AddSparks(radius > 8 ? 60 : 24) : new SparkBatch(1) { Muted = true };
    }

    public override float Life => 1.7f;

    protected override void OnPlaced() => _ink.Mesh = GroundDisc(1.05f, 0.06f);

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        _smoke.Clear(); _motes.Clear();
        _smoke.Material.SetShaderParameter(Interned.Name("clock"), t);
        float gain = Smooth(t / 0.1f) * (1 - Smooth((t - 0.95f) / 0.7f));
        _mat.SetShaderParameter(Interned.Name("gain"), gain);
        _mat.SetShaderParameter(Interned.Name("reach"), 0.25f + 0.75f * Smooth(t / 0.24f));
        _mat.SetShaderParameter(Interned.Name("turn"), t * 0.9f);
        var rng = new VfxStream(Seed, 117);
        for (int i = 0; i < _puffs; i++)
        {
            // Một phần ba bốc thành cột ở tâm, còn lại cuộn quanh rìa.
            bool column = i % 2 == 0;
            float late = 0.3f * rng.Next(), k = Sat((t - late) / 1.2f), a = rng.Next() * MathF.Tau + t * 0.8f, s = rng.Next();
            float r = column ? Radius * 0.12f * s : Radius * (0.55f + 0.3f * s), up = column ? (1.4f + 2.6f * s) * Math.Min(1.5f, 0.6f + Radius * 0.12f) : 0.5f + 0.5f * s;
            _smoke.Emit(OnGround(a, r, 0.25f + up * k), (column ? 0.9f : 1.1f) * (0.55f + Radius * 0.14f) * (0.7f + 0.8f * k), 1, new Color(s, (column ? 1.3f : 0.7f) * Smooth(k * 7) * (1 - k), 0.1f + 0.4f * k, 0));
        }
        for (int i = 0, n = Budget.Count(Radius > 8 ? 60 : 24); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = Radius * MathF.Sqrt(rng.Next()), k = (rng.Next() + t * 0.7f) % 1;
            _motes.Emit(OnGround(a, r, 0.1f + 1.6f * k), Vector3.Up, 0.02f, 0.09f, new Color("b9c8e6"), 0.9f * (1 - k) * gain);
        }
        _smoke.Flush(); _motes.Flush();
    }

    protected override float LightEnergy(float t, float surge) => 0.25f;
}
