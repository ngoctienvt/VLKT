using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Cửu Vỹ Hoa Tiên: chín đuôi hồ ly lông mượt xoè sau lưng và ve vẩy suốt mười lăm giây, hồ hoả hồng bay quanh, cánh hoa cuốn theo.
/// Khi còn thổi tiêu (gather) đuôi mọc dần từng chiếc.
/// </summary>
public sealed class NineTailFoxPreset : UltimatePreset
{
    private readonly bool _gather;
    private readonly SolidBatch _tails, _petals, _scarves;
    private readonly BillboardBatch _fire, _haze;
    private readonly SparkBatch _motes;
    private readonly OmniLight3D? _light;

    public NineTailFoxPreset(bool gather)
    {
        _gather = gather;
        _tails = Shaded(9, CanKhonShaders.StreamMesh, FoxTail, "Tails", 0);
        _petals = Plumes(Budget.Count(gather ? 60 : 44), SongMeshes.Petal, PlumeLook.Peach, "Petals");
        _scarves = Qi(6, new(new("e88aa6"), new("f9c6d4"), new("fff6f4")), 0.10f, sweep: true, name: "Song");
        _fire = Fire(9, new("fff4f8"), new("ff8fc0"), new("a83fa0"), 1.5f);
        _haze = Mist(8, new("d9a3b8"), new("fff0f4"));
        _motes = Dust(100);
        _light = AddLight(new("ffc4da"), 8);
        if (_light != null) _light.Position = new Vector3(-0.6f, 1.8f, 0);
    }

    protected override float Seconds => _gather ? 3.5f : 15.6f;
    protected override float Outro => _gather ? 0.25f : 0.8f;

    protected override void Draw(float t)
    {
        // Lúc gồng đặt lơ lửng 2,34 m nên hạ gốc về ngang hông người.
        var waist = new Vector3(-0.22f, _gather ? 0.95f - 2.34f : 0.95f, 0);
        if (!_gather) Steady();
        float env = Envelope(t, _gather ? 0.3f : 0.25f), hail = _gather ? 0 : 1 - Smooth((t - 0.5f) / 1.4f);
        for (int i = 0; i < 9; i++)
        {
            // Đuôi giữa mọc trước, rồi lần lượt ra hai bên.
            int order = Math.Abs(i - 4) * 2 - (i > 4 ? 1 : 0);
            float grow = _gather ? Smooth((t - 0.28f * order) / 0.55f) : 1, spread = (i - 4) / 4f;
            float size = (2.5f - 0.35f * MathF.Abs(spread) + 1.2f * hail) * (0.25f + 0.75f * grow);
            if (grow < 0.01f) continue;
            // Mặt phẳng đuôi: lùi về sau, xoè sang bên và hơi ngả.
            var basis = new Basis(Vector3.Right, spread * 1.45f) * new Basis(Vector3.Back, 0.12f * MathF.Sin(t * 0.9f + i));
            _tails.Emit(new Transform3D(basis.Scaled(Vector3.One * size), waist), new Color(i * 0.137f, 0.55f + hail, grow * env, 0.088f + 0.014f * (i % 3)));
        }
        var ground = Vector3.Up * (_gather ? -2.34f : 0);
        var rng = new VfxStream(Seed, 471);
        for (int i = 0, n = Budget.Count(_gather ? 60 : 44); i < n; i++)
        {
            float k = (rng.Next() + t * 0.3f) % 1, s = rng.Next(), a = rng.Next() * MathF.Tau - t * 1.4f - 2 * k, r = 0.9f + 1.9f * s * (1 - 0.4f * k);
            _petals.Emit(Tumble(ground + Radial(a, 0.1f + 3.1f * k, r), 0.15f + 0.13f * rng.Next(), s, t, 2.4f), new Color(s, env * MathF.Sin(k * MathF.PI), 0.3f, 0));
        }
        for (int i = 0; i < 9; i++)
        {
            float a = i * MathF.Tau / 9 + t * 0.9f, bob = 1.2f + 0.5f * MathF.Sin(t * 1.7f + i * 2.2f), size = 0.42f + 0.25f * hail;
            _fire.Emit(ground + Radial(a, bob, 1.9f + 0.9f * hail), size * env, size * 1.7f * env, new Color(i * 0.11f, 0.85f * env, 0.5f, 0));
        }
        for (int i = 0; i < 6; i++)
            Arc(_scarves, ground + Vector3.Up * (0.3f + 0.45f * i), new Basis(new Vector3(MathF.Cos(i * 1.7f), 0, MathF.Sin(i * 1.7f)), 0.2f), -t * 2.4f + i * 2.1f, 2.1f, 1.2f + 0.16f * i, 0.2f, 0.5f * env, 0.2f, i * 0.16f);
        for (int i = 0; i < 8; i++) _haze.Emit(ground + Radial(i * 0.785f, 0.3f, 1 + 0.7f * (i % 3)), 1.6f, 1, new Color(i * 0.21f, 0.16f * env, 0.4f, 0));
        Swirl(_motes, Budget.Count(100), 0.4f, 2.6f, 3.6f, t, -1.6f, new("fff4f6"), new("ff9cc4"), env, 0.02f);
        if (_light != null) _light.LightEnergy = (0.7f + hail) * env;
    }

    /// <summary>
    /// Đuôi hồ ly: gốc nhỏ, thân phồng, chóp nhọn trắng; uốn hình chữ S và vẫy chậm. Rìa tơi thành lông. INSTANCE_CUSTOM: r = seed, g = độ rực, b = phần đã mọc, a = bề dày.
    /// </summary>
    private const string FoxTail = @"
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled, shadows_disabled;
uniform float clock = 0.0;
varying vec4 inst;
varying vec2 at;
" + ElementShaders.Noise + @"
vec3 spine(float u){
  float ph = inst.r * 6.28318, w = clock * 1.5 + ph;
  float back = 0.95 * u - 0.30 * u * u * u;
  float up = -0.18 * u + 1.25 * u * u - 0.18 * u * u * u;
  return vec3(-back + 0.10 * u * sin(w - u * 3.0), up + 0.07 * u * sin(w * 1.2 - u * 3.5), u * u * 0.24 * sin(w - u * 2.6));
}
void vertex(){
  inst = INSTANCE_CUSTOM;
  float u = UV.y * inst.b, ring = UV.x * 6.28318;
  at = vec2(UV.x, UV.y);
  vec3 p = spine(u), along = normalize(spine(u + 0.01) - spine(u - 0.01));
  vec3 side = normalize(cross(along, vec3(0.0, 0.0, 1.0)));
  vec3 lift = cross(side, along);
  vec3 dir = side * cos(ring) + lift * sin(ring);
  float v = UV.y;
  float w = 0.16 + 0.95 * smoothstep(0.0, 0.62, v);
  w *= sqrt(max(0.0, 1.0 - pow(clamp((v - 0.55) / 0.45, 0.0, 1.0), 1.7)));
  float tuft = noise(vec2(UV.x * 26.0 + inst.r * 30.0, v * 7.0));
  w *= 0.86 + 0.34 * tuft * smoothstep(0.1, 0.5, v);
  VERTEX = p + dir * w * inst.a;
  NORMAL = normalize(dir + along * (0.35 * tuft));
}
void fragment(){
  if (inst.b < 0.01) discard;
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  float seed = inst.r * 23.0;
  float strands = fbm(vec2(at.x * 62.0 + seed, at.y * 9.0)), fine = noise(vec2(at.x * 190.0 + seed, at.y * 16.0 + strands * 3.0));
  float facing = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
  // Rìa lông: chỗ nhìn nghiêng thì chừa khe giữa các sợi.
  if (facing < 0.42 * smoothstep(0.35, 0.75, fine)) discard;
  float tip = smoothstep(0.58, 0.80, at.y + 0.16 * (strands - 0.5));
  vec3 fur = mix(vec3(0.72, 0.26, 0.36), vec3(0.93, 0.58, 0.62), smoothstep(0.3, 0.7, strands));
  fur = mix(fur, vec3(1.0, 0.97, 0.95), tip) * (0.38 + 0.46 * fine);
  float edge = pow(1.0 - facing, 2.0);
  ALBEDO = fur; ROUGHNESS = 0.85;
  EMISSION = fur * 0.06 + vec3(1.0, 0.36, 0.58) * edge * (0.22 + 0.3 * inst.g) + vec3(1.0, 0.7, 0.8) * tip * 0.10 * inst.g;
}";
}

/// <summary>Hấp Tinh Trận mở máy: đoá sen thép dưới chân bung cánh lưỡi dao, kim châm văng ra, tia lửa và khói cơ quan.</summary>
public sealed class IronLotusPreset : UltimatePreset
{
    private static readonly SolidLook Gunmetal = new(new("6c7680"), new("2f3740"), new("7fe8b0"), 0.85f, 0.28f, 5f);
    private readonly SolidBatch _blades, _needles, _streaks, _arcs;
    private readonly BillboardBatch _smoke;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public IronLotusPreset()
    {
        _blades = Solids(26, SongMeshes.Petal, Gunmetal, "Blades");
        _needles = Solids(Budget.Count(40), ElementMeshes.Spike, Gunmetal, "Needles");
        _streaks = Beams(Budget.Count(40), new("5fd8a0"), new("f2fff8"), "Streaks");
        _arcs = Qi(8, new(new("3fa888"), new("a8ecce"), new("f6fffa")), 0.09f, sweep: true, name: "Pull");
        _smoke = Mist(12, new("56625e"), new("bfe8d6"));
        _sparks = Dust(80);
        _light = AddLight(new("a4f0cc"), 7);
        if (_light != null) _light.Position = Vector3.Up;
    }

    protected override float Seconds => 2.2f;

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.1f), snap = Sat(t / 0.22f), open = 1 - MathF.Pow(1 - snap, 3) + 0.14f * MathF.Sin(snap * MathF.PI);
        for (int i = 0; i < 26; i++)
        {
            bool inner = i >= 14;
            int n = inner ? 12 : 14;
            float a = i * MathF.Tau / n + (inner ? -1 : 1) * 0.9f * MathF.Max(0, t - 0.3f), pitch = Mathf.Lerp(1.5f, inner ? 0.75f : 0.24f, open), len = (inner ? 1.0f : 1.5f) * env;
            var o = Radial(a, 0, 1);
            var along = o * MathF.Cos(pitch) + Vector3.Up * MathF.Sin(pitch);
            var side = o.Cross(Vector3.Up).Normalized();
            _blades.Emit(new Transform3D(new Basis(along * len, side.Cross(along) * len, side * len * 0.8f), o * 0.35f + Vector3.Up * 0.08f), new Color(i * 0.09f, 0.35f + 0.8f * MathF.Exp(-5 * t), env, 0));
        }
        var rng = new VfxStream(Seed, 481);
        for (int i = 0, n = Budget.Count(40); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, late = 0.12f + 0.25f * rng.Next(), k = (t - late) / 0.55f;
            if (k is <= 0 or >= 1) continue;
            var d = Radial(a, 0.15f + 0.5f * rng.Next(), 1).Normalized();
            var at = Vector3.Up * 0.5f + d * (0.6f + 3.6f * k);
            Needle(_needles, at, d, 0.5f, i * 0.1f, 1 - Smooth((k - 0.7f) / 0.3f));
            Ray(_streaks, at, d, 1.1f * MathF.Min(1, k * 3), 0.13f, 0.8f * (1 - k));
        }
        for (int i = 0; i < 8; i++)
            Arc(_arcs, Vector3.Up * (0.25f + 0.16f * i), new Basis(new Vector3(MathF.Cos(i), 0, MathF.Sin(i)), 0.1f), -t * 9 + i * 1.7f, 1.9f, 2.2f - 0.15f * i, 0.2f, 0.65f * env, 0.2f, i * 0.12f);
        Billow(_smoke, 0.5f, 3, 12, t, 1.3f, 1.2f, 0.4f, 3);
        Swirl(_sparks, Budget.Count(80), 0.3f, 2.4f, 1.8f, t, -4, new("ffe2a0"), new("9cf4c8"), env, 0.018f);
        if (_light != null) _light.LightEnergy = 1.3f * env * MathF.Exp(-t);
    }

    /// <summary>Kim thép: thân mảnh, mũi theo hướng bay.</summary>
    internal static void Needle(SolidBatch batch, Vector3 tip, Vector3 dir, float length, float seed, float shown)
    {
        var d = dir.Normalized();
        var x = d.Cross(Mathf.Abs(d.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        batch.Emit(new Transform3D(new Basis(x * 0.11f, d * length, x.Cross(d) * 0.11f), tip - d * length), new Color(seed, 0.8f, shown, 0));
    }
}

/// <summary>
/// Hấp Tinh Tiêu: phi tiêu răng cưa khổng lồ quay tít bay chậm, gió xoáy hút vào tâm, từng loạt Hấp Tinh Châm bắn ra mọi phía tới mép làn, cày rãnh và toé lửa.
/// </summary>
public sealed class StarAbsorbShurikenPreset : TravelPreset
{
    protected override float Fleck => 0;
    private const float HalfLane = 3.125f;
    private static readonly SolidLook NeedleSteel = new(new("b8c6cc"), new("5d6c72"), new("8ff0c0"), 0.85f, 0.22f, 4f);
    private readonly SolidBatch _star, _ghost, _pull, _needles, _streaks, _rocks;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public StarAbsorbShurikenPreset() : base(0.4f)
    {
        _star = Relics(1, Relic.Shuriken, new("a8ffd8"), 0.95f, 0.02f, 0.8f);
        _ghost = Relics(2, Relic.Shuriken, new("8ff0c0"), 1.1f, 0.3f, ghost: true);
        _pull = Qi(5, new(new("3fa888"), new("a8ecce"), new("f6fffa")), 0.05f, sweep: true, name: "Pull");
        _needles = Solids(Budget.Count(34), ElementMeshes.Spike, NeedleSteel, "Needles");
        _streaks = Tails(Budget.Count(34), new("5fd8a0"), new("f2fff8"), "Streaks");
        _rocks = Solids(Budget.Count(10), ElementMeshes.Rock, SolidLook.Stone, "Rocks");
        _dust = Mist(9, new("6c6a5c"), new("cfeede"));
        _sparks = Dust(60);
        _light = AddLight(new("a4f0cc"), 6);
        if (_light != null) _light.Position = Vector3.Up;
    }

    protected override void Fly(float t, float gain)
    {
        float born = Smooth(t / 0.25f), spin = -t * 17, size = 1.45f * born;
        var at = Vector3.Up * (0.85f + 0.05f * MathF.Sin(t * 5));
        var lean = new Basis(Vector3.Right, 0.10f * MathF.Sin(t * 2.3f)) * new Basis(Vector3.Back, -0.08f);
        _star.Emit(new Transform3D((lean * new Basis(Vector3.Up, spin)).Scaled(Vector3.One * Math.Max(0.02f, size)), at), new Color(0.2f, 0.12f, gain, 0));
        for (int i = 0; i < 1; i++)
            _ghost.Emit(new Transform3D((lean * new Basis(Vector3.Up, spin + 0.25f * (i + 1))).Scaled(Vector3.One * Math.Max(0.02f, size * (1.03f + 0.04f * i))), at), new Color(0.4f, 0.5f, (0.16f - 0.07f * i) * gain, 0));
        for (int i = 0; i < 5; i++)
        {
            // Gió bị hút: vòng thu nhỏ dần vào tâm tiêu.
            float k = (t * 1.3f + i / 5f) % 1, r = Mathf.Lerp(HalfLane, 1.8f, k);
            Arc(_pull, at + Vector3.Up * (0.3f * ((i % 3) - 1) * (1 - k)), lean, spin * 0.45f + i * 2.1f, 1.6f, r, 0.25f, 0.5f * gain * MathF.Sin(k * MathF.PI), 0.2f, i * 0.11f);
        }
        var rng = new VfxStream(Seed, 491);
        for (int i = 0, n = Budget.Count(34); i < n; i++)
        {
            // Hai loạt kim mỗi giây, mỗi loạt một hướng khác.
            float clock = t * 2 + (i % 2) * 0.5f, k = clock % 1, a = rng.Next() * MathF.Tau + MathF.Floor(clock) * 2.4f, far = (HalfLane - 1.2f) * (0.8f + 0.2f * rng.Next()), q = Sat(k / 0.45f);
            if (q >= 1) continue;
            var d = Radial(a, 0.12f * (rng.Next() - 0.4f), 1).Normalized();
            var tip = at + d * (1.2f + far * q);
            IronLotusPreset.Needle(_needles, tip, d, 0.55f, i * 0.1f, gain * (1 - Smooth((q - 0.75f) / 0.25f)));
            UltimatePreset.Ray(_streaks, tip, d, 1.2f * MathF.Min(1, q * 3), 0.14f, 0.85f * (1 - q) * gain);
        }
        for (int i = 0; i < 9; i++)
        {
            float k = (rng.Next() + t * 0.9f) % 1, back = 0.6f + 3 * k;
            if (back < Travelled + 0.4f) _dust.Emit(new Vector3(-back, 0.3f + 0.6f * k, (rng.Next() - 0.5f) * 3), 1.1f + 1.2f * k, 1, new Color(i * 0.2f, 0.32f * gain * (1 - k) * Smooth(k * 6), k, 0));
        }
        for (int i = 0, n = Budget.Count(10); i < n; i++)
        {
            float k = (rng.Next() + t * 1.4f) % 1, s = rng.Next(), a = rng.Next() * MathF.Tau;
            _rocks.Emit(Tumble(Radial(a, 1.2f * s * 4 * k * (1 - k), 0.6f + 1.9f * k), (0.05f + 0.09f * s) * gain, s, t, 8), new Color(s, 0, 1, 0));
        }
        for (int i = 0, n = Budget.Count(60); i < n; i++)
        {
            float k = (rng.Next() + t * 2.2f) % 1, a = rng.Next() * MathF.Tau + spin, r = size * 1.05f + 1.3f * k;
            _sparks.Emit(at + Radial(a, -0.5f * k * k, r), new Vector3(MathF.Sin(a), -0.2f, -MathF.Cos(a)), 0.016f, 0.2f, i % 3 == 0 ? new Color("ffe2a0") : new Color("b8ffdc"), 1.9f * (1 - k) * gain);
        }
        if (_light != null) _light.LightEnergy = 1.1f * gain;
    }
}

/// <summary>
/// Đả Cẩu Côn Trận: mười tám cây trúc bổng xanh ngọc giáng xuống cắm thành hai vòng, mỗi giây cả trận dộng xuống một nhịp, bóng gậy quét ngang tới mép
/// 10,94 m, kình vàng dựng cột và đất nứt.
/// </summary>
public sealed class StaffArrayPreset : UltimatePreset
{
    private const float Reach = 10.9375f, First = 0.6f;
    private static readonly SolidLook Bamboo = new(new("3f8f4a"), new("7fc46a"), new("d8ff9a"), 0.15f, 0.3f, 5f);
    private static readonly SolidLook Knot = new(new("c79a3a"), new("8a6420"), new("ffe08a"), 0.7f, 0.3f, 4f);
    private static readonly CylinderMesh Pole = new() { TopRadius = 0.036f, BottomRadius = 0.042f, Height = 1, RadialSegments = 12, Rings = 1 };
    private static readonly CylinderMesh Ring = new() { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 0.022f, RadialSegments = 12, Rings = 1 };
    private readonly SolidBatch _poles, _knots, _sweep, _rocks, _rays;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public StaffArrayPreset()
    {
        _poles = Solids(24, Pole, Bamboo, "Staves");
        _knots = Solids(24 * 6, Ring, Knot, "Knots");
        _sweep = Slashes(10, new(new("6a4a10"), new("e6b844"), new("fff6cf"), 0.2f));
        _rocks = Solids(Budget.Count(48), ElementMeshes.Rock, SolidLook.Stone, "Rocks");
        _rays = Beams(26, new("f2b236"), new("fff6d2"));
        _dust = Mist(26, new("8a7a5a"), new("ffe0a0"));
        _sparks = Dust(170);
        _light = AddLight(new("ffd98a"), 12);
        if (_light != null) _light.Position = Vector3.Up * 2.5f;
    }

    protected override float Seconds => 6.9f;

    private void Staff(Vector3 foot, Vector3 up, float length, float seed, float glow, float shown)
    {
        if (shown < 0.01f) return;
        var y = up.Normalized();
        var x = y.Cross(Mathf.Abs(y.X) > 0.9f ? Vector3.Forward : Vector3.Right).Normalized();
        var z = x.Cross(y);
        float girth = 2.1f;
        _poles.Emit(new Transform3D(new Basis(x * girth, y * length, z * girth), foot + y * length * 0.5f), new Color(seed, glow, shown, 0));
        for (int i = 0; i < 6; i++)
            _knots.Emit(new Transform3D(new Basis(x * girth, y * girth, z * girth), foot + y * (length * (0.04f + 0.184f * i))), new Color(seed + i * 0.1f, glow * 0.8f, shown, 0));
    }

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.1f), age = t < First ? -1 : (t - First) % 1, beat = age < 0 ? 0 : MathF.Exp(-6 * age);
        int wave = t < First ? -1 : Math.Min(5, (int)(t - First));
        if (wave == 5 && t - First - 5 > 0.999f) { age = -1; beat = 0; }
        for (int i = 0; i < 18; i++)
        {
            bool inner = i < 6;
            float a = inner ? i * MathF.PI / 3 : (i - 6) * MathF.PI / 6, r = inner ? 4.69f : 9.375f, late = 0.018f * i;
            // Rơi thẳng xuống cắm đất đúng lúc đợt đầu trúng; mỗi nhịp nhấc lên rồi dộng.
            float fall = Sat((t - 0.12f - late) / (First - 0.12f - late)), high = 9 * (1 - fall * fall), hop = age > 0.68f && wave < 5 ? 1.1f * MathF.Sin((age - 0.68f) / 0.32f * MathF.PI * 0.55f) * (1 - Smooth((age - 0.93f) / 0.07f)) : 0;
            var foot = Radial(a, high + hop - 0.25f, r);
            var tilt = (Vector3.Up + Radial(a, 0, 0.10f) + new Vector3(MathF.Sin(i * 5), 0, MathF.Cos(i * 7)) * 0.05f).Normalized();
            Staff(foot, tilt, inner ? 3.4f : 3.0f, i * 0.057f, 0.15f + 1.3f * beat, Smooth((t - late) / 0.2f) * env);
        }
        for (int i = 0; i < 6; i++)
        {
            // Sáu bóng gậy quét quanh người theo tay múa côn.
            float a = -t * 7.5f + i * MathF.PI / 3, r = 1.0f;
            var o = Radial(a, 0, 1);
            var along = (o + Vector3.Up * (0.15f + 0.35f * (i % 3))).Normalized();
            Staff(o * r + Vector3.Up * (0.8f + 0.35f * (i % 3)), along, 2.6f, 0.3f + i * 0.1f, 0.6f, 0.9f * env);
            SlashTrail.Emit(_sweep, Vector3.Up * (1.1f + 0.4f * (i % 3)), o.Rotated(Vector3.Up, -0.8f), new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)), 1.4f, 3.7f, 0.7f, 1, 0.12f, 0.7f * env, i * 0.2f);
        }
        if (age >= 0)
        {
            float push = 1 - MathF.Pow(1 - Sat(age / 0.45f), 3);
            for (int i = 0; i < 4; i++)
            {
                var o = Radial(i * MathF.PI / 2 + wave * 0.6f, 0, 1);
                float r = 2 + (Reach - 2) * push;
                SlashTrail.Emit(_sweep, Vector3.Up * 0.6f, o, new Vector3(-o.Z, 0, o.X), r * 0.86f, r, 0.9f, 1, Smooth((age - 0.15f) / 0.45f), 0.75f * env, i * 0.23f);
            }
            Radiate(_rays, Vector3.Up * 0.6f, Reach, 26, age / 0.55f, 0.45f, 0.75f * env, (uint)wave * 19 + 3);
            Debris(_rocks, Reach * 0.9f, Budget.Count(48), age, 3.4f, 0.16f, 0.5f, (uint)wave * 23 + 5);
            Billow(_dust, 2.5f, Reach, 26, age, 1, 2.1f, 0.34f * env, (uint)wave * 29 + 7);
        }
        var rng = new VfxStream(Seed + (uint)Math.Max(0, wave) * 7, 501);
        for (int i = 0, n = Budget.Count(170); i < n && age >= 0; i++)
        {
            // Hoa lửa vàng bắn thẳng lên từ chân mỗi cây gậy.
            int k = i % 18;
            float a = (k < 6 ? k * MathF.PI / 3 : (k - 6) * MathF.PI / 6), r = k < 6 ? 4.69f : 9.375f, up = 3 + 5 * rng.Next(), dir = rng.Next() * MathF.Tau, v = 1.6f * rng.Next();
            var p = Radial(a, 0.1f + up * age - 6 * age * age, r) + Radial(dir, 0, v * age);
            if (p.Y > 0) _sparks.Emit(p, new Vector3(0, up - 12 * age, 0), 0.026f, 0.2f, i % 3 == 0 ? new Color("fff4c4") : new Color("ffc74a"), 2.1f * (1 - Smooth(age / 0.9f)) * env);
        }
        if (_light != null) _light.LightEnergy = (0.4f + 1.8f * beat) * env;
    }
}
