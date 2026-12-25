using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Thái Cực Thần Công: hai rồng trắng đen cuộn quanh người dưới đĩa Thái Cực, mực loang theo nhịp. Trận bát quái vàng dưới chân là một bước riêng
/// (<see cref="BaguaPreset"/>), nổ ra đúng lúc thức cuối gây sát thương.
/// </summary>
public sealed class TaiChiDivinePreset : UltimatePreset
{
    private const float Reach = 4.6875f;
    private static readonly DragonLook WhiteScale = new(new("aebccb"), new("ffffff"), new("bfe0ff"), 0.4f, 0.25f);
    private static readonly DragonLook BlackScale = new(new("050608"), new("1d2027"), new("4a5560"), 0.04f, 0.35f);
    private readonly SolidBatch _white, _black, _disc, _ink;
    private readonly BillboardBatch _mist;
    private readonly OmniLight3D? _light;

    public TaiChiDivinePreset()
    {
        _white = Dragons(1, WhiteScale, 8.6f, 1.3f, 0.4f, 2.55f, 1.6f);
        _black = Dragons(1, BlackScale, 8.6f, 1.3f, 0.4f, 2.55f, 1.6f);
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _ink = Slashes(2, new(new("050507"), new("15181f"), new("8d99a8"), 1f, 0.55f));
        _mist = Mist(Budget.Count(14), new("0b0c10"), new("2a3038"));
        _light = AddLight(new("d6e6ff"), 10);
        if (_light != null) _light.Position = Vector3.Up * 3;
    }

    protected override float Seconds => 3.7f;
    protected override float Outro => 0.7f;

    /// <summary>Thời gian từ đợt trúng gần nhất; âm khi chưa có đợt nào.</summary>
    private static float Wave(float t)
    {
        float last = -1;
        void Run(float start, int waves)
        {
            for (int i = 0; i < waves; i++)
                if (t >= start + 0.125f * i) last = start + 0.125f * i;
        }
        Run(0.375f, 2); Run(0.75f, 4); Run(1.375f, 10);
        return last < 0 ? -1 : t - last;
    }

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.2f);
        float age = Wave(t);
        float beat = age < 0 ? 0 : MathF.Exp(-9 * age);
        float shown = Smooth(t / 0.4f) * env, spin = t * 2.6f;
        var up = Vector3.Up * 0.5f;
        _white.Emit(new Transform3D(Basis.Identity, up), new Color(0.1f, 1 + beat, shown, spin));
        _black.Emit(new Transform3D(Basis.Identity, up), new Color(0.5f, 1 + beat, shown, spin + MathF.PI));
        float size = 1.55f * Smooth((t - 0.1f) / 0.35f) * (1 + 0.12f * beat);
        var lean = new Basis(new Vector3(MathF.Cos(t * 1.3f), 0, MathF.Sin(t * 1.3f)), 0.16f);
        var centre = Vector3.Up * (3.9f + 0.1f * MathF.Sin(t * 3));
        if (size > 0.02f) _disc.Emit(new Transform3D((lean * new Basis(Vector3.Up, t * 5)).Scaled(new Vector3(size, size * 1.6f, size)), centre), new Color(0.3f, 0.9f + 0.6f * beat, env, 0));
        for (int i = 0; i < 2; i++)
        {
            // Hai nét mực lớn quét ngược nhau, mỗi nét nửa vòng.
            var o = Radial(t * 3.2f + i * MathF.PI, 0, 1);
            SlashTrail.Emit(_ink, Vector3.Up * (0.5f + 0.5f * i), o, new Vector3(-o.Z, 0, o.X), 2.4f, Reach * 0.9f, 0.8f, 1, 0.15f, 0.8f * env, i * 0.21f);
        }
        var rng = new VfxStream(Seed, 451);
        for (int i = 0, n = Budget.Count(14); i < n; i++)
        {
            // Mực cuộn từ tâm ra mép, mỗi nhịp đậm thêm.
            float k = (rng.Next() + t * 0.8f) % 1, s = rng.Next(), a = rng.Next() * MathF.Tau + 2.2f * k + t;
            _mist.Emit(Radial(a, 0.25f + 0.7f * s * k, 0.6f + (Reach - 1.2f) * k), 1.2f + 1.3f * k, 1, new Color(s, (0.4f + 0.3f * beat) * env * MathF.Sin(k * MathF.PI), 0.5f * k, 0));
        }
        if (_light != null) _light.LightEnergy = (1 + beat) * env;
    }
}

/// <summary>
/// Vô Thượng Thái Cực Kiếm khi vận công: bánh xe Thái Cực dựng sau lưng, ba vòng kiếm thép xanh xoè nan quạt quay ngược nhau, kiếm khí và sao sa quanh người.
/// Vòng kiếm theo bladeFlight.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class TaiChiSwordWheelPreset : UltimatePreset
{
    internal static readonly SolidLook BlueSteel = new(new("c6dcf2"), new("6d9cd0"), new("8fd0ff"), 0.65f, 0.2f, 4f);
    private readonly SolidBatch _swords, _disc, _qi;
    private readonly SparkBatch _stars;
    private readonly OmniLight3D? _light;

    public TaiChiSwordWheelPreset()
    {
        _swords = Solids(24, ElementMeshes.Sword, BlueSteel, "Swords");
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _qi = Qi(3, new(new("5f94d8"), new("b4d8f8"), new("ffffff")), 0.09f, sweep: true, name: "SwordQi");
        _stars = Dust(130);
        _light = AddLight(new("bcdcff"), 9);
        if (_light != null) _light.Position = new Vector3(-0.6f, 2.2f, 0);
    }

    protected override float Seconds => 10.6f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.5f), beat = t < 1.56f ? 0 : MathF.Exp(-9 * ((t - 1.56f) % 0.3125f));
        var hub = new Vector3(-1.1f, 2.05f + 0.06f * MathF.Sin(t * 2), 0);
        var stand = new Basis(Vector3.Back, -MathF.PI / 2);
        float size = 1.15f * Smooth(t / 0.45f) * env;
        if (size > 0.02f) _disc.Emit(new Transform3D((stand * new Basis(Vector3.Up, t * 2.2f)).Scaled(Vector3.One * size), hub), new Color(0.3f, 0.9f + 0.5f * beat, env, 0));
        for (int i = 0; i < 24; i++)
        {
            int ring = i < 10 ? 0 : 1, n = ring == 0 ? 10 : 14, k = i - (ring == 0 ? 0 : 10);
            float seen = Smooth((t - 0.2f - 0.25f * ring - 0.02f * k) / 0.35f) * env;
            if (seen < 0.01f) continue;
            float a = k * MathF.Tau / n + t * (ring == 1 ? -0.8f : 0.6f), len = 1.05f + 0.22f * ring, inner = 1.05f + 0.62f * ring + 0.3f * (1 - seen);
            var o = new Vector3(0, MathF.Sin(a), MathF.Cos(a));
            var at = hub + o * (inner + len) + Vector3.Left * (0.22f * ring);
            if (at.Y < 0.1f) continue;
            _swords.Emit(new Transform3D(new Basis(Vector3.Right.Cross(o) * len * 0.9f, -o * len, Vector3.Right * len), at), new Color(i * 0.07f, 0.45f + 0.7f * beat, seen, 0));
        }
        for (int i = 0; i < 3; i++) Arc(_qi, hub, stand, -t * 3 + i * 2.094f, 1.5f, 1.35f, 0.2f, 0.7f * env, 0.15f, i * 0.17f);
        Swirl(_stars, Budget.Count(130), 0.6f, 3.2f, 4.6f, t, 1.4f, new("ffffff"), new("9ccfff"), env, 0.02f);
        if (_light != null) _light.LightEnergy = (0.9f + 0.6f * beat) * env;
    }
}

/// <summary>Một loạt kiếm Thái Cực: chín thanh kiếm thật xếp mũi nhọn quét kín làn 11,9 m, đuôi kiếm khí xanh trắng, một ấn Thái Cực nhỏ xoay ở giữa đội hình.</summary>
public sealed class TaiChiSwordVolleyPreset : TravelPreset
{
    protected override float Fleck => 0;
    private const float HalfLane = 5.9375f;
    private readonly SolidBatch _swords, _tails, _disc;
    private readonly SparkBatch _stars;

    public TaiChiSwordVolleyPreset() : base(0.25f)
    {
        _swords = Solids(9, ElementMeshes.Sword, TaiChiSwordWheelPreset.BlueSteel, "Swords");
        _tails = Tails(9, new("5fa8f0"), new("f8fdff"));
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _stars = Dust(30);
    }

    protected override void Fly(float t, float gain)
    {
        float born = Smooth(t / 0.1f), open = Smooth(Travelled / 5);
        var rng = new VfxStream(Seed, 461);
        for (int i = 0; i < 9; i++)
        {
            float side = (i - 4) / 4f, wide = MathF.Abs(side), len = 1.9f - 0.35f * wide;
            var tip = new Vector3(0.9f - 1.9f * wide, 1.15f + 0.55f * (rng.Next() - 0.5f) + 0.05f * MathF.Sin(t * 20 + i), side * HalfLane * 0.94f * (0.25f + 0.75f * open));
            var roll = new Basis(Vector3.Right, t * 5 + i * 0.8f);
            _swords.Emit(new Transform3D(new Basis(roll * Vector3.Back * len, Vector3.Left * len, roll * Vector3.Up * len), tip), new Color(i * 0.1f, 0.9f * gain, born * gain, 0));
            Trail(_tails, tip + Vector3.Right * 0.15f, Vector3.Right, Math.Min(Travelled + 0.8f, 4.4f), 0.55f, 0.75f * gain);
        }
        var lean = new Basis(Vector3.Back, -1.1f);
        _disc.Emit(new Transform3D((lean * new Basis(Vector3.Up, t * 14)).Scaled(Vector3.One * 0.5f * born), new Vector3(-1.4f, 1.2f, 0)), new Color(0.3f, 0.9f, gain, 0));
        for (int i = 0, n = Budget.Count(30); i < n; i++)
        {
            float k = (rng.Next() + t * 1.8f) % 1, back = 6 * k;
            if (back < Travelled) _stars.Emit(new Vector3(-back, 0.5f + 1.3f * rng.Next(), (rng.Next() * 2 - 1) * HalfLane * open), Vector3.Right, 0.02f, 0.14f, i % 2 == 0 ? Colors.White : new Color("9ccfff"), 1.7f * (1 - k) * gain);
        }
    }
}
