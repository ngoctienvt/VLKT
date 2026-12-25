using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Phần dùng chung của phượng hoàng: model gốc DGC_phuonghoang5 còn xương cánh, và màu lông rơi.</summary>
internal static class PhoenixKit
{
    internal const string Model = "DGC_phuonghoang5";
    internal static readonly int[] Body = { 0, 1, 2, 3, 4 };
    internal static readonly PuppetLook Fire = new(new("ff9a2c"), 1.1f, 0.55f, 0.15f);
    internal static readonly PuppetLook Azure = new(new("6ed8ff"), 1.05f, 0.5f, 0.15f, new Color(0.34f, 0.80f, 1f, 0.85f));
    internal static readonly PlumeLook FireDown = new(new("ff9a2a"), new("ffc552"), new("fff0a8"), new("fff6d2"), 0.8f);
    internal static readonly PlumeLook AzureDown = new(new("4fb8e6"), new("8fdcf4"), new("e4fbff"), new("ffffff"), 0.8f);
}

/// <summary>
/// Tụ hoả hoá tên trong hai giây trước khi bắn: lửa và lông vàng hút về cung, bóng phượng hiện dần sau lưng rồi xoè cánh.
/// Cách hút hạt theo combat/archery.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class PhoenixDrawPreset : UltimatePreset
{
    private readonly RelicPuppet _bird;
    private readonly SolidBatch _feathers, _streams, _arcs;
    private readonly BillboardBatch _fire, _heat;
    private readonly SparkBatch _embers;
    private readonly OmniLight3D? _light;

    public PhoenixDrawPreset()
    {
        _bird = Puppet(PhoenixKit.Model, PhoenixKit.Body, PhoenixKit.Fire with { Ghost = true, Lift = 1.5f, Wash = new Color(1f, 0.55f, 0.14f, 0.9f) }, "Spell");
        _feathers = Plumes(Budget.Count(12), SongMeshes.Feather, PhoenixKit.FireDown, "Feathers");
        _streams = Beams(Budget.Count(7), new("ff7a1e"), new("fff0b4"), "Streams");
        _arcs = Qi(2, new(new("e0520c"), new("ffac4a"), new("fff3c0")), 0.16f, sweep: true, name: "Heat");
        _fire = Fire(Budget.Count(5), new("fff4c4"), new("ff9222"), new("a82206"), 1.6f);
        _heat = Mist(8, new("8a3a14"), new("ffc46a"));
        _embers = Dust(110);
        _light = AddLight(new("ffae50"), 8);
        if (_light != null) _light.Position = Vector3.Up * 1.7f;
    }

    protected override float Seconds => 2.45f;
    protected override float Outro => 0.4f;

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.3f), k = Sat(t / 2f), full = Smooth((k - 0.25f) / 0.75f), leap = Smooth((t - 1.85f) / 0.4f);
        var bow = new Vector3(0.75f, 1.45f, 0);
        // Bóng phượng lớn dần sau lưng, lúc buông dây thì lao về trước và nhập vào mũi tên.
        _bird.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * (0.35f + 0.8f * full)), new Vector3(-1.3f + 2.6f * leap, 1.1f + 1.4f * full - 1.6f * leap, 0));
        _bird.Pose(0.3f + t * 1.1f, 0.75f * full * (1 - leap) * env, 1, t);
        var rng = new VfxStream(Seed, 341);
        for (int i = 0, n = Budget.Count(7); i < n; i++)
        {
            float u = (rng.Next() + t * (0.8f + 0.5f * k)) % 1, a = rng.Next() * MathF.Tau, lift = rng.Next(), r = (1 - u) * (2.2f + 1.6f * lift);
            var from = bow + Radial(a + 1.6f * u, (lift - 0.35f) * 2.4f * (1 - u), r);
            var toward = bow - from + Radial(a + 1.6f * u + 1.57f, 0, 0.9f * r);
            Ray(_streams, from, toward, 0.6f + 0.9f * (1 - u), 0.28f, 0.75f * env * MathF.Sin(u * MathF.PI));
        }
        for (int i = 0, n = Budget.Count(12); i < n; i++)
        {
            float u = (rng.Next() + t * 0.55f) % 1, a = rng.Next() * MathF.Tau + u * 3, s = rng.Next(), r = 0.4f + (1 - u) * (1.6f + 1.4f * s);
            _feathers.Emit(Pose(Radial(a, 0.2f + 2.8f * s * (0.4f + 0.6f * u) + 0.6f * u, r) + bow with { Y = 0 } * u, Radial(a + 1.9f, 0.3f, 1), Vector3.Up, 0.42f + 0.25f * s), new Color(s, env * MathF.Sin(u * MathF.PI), 0.7f, 0));
        }
        for (int i = 0; i < 2; i++)
            Arc(_arcs, Vector3.Up * (0.15f + 0.9f * i), new Basis(new Vector3(MathF.Cos(i * 1.3f), 0, MathF.Sin(i * 1.3f)), 0.2f), t * (6 + 4 * k) + i * 1.05f, 2.4f, 1.9f - 0.8f * k + 0.1f * i, 0.25f, 0.6f * env, 0.25f, i * 0.2f);
        _fire.Emit(bow + Vector3.Down * 0.45f, 1.1f * k * env, 1.5f * k * env, new Color(0.4f, 1.1f * (1 - leap), k, 0));
        Billow(_heat, 0.5f, 2.6f, 8, t, 1.6f, 1.2f, 0.3f, 9);
        Swirl(_embers, Budget.Count(110), 0.4f, 2.4f, 3.4f, t, 2.8f, new("fff0b0"), new("ff9a38"), env);
        if (_light != null) _light.LightEnergy = (0.5f + 1.5f * k) * env;
    }
}

/// <summary>
/// Kim Dực Phượng Hoàng: chim lửa sải cánh gần kín làn 10,9 m lướt trên mặt đất, cánh vỗ theo xương, đuôi lửa dài, lông vàng rụng và đất cháy sém phía sau.
/// Lửa cánh theo effects/classic/wings.js, vệt đất theo combat/furrows.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class KingPhoenixPreset : TravelPreset
{
    protected override float Fleck => 0;
    private const float HalfLane = 5.46875f, Size = 1.45f;
    private readonly RelicPuppet _bird;
    private readonly SolidBatch _feathers, _streams, _rush, _scorch;
    private readonly BillboardBatch _fire, _smoke;
    private readonly SparkBatch _embers;
    private readonly OmniLight3D? _light;

    public KingPhoenixPreset() : base(0.9f)
    {
        _bird = new RelicPuppet(Root, PhoenixKit.Model, PhoenixKit.Body, PhoenixKit.Fire, clip: "Stand");
        _feathers = Plumes(Budget.Count(46), SongMeshes.Feather, PhoenixKit.FireDown, "Feathers");
        _streams = Tails(26, new("ff7618"), new("fff2b8"), "Streams");
        _rush = Qi(8, new(new("ff6a14"), new("ffab45"), new("fff6cc")), 0.42f, name: "Rush");
        _scorch = Shaded(8, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Scorch", 0);
        _scorch.Material.SetShaderParameter("heat", new Color("ff8a26"));
        _fire = Flames(Budget.Count(80), new("fff5cc"), new("ff8d1c"), new("b02406"), 1.9f);
        _smoke = Mist(16, new("5a3322"), new("ffb25a"));
        _embers = Dust(140);
        _light = AddLight(new("ffa845"), 12);
        if (_light != null) _light.Position = Vector3.Up * 2.4f;
    }

    protected override void Fly(float t, float gain)
    {
        float grow = 0.55f + 0.45f * Smooth(t / 0.25f), y = 0.9f + 0.18f * MathF.Sin(t * 7), done = Since < 0 ? 1 : 1 - Smooth(Since / 0.55f), climb = Since < 0 ? 0 : Since * 3;
        _bird.Node.Transform = new Transform3D(new Basis(Vector3.Back, -0.06f + 0.5f * climb / 3).Scaled(Vector3.One * (Size * grow)), new Vector3(-0.8f + climb, y + climb, 0));
        _bird.Pose(t * 2.1f, 1.3f, Math.Min(Smooth(t / 0.12f), done), t);
        var rng = new VfxStream(Seed, 351);
        // Lửa liếm dọc mép sau hai cánh và kéo thành đuôi ở giữa.
        for (int i = 0, n = Budget.Count(80); i < n; i++)
        {
            bool tail = i % 3 == 0;
            float k = (rng.Next() + t * 1.9f) % 1, s = rng.Next(), side = rng.Next() * 2 - 1;
            var root = tail ? new Vector3(-2.4f - 5.5f * k, y + 0.5f, side * 0.7f) : new Vector3(-0.4f - 1.9f * MathF.Abs(side) - 2.2f * k, y + 0.7f + 0.9f * MathF.Abs(side) * (0.6f + 0.4f * MathF.Sin(t * 13)), side * HalfLane * 0.94f * grow);
            if (-root.X > Travelled + 2.5f) continue;
            float w = (tail ? 1.5f : 1.05f) * (0.6f + 0.7f * s) * (1 - 0.6f * k);
            _fire.Emit(root, w * gain, w * (1.4f + s) * gain, new Color(s, 0.7f * gain * (1 - 0.5f * k), 0.8f, 0));
        }
        for (int i = 0; i < 26; i++)
        {
            float side = (i + 0.5f) / 26 * 2 - 1, wide = MathF.Abs(side);
            Trail(_streams, new Vector3(-0.2f - 1.5f * wide, y + 0.55f + 0.8f * wide, side * HalfLane * grow), new Vector3(1, -0.02f, 0.05f * side), Math.Min(Travelled + 0.6f, 3.2f + 3.5f * ((i * 7) % 5) / 5f), 0.4f, 0.55f * gain);
        }
        for (int i = 0; i < 8; i++)
        {
            float u = i / 7f * 2 - 1;
            Arc(_rush, new Vector3(-3.1f, y + 0.5f, 0), new Basis(Vector3.Right, u * 1.1f), 0, 1.7f, 4.6f + 0.35f * (i % 2), 0.2f, 0.26f * gain, 0.35f + 0.1f * MathF.Sin(t * 12 + i), i * 0.14f);
        }
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            float k = (rng.Next() + t * 0.8f) % 1, s = rng.Next(), side = rng.Next() * 2 - 1, back = 1.5f + k * Speed * 0.42f;
            if (back > Travelled + 1.5f) continue;
            _feathers.Emit(Tumble(new Vector3(-back, (y + 1.6f * s) * (1 - k) + 0.1f, side * HalfLane * (0.5f + 0.5f * s) + 0.4f * MathF.Sin(k * 9 + i)), 0.45f + 0.4f * s, s, t, 2.2f), new Color(s, gain * Smooth((1 - k) * 4), 0.7f, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float mark = (MathF.Floor(Travelled / 2.6f) - i) * 2.6f;
            if (mark < 0) break;
            _scorch.Emit(new Transform3D(new Basis(Vector3.Up, mark * 2.1f).Scaled(new Vector3(0.75f, 1, 1.35f)), new Vector3(mark - Travelled, 0, 0)), new Color(mark, gain * (1 - i / 8f), 0.36f * Sat((Travelled - mark) / 2), 0));
        }
        for (int i = 0; i < 16; i++)
        {
            float k = (rng.Next() + t) % 1, back = 2.5f + 7 * k;
            if (back < Travelled + 1) _smoke.Emit(new Vector3(-back, 0.5f + 1.2f * k, (rng.Next() - 0.5f) * 1.5f * HalfLane), 1.8f + 1.8f * k, 1, new Color(i * 0.21f, 0.34f * gain * (1 - k) * Smooth(k * 6), k, 0));
        }
        for (int i = 0, n = Budget.Count(140); i < n; i++)
        {
            float k = (rng.Next() + t * 1.6f) % 1, side = rng.Next() * 2 - 1, back = k * 9;
            if (back < Travelled + 1) _embers.Emit(new Vector3(0.4f - back, 0.2f + 3.2f * rng.Next(), side * HalfLane * (0.4f + 0.6f * MathF.Sqrt(k))), new Vector3(1, 0.1f, 0), 0.024f, 0.16f, i % 4 == 0 ? new Color("fff3c4") : new Color("ffa03c"), 2 * (1 - k) * gain);
        }
        if (_light != null) _light.LightEnergy = 2.2f * gain;
    }
}

/// <summary>
/// Loan Phụng Cửu Thiên: chim phụng lửa và chim loan xanh lượn quanh người múa ở hai phía đối nhau, cánh nghiêng theo vòng bay; vài chiếc lông rụng theo sau, dải khí
/// vàng lượn tới mép vùng 9,375 m.
/// </summary>
public sealed class PhoenixDancePreset : UltimatePreset
{
    private const float Reach = 9.375f;
    private readonly RelicPuppet _fire, _azure;
    private readonly SolidBatch _red, _blue, _ribbons;
    private readonly OmniLight3D? _light;

    public PhoenixDancePreset()
    {
        _fire = Puppet(PhoenixKit.Model, PhoenixKit.Body, PhoenixKit.Fire, "Stand");
        _azure = Puppet(PhoenixKit.Model, PhoenixKit.Body, PhoenixKit.Azure, "Stand", 0.5f);
        _red = Plumes(Budget.Count(7), SongMeshes.Feather, PhoenixKit.FireDown, "FireFeathers");
        _blue = Plumes(Budget.Count(7), SongMeshes.Feather, PhoenixKit.AzureDown, "AzureFeathers");
        _ribbons = Qi(5, new(new("ff9a3c"), new("ffd98a"), new("fffbe8")), 0.085f, sweep: true, name: "Ribbons");
        _light = AddLight(new("ffd490"), 11);
        if (_light != null) _light.Position = Vector3.Up * 2.6f;
    }

    protected override float Seconds => 9.7f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.4f), shown = Smooth(t / 0.7f) * env, beat = t % 1, wave = t >= 1 ? beat : -1;
        Bird(_fire, t, 0, shown, env);
        Bird(_azure, t, MathF.PI, shown, env);
        var rng = new VfxStream(Seed, 361);
        for (int i = 0, n = Budget.Count(7); i < n; i++)
        {
            // Lông rụng theo sau từng con, rơi xoay chậm xuống đất.
            float k = (rng.Next() + t * 0.42f) % 1, s = rng.Next(), a = t * 1.35f - k * 2.1f, r = 5.6f + 1.8f * (rng.Next() - 0.5f), y = (2.9f + s) * (1 - k) + 0.1f;
            var c = new Color(s, env * Smooth((1 - k) * 4) * Smooth(k * 8), 0.5f, 0);
            _red.Emit(Tumble(Radial(-a, y, r), 0.7f + 0.4f * s, s, t, 1.8f), c);
            _blue.Emit(Tumble(Radial(-a + MathF.PI, y, r), 0.7f + 0.4f * s, s, t, 1.8f), c);
        }
        for (int i = 0; i < 5; i++)
        {
            float s = i / 5f, k = (t * 0.32f + s) % 1;
            var tilt = new Basis(new Vector3(MathF.Cos(i * 1.7f), 0, MathF.Sin(i * 1.7f)), 0.10f + 0.12f * (i % 3));
            float r = i < 2 ? 1.2f + 0.5f * i : 4.5f + (Reach - 4.7f) * ((i - 2) / 2f);
            Arc(_ribbons, Vector3.Up * (i < 2 ? 0.2f + 3.2f * k : 0.25f + 0.5f * (i % 3)), tilt, t * (i < 2 ? 5 : 2.6f) + i * 2.1f, i < 2 ? 2.8f : 1.5f, r, 0.25f, 0.65f * env * (i < 2 ? MathF.Sin(k * MathF.PI) : 0.8f), 0.22f, s);
        }
        if (_light != null) _light.LightEnergy = (1.2f + 0.7f * (wave < 0 ? 0 : MathF.Exp(-4 * wave))) * env;
    }

    private static void Bird(RelicPuppet bird, float t, float phase, float shown, float env)
    {
        // Vòng bay thuận chiều kim đồng hồ nhìn từ trên; cánh trong hạ thấp như chim thật khi lượn.
        float a = t * 1.35f + phase, y = 2.5f + 0.55f * MathF.Sin(t * 1.9f + phase) + 1.6f * (1 - shown);
        var at = new Vector3(MathF.Cos(a), 0, -MathF.Sin(a)) * (5.6f * (0.35f + 0.65f * shown)) + Vector3.Up * y;
        var basis = new Basis(Vector3.Up, a + MathF.PI / 2) * new Basis(Vector3.Right, -0.42f) * new Basis(Vector3.Back, 0.10f * MathF.Cos(t * 1.9f + phase));
        bird.Node.Transform = new Transform3D(basis.Scaled(Vector3.One * 0.92f), at);
        bird.Pose(t * 1.7f + phase, 1.1f * env, shown, t);
    }
}
