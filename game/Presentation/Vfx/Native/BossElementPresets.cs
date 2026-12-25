using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Lốc xoáy xanh trắng hình phễu, chân lốc loé xanh lam. Hai vỏ xoắn ngược chiều theo twinVortex.js của Eteru (SunneV, Apache-2.0),
/// thêm các vòng khí chồng tầng như bản gốc. Bề ngang 3,75 m.
/// </summary>
public sealed class FrostTornadoPreset : TravelPreset
{
    private const float Height = 5.6f, Wide = 1.8f;
    private readonly SolidBatch _funnel, _rings;
    private readonly BillboardBatch _dust, _foot;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public FrostTornadoPreset() : base(0.45f)
    {
        _funnel = Shaded(3, ElementMeshes.Tube, Funnel, "Funnel", 1);
        _foot = Flames(Budget.Count(26), new("f0faff"), new("4a8cff"), new("1a3ccc"), 1.2f);
        _rings = Qi(20, new(new("2a5f9a"), new("8fc8ec"), new("f4fcff")), 0.3f, sweep: true, name: "Rings");
        _dust = Mist(10, new("8fa9bf"), new("5f8fff"));
        _sparks = Dust(70);
        _light = AddLight(new("6f9bff"), 6);
        if (_light != null) _light.Position = Vector3.Up * 0.8f;
    }

    /// <summary>Trục lốc uốn lượn: lệch ngang ở độ cao h (0..1); shader dùng cùng công thức.</summary>
    private static Vector3 Sway(float h, float t) => new Vector3(MathF.Sin(h * 4 - t * 3.1f) - 0.6f, 0, MathF.Cos(h * 3.3f - t * 2.7f)) * (0.24f * h * Wide);

    private static float Flare(float h) => 0.22f + 0.78f * MathF.Pow(h, 1.25f);

    protected override void Fly(float t, float gain)
    {
        float grow = 0.4f + 0.6f * Smooth(t / 0.35f), clock = t + Seed % 53;
        for (int i = 0; i < 3; i++)
        {
            float r = Wide * (1 - 0.24f * i);
            _funnel.Emit(new Transform3D(Basis.FromScale(new Vector3(r, Height * grow * (1 - 0.06f * i), r)), Vector3.Zero), new Color(i * 0.37f, gain * (0.85f - 0.12f * i), i % 2 == 0 ? 1 : -1, 0));
        }
        for (int i = 0; i < 20; i++)
        {
            float h = (i / 20f + t * 0.22f) % 1, r = Wide * Flare(h) * 1.04f, spin = -(t * (9 - 4 * h) + i * 2.4f);
            var tilt = new Basis(Vector3.Right, 0.16f * MathF.Sin(i * 2.1f + t * 2));
            Arc(_rings, Vector3.Up * (h * Height * grow) + Sway(h, clock), tilt, spin, 4.4f, r, 0.1f, 0.8f * gain * Smooth(h * 8) * (1 - Smooth((h - 0.75f) / 0.25f)), 0.08f, i * 0.17f);
        }
        for (int i = 0; i < 10; i++)
        {
            float a = i * 0.63f + t * 5, k = (i * 0.1f + t * 0.8f) % 1;
            _dust.Emit(new Vector3(MathF.Cos(a) * (0.5f + 0.9f * k), 0.3f + 0.4f * k, MathF.Sin(a) * (0.5f + 0.9f * k)), 1 + 0.9f * k, 1, new Color(i * 0.13f, 0.5f * gain * (1 - k), 0.2f, 0));
        }
        var rng = new VfxStream(Seed, 91);
        for (int i = 0, n = Budget.Count(26); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau + t * 7, r = Wide * (0.25f + 0.65f * rng.Next()), s = rng.Next();
            _foot.Emit(Radial(a, 0, r), (1.1f + 0.7f * s) * gain, (1.1f + 0.8f * s) * gain, new Color(s, 0.32f * gain, 0.7f, 0));
        }
        for (int i = 0, n = Budget.Count(70); i < n; i++)
        {
            float k = (rng.Next() + t * 0.7f) % 1, foot = rng.Next(), a = rng.Next() * MathF.Tau + t * (12 - 6 * k);
            bool low = i % 2 == 0;
            float h = low ? 0.08f * k : k, r = low ? Wide * (0.3f + 0.7f * foot) : Wide * Flare(k) * 1.1f;
            var p = Vector3.Up * (0.1f + h * Height * grow) + Sway(h, clock) + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * r;
            _sparks.Emit(p, new Vector3(-MathF.Sin(a), 0.2f, MathF.Cos(a)), 0.022f, low ? 0.05f : 0.16f, i % 4 == 0 ? new Color("e6f4ff") : new Color("6fa4ff"), (low ? 2.4f : 1.4f) * (1 - k) * gain);
        }
        if (_light != null) _light.LightEnergy = 1.6f * gain;
    }

    private const string Funnel = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  float h = UV.y, r = 0.22 + 0.78 * pow(h, 1.25);
  float a = UV.x * 6.28318;
  r *= 1.0 + 0.10 * sin(a * 3.0 + h * 9.0 - clock * 8.0 * inst.b);
  VERTEX.xz = VERTEX.xz * r + vec2(sin(h * 4.0 - clock * 3.1) - 0.6, cos(h * 3.3 - clock * 2.7)) * 0.24 * h;
}
void fragment(){
  float h = UV.y, a = UV.x * 6.28318, turn = clock * 7.0 * inst.b;
  float spiral = 0.5 + 0.5 * sin(a * 2.0 + h * 21.0 * inst.b - turn * 2.0 + inst.r * 9.0);
  float n = fbm(vec2(cos(a - turn) * 1.7 + h * 3.0, sin(a - turn) * 1.7 + h * 7.0 - clock * 1.3) + inst.r * 11.0);
  float band = smoothstep(0.52, 0.95, spiral * 0.6 + n * 0.62);
  float al = (band * 0.42 + 0.07 * n) * smoothstep(0.0, 0.08, h) * (1.0 - smoothstep(0.7, 1.0, h + (n - 0.5) * 0.35)) * inst.g;
  if (al <= 0.004) discard;
  vec3 low = vec3(0.20, 0.42, 1.0), high = vec3(0.40, 0.70, 0.95);
  ALBEDO = mix(mix(low, high, smoothstep(0.0, 0.45, h)), vec3(1.0), band * 0.28);
  ALPHA = clamp(al, 0.0, 0.9);
}";
}

/// <summary>Tảng dung nham của bản gốc lăn ầm ầm trong ngọn lửa vàng, khói đen cuộn phía sau. Bề ngang lửa đúng làn 5 m.</summary>
public sealed class LavaBoulderPreset : TravelPreset
{
    private const float Radius = 1.55f, HalfLane = 2.5f;
    private readonly SolidBatch _rock, _chips, _shell;
    private readonly BillboardBatch _flames, _smoke, _blaze;
    private readonly SparkBatch _embers;
    private readonly OmniLight3D? _light;

    public LavaBoulderPreset() : base(0.6f)
    {
        _rock = Relics(1, Relic.LavaBoulder, new("ff5a14"), 0.8f, 0.3f, 0f);
        _chips = Solids(Budget.Count(16), ElementMeshes.Rock, new SolidLook(new("2a1712"), new("5a1c0c"), new("ff6a1c"), 0.1f, 0.8f, 6, 0.6f), "Chips");
        _shell = Shaded(2, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "Shell", 1);
        _shell.Material.SetShaderParameter("body", new Color("ffa01c"));
        _shell.Material.SetShaderParameter("tip", new Color("b03a06"));
        _flames = Flames(Budget.Count(46), new("fff4a8"), new("ffb41e"), new("b02a04"), 2.1f);
        _blaze = Mist(Budget.Count(20), new("e88a14"), new("fff0a0"));
        _smoke = Mist(Budget.Count(16), new("17110e"), new("6a2c10"));
        _embers = Dust(46);
        _light = AddLight(NativePalette.Fire.Light, 8);
    }

    protected override void Fly(float t, float gain)
    {
        float roll = -Travelled / Radius, hop = 0.07f * MathF.Abs(MathF.Sin(Travelled * 2.1f));
        var centre = Vector3.Up * (Radius * 0.96f + hop);
        _rock.Emit(new Transform3D((new Basis(Vector3.Back, roll) * new Basis(Vector3.Up, Seed % 6)).Scaled(Vector3.One * (Radius * Smooth(t / 0.1f))), centre), new Color(0.3f, 0.25f * gain, Since < 0 ? 1 : gain, 0));
        for (int i = 0; i < 2; i++)
            _shell.Emit(new Transform3D(new Basis(Vector3.Back, 0.55f).ScaledLocal(new Vector3(2.1f, 3.9f - i, 2.1f) * gain), new Vector3(-1.9f, 0.1f, 0)), new Color(i * 0.4f, 0.8f * gain, t, i == 0 ? 2.6f : -2.2f));
        var rng = new VfxStream(Seed, 95);
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            float back = rng.Next(), z = rng.Next() * 2 - 1, s = rng.Next(), d = 0.2f + 4 * back * back;
            if (d > Travelled + 1.4f) continue;
            float cool = 1 - 0.72f * back;
            _flames.Emit(new Vector3(-d, 0, z * HalfLane * 0.86f * (0.55f + 0.45f * back)), (2.4f + 1.2f * s) * cool * gain, (5.2f - 1.2f * MathF.Abs(z)) * cool * (0.7f + 0.5f * s) * gain, new Color(s, 0.72f * gain * cool, 0.6f, 0));
        }
        for (int i = 0, n = Budget.Count(20); i < n; i++)
        {
            float k = (rng.Next() + t * 1.1f) % 1, z = rng.Next() * 2 - 1;
            if (k * 3.4f < Travelled + 1) _blaze.Emit(new Vector3(-0.7f - 3.2f * k, 0.9f + 1.5f * k * rng.Next(), z * 1.6f), 2 + 0.8f * k, 1, new Color(i * 0.23f, 0.7f * gain * Smooth(k * 6) * (1 - k), 0.8f * k, 0));
        }
        for (int i = 0, n = Budget.Count(16); i < n; i++)
        {
            float k = (rng.Next() + t * 0.7f) % 1, z = rng.Next() - 0.5f;
            if (k * 4 < Travelled + 1) _smoke.Emit(new Vector3(-0.9f - 3.8f * k, 2.2f + 2.3f * k, z * 2), 1.5f + 2 * k, 1, new Color(i * 0.17f, 0.62f * gain * Smooth(k * 5) * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(16); i < n; i++)
        {
            float k = (rng.Next() + t * 1.5f) % 1, z = rng.Next() - 0.5f, s = rng.Next(), age = k / 1.5f;
            if (k * 3 < Travelled) _chips.Emit(Tumble(new Vector3(-0.8f - 3 * k, Math.Max(0.06f, 3.2f * s * age - 4.9f * age * age + 0.1f), z * (1.5f + 2.5f * k)), (0.12f + 0.18f * s) * gain, s, t, 9), new Color(s, 1.2f * (1 - k), 1, 0));
        }
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            float k = (rng.Next() + t * 1.2f) % 1, z = rng.Next() - 0.5f;
            _embers.Emit(new Vector3(-4 * k * rng.Next() - 0.3f, 0.5f + 3.6f * k, z * 4), new Vector3(-0.5f, 1, 0), 0.022f, 0.09f, new Color("ffb24a"), 2 * (1 - k) * gain);
        }
        if (_light != null) { _light.Position = new Vector3(-0.8f, 2.4f, 0); _light.LightEnergy = 2.2f * gain; }
    }
}

/// <summary>Vành lửa có khối xoay nằm ngang: dùng chung cho vành bay và vành phủ vùng.</summary>
internal static class FireHoop
{
    /// <summary>Vòng xuyến bán kính ngoài 1 m.</summary>
    internal static readonly TorusMesh Thin = new() { InnerRadius = 0.8f, OuterRadius = 1f, Rings = 96, RingSegments = 12 };
    internal static readonly TorusMesh Mesh = new() { InnerRadius = 0.86f, OuterRadius = 1f, Rings = 72, RingSegments = 14 };

    internal const string Shader = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  float a = atan(VERTEX.z, VERTEX.x);
  float lick = noise(vec2(cos(a - clock * 2.0) * 4.0 + inst.r * 9.0, sin(a - clock * 2.0) * 4.0 + clock * 1.6));
  VERTEX += NORMAL * (lick - 0.45) * 0.06;
  obj = VERTEX;
}
void fragment(){
  float a = atan(obj.z, obj.x) - clock * 5.0 * inst.b, r = length(obj.xz);
  vec2 q = vec2(cos(a), sin(a)) * 2.6;
  float n = fbm(q + vec2(obj.y * 6.0, r * 7.0) + inst.r * 13.0);
  float streak = 0.5 + 0.5 * sin(a * 2.0 + r * 16.0 + n * 5.0);
  float face = abs(dot(normalize(NORMAL), normalize(VIEW)));
  float heat = clamp(n * 1.25 + streak * 0.75 - 0.62, 0.0, 1.0);
  float al = smoothstep(0.0, 0.3, heat) * smoothstep(0.0, 0.5, face) * inst.g;
  if (al <= 0.004) discard;
  vec3 col = mix(vec3(0.55, 0.02, 0.0), vec3(1.0, 0.17, 0.02), smoothstep(0.1, 0.5, heat));
  col = mix(col, vec3(1.0, 0.80, 0.58), smoothstep(0.62, 0.95, heat));
  ALBEDO = col * al * (0.75 + 0.75 * heat);
  ALPHA = al * 0.75;
}";
}

/// <summary>Vành lửa nằm ngang vừa xoay vừa bay tới, mép vành liếm lửa ra ngoài. Đường kính bằng làn 4,69 m.</summary>
public sealed class FireHoopPreset : TravelPreset
{
    private const float Radius = 2.15f;
    private readonly SolidBatch _hoop, _arcs;
    private readonly BillboardBatch _flames;
    private readonly SparkBatch _embers;

    public FireHoopPreset() : base(0.3f)
    {
        _hoop = Shaded(3, FireHoop.Mesh, FireHoop.Shader, "Hoop", 2);
        _arcs = Qi(4, new(new("8a1c04"), new("ff7a1c"), new("fff0b4")), 0.22f, sweep: true, name: "HoopArcs");
        _flames = Boards(Budget.Count(36), ElementShaders.Flame, "Flames", 1);
        _embers = Dust(44);
    }

    protected override void Fly(float t, float gain)
    {
        float r = Radius * (0.55f + 0.45f * Smooth(t / 0.16f));
        for (int i = 0; i < 3; i++)
        {
            var tilt = new Basis(new Vector3(MathF.Cos(i * 2.1f + t * 5), 0, MathF.Sin(i * 2.1f + t * 5)), 0.09f);
            float size = r * (1 - 0.07f * i);
            _hoop.Emit(new Transform3D(tilt.Scaled(new Vector3(size, size * (1.5f - 0.3f * i), size)), Vector3.Zero), new Color(i * 0.29f, gain * (1 - 0.18f * i), i == 1 ? -0.7f : 1, 0));
        }
        for (int i = 0; i < 4; i++)
            Arc(_arcs, Vector3.Up * 0.05f, Basis.Identity, t * 11 + i * MathF.PI / 2, 1.5f, r * 1.1f, 0.12f, 0.7f * gain, 0.12f, i * 0.21f);
        var rng = new VfxStream(Seed, 97);
        for (int i = 0, n = Budget.Count(36); i < n; i++)
        {
            float a = (i + rng.Next()) * MathF.Tau / n + t * 5, s = rng.Next();
            _flames.Emit(new Vector3(MathF.Cos(a) * r * 0.92f, -0.12f, MathF.Sin(a) * r * 0.92f), (0.9f + 0.5f * s) * gain, (0.9f + 0.6f * s) * gain, new Color(s, 0.28f * gain, 0.5f, 0));
        }
        for (int i = 0, n = Budget.Count(44); i < n; i++)
        {
            float k = (rng.Next() + t * 1.7f) % 1, a = rng.Next() * MathF.Tau + t * 6;
            _embers.Emit(new Vector3(MathF.Cos(a) * r * (1 + 0.3f * k) - k, 0.4f * k, MathF.Sin(a) * r * (1 + 0.3f * k)), new Vector3(-MathF.Sin(a), 0.3f, MathF.Cos(a)), 0.02f, 0.13f, new Color("ffa840"), 2 * (1 - k) * gain);
        }
    }
}

/// <summary>Vành lửa phủ vùng: vành xoay lơ lửng đúng mép sát thương, mỗi đợt lửa táp từ mép vào tâm.</summary>
public sealed class FireHoopFieldPreset : FormationPreset
{
    private readonly SolidBatch _hoop;
    private readonly BillboardBatch _flames, _smoke;
    private readonly SparkBatch _embers;

    public FireHoopFieldPreset(float radius, float interval) : base(radius, interval, NativePalette.Fire.Light)
    {
        _hoop = AddShaded(3, FireHoop.Thin, FireHoop.Shader, "Hoop", 2);
        _flames = AddBillboards(Math.Max(34, Budget.Count(84)), ElementShaders.Flame, "Flames", 1);
        _smoke = AddSmoke(8, new("2a1a14"), new("c84a14"));
        _embers = AddSparks(80);
    }

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        _hoop.Clear(); _flames.Clear(); _smoke.Clear(); _embers.Clear();
        _hoop.Material.SetShaderParameter(Interned.Name("clock"), t);
        _flames.Material.SetShaderParameter(Interned.Name("clock"), t);
        _smoke.Material.SetShaderParameter(Interned.Name("clock"), t);
        for (int i = 0; i < 3 && env > 0.01f; i++)
        {
            var tilt = new Basis(new Vector3(MathF.Cos(i * 2.1f + t * 2), 0, MathF.Sin(i * 2.1f + t * 2)), 0.05f);
            float size = Radius * (1 - 0.05f * i) * (0.6f + 0.4f * Smooth(t / 0.3f));
            _hoop.Emit(new Transform3D(tilt.Scaled(new Vector3(size, 2.6f, size)), Vector3.Up * (0.75f + 0.12f * i)), new Color(i * 0.31f, env * (0.95f - 0.15f * i), i == 1 ? -0.6f : 1, 0));
        }
        var rng = new VfxStream(Seed, 99);
        for (int i = 0, n = Math.Max(34, Budget.Count(84)); i < n; i++)
        {
            float s = rng.Next(), a = (i + rng.Next()) * MathF.Tau / n * 3 + t * 0.7f, inner = rng.Next();
            bool fence = i % 3 != 0;
            // Mỗi đợt một làn lửa chạy từ mép vào tâm.
            float r = fence ? FenceRadius * 0.95f : Radius * (0.12f + 0.75f * inner), front = 1 - Sat(age / 0.45f);
            float hot = fence ? 0.6f + 0.4f * surge : wave < 0 ? 0 : MathF.Exp(-MathF.Pow((inner - front) * 3.2f, 2)) * (1 - Smooth((age - 0.35f) / 0.3f));
            _flames.Emit(OnGround(a, r), (1.6f + 0.9f * s) * hot * env, (2.2f + 1.7f * s) * hot * env, new Color(s, 0.7f * hot * env, 0.5f + 0.4f * surge, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float k = (i / 8f + t * 0.35f) % 1;
            _smoke.Emit(OnGround(i * 2.4f + t * 0.3f, Radius * 0.7f, 0.8f + 2.4f * k), 1.4f + 1.6f * k, 1, new Color(i * 0.17f, 0.28f * env * Smooth(k * 5) * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(80); i < n; i++)
        {
            float k = (rng.Next() + t * 0.8f) % 1, a = rng.Next() * MathF.Tau + t * 1.4f, r = Radius * MathF.Sqrt(rng.Next());
            _embers.Emit(OnGround(a, r, 0.1f + 2.8f * k), new Vector3(-MathF.Sin(a), 1, MathF.Cos(a)), 0.02f, 0.1f, new Color("ffa23a"), (1.4f + surge) * (1 - k) * env);
        }
        _hoop.Flush(); _flames.Flush(); _smoke.Flush(); _embers.Flush();
    }

    protected override float LightEnergy(float t, float surge) => 1.5f + 0.2f * MathF.Sin(t * 13) + surge;
}

/// <summary>Cụm đá rêu quỷ của bản gốc xé đất trồi lên quanh một quầng sáng xanh trắng, rung rồi sụt xuống.</summary>
public sealed class FelGatePreset : GuPreset
{
    private readonly SolidBatch _rocks, _chips, _cracks, _rays;
    private readonly BillboardBatch _glow, _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public FelGatePreset()
    {
        _rocks = Relics(1, Relic.FelRocks, new("7fe0a0"), 1.3f, 0.15f, 0f);
        _chips = Solids(Budget.Count(18), ElementMeshes.Rock, new SolidLook(new("2c3a24"), new("55703a"), new("8fe0a0"), 0, 0.9f, 7, 0.7f), "Chips");
        _cracks = Shaded(1, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("5fd8d0"));
        _rays = Shaded(7, ElementMeshes.Stroke, VolleyPreset.Tail, "GateLight", 2);
        _rays.Material.SetShaderParameter("mid", new Color("2f9fb0"));
        _rays.Material.SetShaderParameter("high", new Color("e8ffff"));
        _glow = Mist(6, new("a8f0f0"), new("f4ffff"));
        _dust = Mist(6, new("4a4a38"), new("5fa88f"));
        _sparks = Dust(34);
        _light = AddLight(new("7fe8e8"), 6);
        if (_light != null) _light.Position = Vector3.Up * 1.2f;
    }

    public override float Life => 1.3f;

    protected override void Draw(float t)
    {
        float up = 1 - MathF.Pow(1 - Sat(t / 0.2f), 3), sink = Smooth((t - 0.85f) / 0.42f), fade = 1 - sink, turn = Seed % 628 / 100f;
        float shake = MathF.Sin(t * 70) * 0.05f * MathF.Exp(-t * 6);
        var rng = new VfxStream(Seed, 101);
        _rocks.Emit(new Transform3D(new Basis(Vector3.Up, turn) * new Basis(Vector3.Right, shake), Vector3.Up * (-4.4f * (1 - up) - 4.4f * sink)), new Color(0.2f, 0.35f * MathF.Exp(-t * 4), 1, 0));
        _cracks.Emit(new Transform3D(new Basis(Vector3.Up, turn), Vector3.Zero), new Color(turn, fade, Sat(t / 0.15f) * 0.36f, 0));
        float beam = Smooth(t / 0.12f) * (1 - Smooth((t - 0.35f) / 0.5f));
        for (int i = 0; i < 7; i++)
        {
            float a = i * MathF.Tau / 7 + turn, tall = (2.2f + 1.6f * rng.Next()) * beam;
            if (tall < 0.05f) continue;
            var x = (Vector3.Down + new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * -0.22f).Normalized();
            var y = x.Cross(Vector3.Back).Normalized();
            _rays.Emit(new Transform3D(new Basis(x * tall, y * 0.8f, x.Cross(y) * 0.8f), new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.8f), new Color(0, 0.6f * beam, 0, 0));
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.05f + turn;
            _glow.Emit(new Vector3(MathF.Cos(a) * 0.7f, 0.45f, MathF.Sin(a) * 0.7f), 1.9f, 1, new Color(i * 0.2f, 0.8f * beam, 0, 0));
            _dust.Emit(new Vector3(MathF.Cos(a) * (1.8f + t), 0.4f + 0.5f * t, MathF.Sin(a) * (1.8f + t)), 1.4f + 1.4f * t, 1, new Color(i * 0.14f, 0.4f * fade * Smooth(t / 0.08f), Sat(t), 0));
        }
        for (int i = 0, n = Budget.Count(18); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = 2 + 2.4f * rng.Next(), s = rng.Next(), r = 0.8f + v * 0.7f * t;
            _chips.Emit(Tumble(new Vector3(MathF.Cos(a) * r, Math.Max(0.07f, v * 1.5f * t - 4.9f * t * t), MathF.Sin(a) * r), (0.14f + 0.2f * s) * fade, s, t, 8), new Color(s, 0.1f, 1, 0));
        }
        for (int i = 0, n = Budget.Count(34); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = 2.6f * rng.Next(), k = (rng.Next() + t) % 1;
            _sparks.Emit(new Vector3(MathF.Cos(a) * r, 3 * k, MathF.Sin(a) * r), Vector3.Up, 0.02f, 0.12f, new Color("9ff5e8"), 1.6f * (1 - k) * fade);
        }
        if (_light != null) _light.LightEnergy = 2 * beam;
    }
}
