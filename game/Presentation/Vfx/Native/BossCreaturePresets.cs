using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Đầu sói khí của bản gốc há miệng lao tới, lông sáng xanh ngọc rẽ ra và kéo dài về sau, phủ đúng làn 9,375 m.</summary>
public sealed class SpiritWolfPreset : TravelPreset
{
    private static readonly Color Teal = new("6fe0d6");
    private const float HalfLane = 4.6875f;
    private readonly SolidBatch _head, _fur;
    private readonly BillboardBatch _breath;
    private readonly SparkBatch _motes;

    public SpiritWolfPreset() : base(0.4f)
    {
        _head = Relics(3, Relic.WolfHead, Teal, 1.25f, ghost: true);
        _fur = Tails(Budget.Count(46), new("2fa8a8"), new("d6fff6"), "Fur");
        _breath = Mist(Budget.Count(12), new("7fc9c4"), new("c9fff4"));
        _motes = Dust(40);
    }

    protected override void Fly(float t, float gain)
    {
        float grow = 0.6f + 0.4f * Smooth(t / 0.16f), snap = MathF.Sin(t * 22) * 0.05f, size = 4.3f * grow;
        var at = new Vector3(-1.2f, 1.9f * grow, 0);
        for (int i = 0; i < 3; i++)
        {
            if (i > 0 && Travelled < i * 0.8f) break;
            _head.Emit(new Transform3D(new Basis(Vector3.Back, snap - 0.08f).Scaled(Vector3.One * (size * (1 + 0.08f * i))), at + Vector3.Left * (0.75f * i)), new Color(i * 0.3f, (1 - 0.38f * i) * gain * (i == 0 ? 1 : 0.6f), 1 - 0.3f * i, 0));
        }
        var rng = new VfxStream(Seed, 33);
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            // Lông mọc quanh bờm, rẽ ra hai bên càng về sau càng xa để chạm mép làn.
            float a = (i + rng.Next()) * MathF.Tau / n, pulse = 0.75f + 0.25f * MathF.Sin(t * 13 + i), spread = 0.10f + 0.34f * MathF.Abs(MathF.Cos(a)) * rng.Next();
            var side = new Vector3(0, MathF.Sin(a), MathF.Cos(a));
            var root = at + new Vector3(-1.5f, 0, 0) * grow + side * (1.45f * grow);
            var back = (Vector3.Left + side * spread).Normalized();
            float len = Math.Min(2.2f + 3.6f * rng.Next(), 1.8f + Travelled) * pulse;
            var tip = root + back * len;
            tip.Y = Math.Max(0.15f, tip.Y); tip.Z = Math.Clamp(tip.Z, -HalfLane, HalfLane);
            var d = root - tip;
            Trail(_fur, root + d.Normalized() * 0.3f, d, d.Length() + 0.3f, 0.34f + 0.2f * rng.Next(), 0.5f * gain);
        }
        for (int i = 0, n = Budget.Count(12); i < n; i++)
        {
            float k = (rng.Next() + t * 1.4f) % 1, z = (rng.Next() - 0.5f) * 2, back = 1 + 4 * k;
            if (back < Travelled + 2) _breath.Emit(new Vector3(-back, 0.7f + rng.Next(), z * (1.2f + 2.4f * k)), 1.5f + 1.2f * k, 1, new Color(i * 0.13f, 0.24f * gain * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(40); i < n; i++)
        {
            float k = (rng.Next() + t * 1.8f) % 1, z = (rng.Next() - 0.5f) * 2 * HalfLane;
            _motes.Emit(new Vector3(-5 * k, 0.2f + 2.6f * rng.Next(), z * (0.3f + 0.7f * k)), Vector3.Right, 0.018f, 0.24f, Teal, 1.3f * (1 - k) * gain);
        }
    }
}

/// <summary>
/// Hoả long của bản gốc lao sát mặt đất qua một cụm lửa phụt lên. Mỗi đợt của chiêu một con rồng bay hết đoạn của đợt đó, nên các đợt nối thành đường rồng.
/// Cột lửa theo infernoPlume.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class FireDragonPreset : GuPreset
{
    private const float Reach = 3.125f;
    private readonly SolidBatch _dragon, _plume, _cracks;
    private readonly BillboardBatch _flames, _smoke;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public FireDragonPreset()
    {
        _dragon = Relics(2, Relic.Dragon, new("ffb040"), 0.55f, 0.75f, 0.1f, wash: new Color(1, 0.36f, 0.05f, 0.95f));
        _plume = Shaded(3, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "Plume", 1);
        _cracks = Shaded(1, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("ff6a14"));
        _flames = Boards(Budget.Count(26), ElementShaders.Flame, "Flames", 1);
        _smoke = Mist(12, new("b8480c"), new("ffd070"));
        _sparks = Dust(34);
        _light = AddLight(NativePalette.Fire.Light, 7);
    }

    public override float Life => 1.05f;

    protected override void Draw(float t)
    {
        float fade = 1 - Smooth((t - 0.6f) / 0.45f), burst = Smooth(t / 0.12f) * (1 - Smooth((t - 0.35f) / 0.6f));
        float run = Sat(t / 0.75f), x = Mathf.Lerp(-3.4f, 3.2f, run), seen = Smooth(t / 0.1f) * (1 - Smooth((t - 0.62f) / 0.2f));
        float pitch = 0.22f * MathF.Cos(run * MathF.PI);
        var pose = new Basis(Vector3.Back, pitch) * new Basis(Vector3.Right, MathF.Sin(t * 9) * 0.15f);
        if (seen > 0.01f)
            for (int i = 0; i < 2; i++)
                _dragon.Emit(new Transform3D(pose.Scaled(Vector3.One * (6.2f - 0.5f * i)), new Vector3(x - 0.5f * i, 1.1f + 0.75f * MathF.Sin(run * MathF.PI), 0)), new Color(0.2f + i * 0.4f, 1.1f * seen, i == 0 ? seen : 0.5f * seen, 0));
        for (int i = 0; i < 3; i++)
        {
            float r = (1.1f + 0.62f * i) * (0.6f + 0.4f * burst);
            _plume.Emit(new Transform3D(Basis.FromScale(new Vector3(r, (3.6f - 0.8f * i) * burst, r)), Vector3.Zero), new Color(i * 0.31f + Seed % 9 * 0.1f, burst, t, (i % 2 == 0 ? 1 : -1) * 2.4f));
        }
        _cracks.Emit(new Transform3D(new Basis(Vector3.Up, Seed % 7).Scaled(Vector3.One * (Reach * 0.9f / 3.125f)), Vector3.Zero), new Color(Seed % 5, fade, Sat(t / 0.2f) * 0.36f, 0));
        var rng = new VfxStream(Seed, 27);
        for (int i = 0, n = Budget.Count(26); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = Reach * 0.9f * MathF.Sqrt(rng.Next()), s = rng.Next(), lit = Smooth((t - 0.09f * r) / 0.1f) * fade;
            _flames.Emit(new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r), (1.7f + s) * lit, (3.6f - 0.5f * r) * (0.6f + 0.5f * s) * lit, new Color(s, 0.75f * lit, 0.6f, 0));
        }
        for (int i = 0; i < 12; i++)
            _smoke.Emit(Radial(i * 2.4f, 0.8f + 1.8f * t * (1 + 0.1f * i), Reach * 0.62f * MathF.Sqrt(i / 12f)), 1.9f + 1.5f * t, 1, new Color(i * 0.2f, 0.62f * burst, 0.7f * Sat(t), 0));
        for (int i = 0, n = Budget.Count(34); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = 1 + 2.6f * rng.Next(), up = 2 + 4 * rng.Next();
            _sparks.Emit(new Vector3(MathF.Cos(a) * v * t, 0.3f + up * t - 2.6f * t * t, MathF.Sin(a) * v * t), new Vector3(MathF.Cos(a) * v, up - 5.2f * t, MathF.Sin(a) * v), 0.02f, 0.12f, new Color("ffa840"), 2 * fade);
        }
        if (_light != null) { _light.Position = new Vector3(x * 0.5f, 1.5f, 0); _light.LightEnergy = 2 * burst; }
    }
}

/// <summary>Đàn dơi đen bay trong luồng khí nanh vàng xanh, sau lưng tỏa khói độc.</summary>
public sealed class BatSwarmPreset : TravelPreset
{
    private const float HalfLane = 3.125f;
    private readonly int _count;
    private readonly SolidBatch _bats, _fangs, _streams;
    private readonly BillboardBatch _smoke, _aura;
    private readonly SparkBatch _motes;

    public BatSwarmPreset() : base(0.5f)
    {
        _count = Math.Max(14, Budget.Count(28));
        _bats = Insects(_count, GuMeshes.Bat, new GuLook(new("040305"), new("0a060a"), new("202a10"), new("050406"), 0.55f, 17f), "Bats");
        _fangs = Qi(9, new(new("3f8a10"), new("9fe01c"), new("eaff7a")), 0.75f, name: "Fangs");
        _streams = Tails(8, new("7fbf1c"), new("f2ffb0"), "Streams");
        _aura = Flames(Budget.Count(22), new("f4ff9a"), new("a6e020"), new("2a8a20"), 1.5f);
        _smoke = Mist(Budget.Count(18), new("2f8f3a"), new("a4e04a"));
        _motes = Dust(30);
    }

    protected override void Fly(float t, float gain)
    {
        float grow = 0.5f + 0.5f * Smooth(t / 0.4f);
        var rng = new VfxStream(Seed, 51);
        for (int i = 0; i < _count; i++)
        {
            // Hình nêm: con đầu đàn ở mũi, hai cánh đàn choãi ra sát mép làn.
            float u = i / (_count - 1f), side = i % 2 == 0 ? 1 : -1, a = rng.Next() * 6.28f, w = 0.5f + rng.Next();
            var p = new Vector3(0.4f - 2.6f * u - 0.5f * rng.Next(), 1.1f + 1.1f * rng.Next(), side * u * HalfLane * 0.88f);
            p += new Vector3(0.18f * MathF.Sin(t * 5 * w + a), 0.28f * MathF.Sin(t * 7 * w + a), 0.22f * MathF.Cos(t * 6 * w + a));
            p.Z *= grow;
            var ahead = new Vector3(1, 0.25f * MathF.Cos(t * 7 * w + a), 0.3f * MathF.Sin(t * 6 * w + a));
            _bats.Emit(Pose(p, ahead, Vector3.Up, (0.6f + 0.25f * rng.Next()) * gain), new Color(rng.Next(), 0, 0, 1));
        }
        for (int i = 0; i < 9; i++)
        {
            float u = i / 8f - 0.5f, lift = 0.35f + 1.5f * (0.5f - MathF.Abs(u));
            // Nanh khí: cung nhọn chúc xuống, xếp dọc mặt trước của đàn.
            var tilt = new Basis(Vector3.Up, -u * 1.1f) * new Basis(Vector3.Right, MathF.PI / 2 + 0.25f * MathF.Sin(t * 6 + i));
            Arc(_fangs, new Vector3(-0.9f - 2 * MathF.Abs(u), lift, u * 2 * HalfLane * 0.9f * grow), tilt, 0.5f, 1.9f, 1.25f, 0.1f, 0.55f * gain, 0.3f + 0.08f * MathF.Sin(t * 9 + i * 2), i * 0.13f);
        }
        for (int i = 0, n = Budget.Count(22); i < n; i++)
        {
            float u = rng.Next() * 2 - 1, k = rng.Next(), s = rng.Next();
            _aura.Emit(new Vector3(-0.4f - 1.6f * MathF.Abs(u) - 1.2f * k, 0, u * HalfLane * 0.9f * grow), (2 + s) * gain, (3f - 0.9f * MathF.Abs(u)) * (0.7f + 0.5f * s) * gain, new Color(s, 0.5f * gain, 0.5f, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float z = (i / 7f - 0.5f) * 1.75f * HalfLane * grow;
            Trail(_streams, new Vector3(-0.2f - 0.55f * MathF.Abs(z), 0.6f + 0.35f * (i % 3), z), new Vector3(1, 0.05f, 0), Math.Min(Travelled + 0.5f, 3 + i % 3), 0.55f, 0.42f * gain);
        }
        for (int i = 0, n = Budget.Count(18); i < n; i++)
        {
            float k = (rng.Next() + t * 0.8f) % 1, z = (rng.Next() - 0.5f) * 1.7f * HalfLane * grow, back = 0.6f + 3.6f * k;
            if (back < Travelled + 1.6f) _smoke.Emit(new Vector3(-back, 0.6f + 1.3f * k, z), 1.3f + 1.5f * k, 1, new Color(i * 0.17f, 0.4f * gain * (1 - k) * Smooth(k * 6), k, 0));
        }
        for (int i = 0, n = Budget.Count(30); i < n; i++)
        {
            float k = (rng.Next() + t * 1.3f) % 1;
            _motes.Emit(new Vector3(-4 * k, 0.4f + 1.8f * rng.Next(), (rng.Next() - 0.5f) * 2 * HalfLane), Vector3.Right, 0.018f, 0.13f, new Color("c9f04a"), 1.3f * (1 - k) * gain);
        }
    }
}

/// <summary>Bướm vàng hồng vỗ cánh bay lên từ một thảm phấn hồng, sao li ti rơi theo cánh.</summary>
public sealed class GoldenButterflyPreset : GuPreset
{
    private readonly bool _small;
    private readonly SolidBatch _wings, _petals;
    private readonly BillboardBatch _powder;
    private readonly SparkBatch _stars;

    public GoldenButterflyPreset(bool small)
    {
        _small = small;
        _wings = Insects(small ? 2 : 4, GuMeshes.Butterfly, new GuLook(new("a8701c"), new("f0644a"), new("ffd27a"), new("ffcf52"), 0.6f, 9f), "Butterfly");
        _petals = Plumes(Budget.Count(14), SongMeshes.Petal, PlumeLook.Peach, "Petals");
        _powder = Mist(small ? 3 : 7, new("d88ab8"), new("ffd0e4"));
        _stars = Dust(46);
    }

    public override float Life => 1.25f;

    protected override void Draw(float t)
    {
        float born = Smooth(t / 0.14f), fade = 1 - Smooth((t - 0.75f) / 0.5f), reach = _small ? 1.2f : 3.28f;
        var rng = new VfxStream(Seed, 61);
        // Con lớn dựng cánh hướng về phía trên như bản gốc; các con nhỏ lượn quanh cho phủ vùng.
        float heading = rng.Next() * MathF.Tau, rise = 0.7f + 1.7f * (1 - MathF.Exp(-1.7f * t));
        var (skyward, toward) = View();
        var across = skyward.Cross(toward);
        // Lưng bướm quay về người xem nên luôn thấy đủ đôi cánh như bản gốc; mỗi con chỉ nghiêng nhẹ.
        void Fly(Vector3 at, float lean, float size, float seed) => _wings.Emit(
            Pose(at, skyward + across * lean, toward + skyward * 0.25f, size * born * (0.35f + 0.65f * fade)), new Color(seed, 0.55f * fade, 0, 1));
        // Chiêu thả liền sáu lượt vào cùng một vùng nên mỗi lượt đậu một chỗ, không chồng lên nhau.
        float aside = _small ? 0 : reach * 0.62f * MathF.Sqrt(rng.Next());
        Fly(Radial(heading, rise, aside), 0.12f * MathF.Sin(t * 5), _small ? 1.7f : 1.6f + 0.6f * rng.Next(), 0.2f);
        for (int i = 1; i < (_small ? 2 : 3); i++)
        {
            float a = heading + i * MathF.Tau / 3 + t * 2.2f, r = reach * (0.35f + 0.4f * Smooth(t));
            Fly(new Vector3(MathF.Cos(a) * r, 0.6f + rise * 0.6f + 0.2f * i, MathF.Sin(a) * r), 0.6f * MathF.Cos(a), 0.95f, 0.3f * i);
        }
        for (int i = 0, n = Budget.Count(14); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = reach * MathF.Sqrt(rng.Next()), s = rng.Next(), up = 0.1f + (0.6f + 1.6f * s) * t;
            _petals.Emit(Tumble(new Vector3(MathF.Cos(a + t) * r, up, MathF.Sin(a + t) * r), 0.26f * born, s, t), new Color(s, 0.9f * fade, 0.2f, 0));
        }
        for (int i = 0, n = _small ? 3 : 7; i < n; i++)
        {
            float a = i * 2.4f + heading, r = reach * (0.2f + 0.5f * i / n);
            _powder.Emit(new Vector3(MathF.Cos(a) * r, 0.35f, MathF.Sin(a) * r), 1.3f + reach * 0.3f, 1, new Color(i * 0.2f, 0.26f * born * fade, Sat(t), 0));
        }
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = reach * rng.Next(), s = rng.Next(), blink = 0.4f + 0.6f * MathF.Sin(t * (11 + 9 * s) + i);
            var p = i % 2 == 0 ? new Vector3(MathF.Cos(a) * 0.7f, rise + 0.5f - (0.5f + s) * t, MathF.Sin(a) * 0.7f) : new Vector3(MathF.Cos(a) * r, 0.1f + 1.6f * s * t, MathF.Sin(a) * r);
            _stars.Emit(p, Vector3.Up, 0.03f, 0.05f, i % 3 == 0 ? new Color("ffe6a0") : new Color("ffb4d8"), 1.6f * fade * blink * born);
        }
    }
}
