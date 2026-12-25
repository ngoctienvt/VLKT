using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Khởi thế Giáng Long: hai rồng vàng và lam cuộn quanh người, đất nứt, đá nhấc khỏi mặt đất, tay tụ kình suốt lúc xuất chưởng.</summary>
public sealed class DragonGatherPreset : UltimatePreset
{
    private readonly SolidBatch _gold, _azure, _wind, _rocks;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public DragonGatherPreset()
    {
        _gold = Dragons(1, DragonLook.Gold, 8.2f, 1.25f, 0.35f, 1.75f, 2.4f);
        _azure = Dragons(1, DragonLook.Azure, 8.2f, 1.25f, 0.35f, 2.05f, 2.0f);
        _wind = Qi(8, new(new("6b3a08"), new("f0b040"), new("fff4c8")), 0.34f, sweep: true, name: "Wind");
        _rocks = Solids(Budget.Count(9), ElementMeshes.Rock, SolidLook.Stone, "Stones");
        _dust = Mist(14, new("7a6a55"), new("ffcf7a"));
        _sparks = Dust(90);
        _light = AddLight(new("ffc56a"), 8);
        if (_light != null) _light.Position = Vector3.Up * 1.6f;
    }

    protected override float Seconds => 3.7f;

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.3f), shown = Smooth(t / 0.55f) * env;
        _gold.Emit(Transform3D.Identity, new Color(0.1f, 0.55f, shown, t * 2.4f));
        _azure.Emit(Transform3D.Identity, new Color(0.6f, 0.55f, shown, t * 2.4f + MathF.PI));
        // Mỗi chưởng một nhịp gió táp ra quanh người.
        for (int i = 0; i < 2; i++)
        {
            float k = (t * 0.9f + i / 2f) % 1;
            Arc(_wind, Vector3.Up * (0.25f + 1.7f * k), new Basis(new Vector3(MathF.Cos(i), 0, MathF.Sin(i)), 0.16f), t * 7 + i * 2.4f, 2.2f, 1.2f + 1.9f * k, 0.3f, env * 0.6f * MathF.Sin(k * MathF.PI), 0.3f * k, i * 0.13f);
        }
        var rng = new VfxStream(Seed, 301);
        for (int i = 0, n = Budget.Count(9); i < n; i++)
        {
            // Đá nhấc lên lơ lửng rồi rơi lúc dứt chiêu.
            float a = rng.Next() * MathF.Tau, r = 0.9f + 2.2f * rng.Next(), s = rng.Next(), lift = Smooth((t - 0.5f * s) / 0.9f) * (0.4f + 1.5f * s) * env;
            _rocks.Emit(Tumble(Radial(a + 0.3f * t, lift + 0.08f * MathF.Sin(t * 5 + i), r), 0.07f + 0.17f * rng.Next(), s, t, 1.6f), new Color(s, 0.25f * env, 1, 0));
        }
        Billow(_dust, 0.6f, 3.4f, 14, t, 1.5f, 1.5f, 0.5f, 1);
        Swirl(_sparks, Budget.Count(90), 0.5f, 2.6f, 3.2f, t, 2.6f, new("ffd76a"), new("8fd8ff"), env);
        if (_light != null) _light.LightEnergy = 1.5f * env;
    }
}

/// <summary>
/// Một đạo long chưởng: con rồng vàng hoặc lam lượn sát đất lao thẳng, chưởng phong nén thành vòm trước đầu, gió xé hai bên mép làn và bụi cuốn sau đuôi.
/// Bản lớn là chưởng cuối: hỏa long cày nứt mặt đất. Lửa theo volumePlume.js, bụi theo combat/furrows.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class DragonPalmPreset : TravelPreset
{
    protected override float Fleck => 0;
    private readonly bool _great;
    private readonly float _half, _long;
    private readonly SolidBatch _dragon, _press, _wind, _rocks;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;
    private readonly Color _spark;

    public DragonPalmPreset(bool great) : base(great ? 0.8f : 0.4f)
    {
        _great = great;
        bool azure = !great && Seed % 3 == 0;
        _half = great ? 6.25f : 4.6875f;
        _long = great ? 13.5f : 7.2f;
        _spark = azure ? new("9be4ff") : new("ffc65a");
        _dragon = DragonBody.Batch(Root, 1, great ? DragonLook.Flame : azure ? DragonLook.Azure : DragonLook.Gold, _long, great ? 1.7f : 1.5f, great ? 1.0f : 0.6f);
        Track(_dragon);
        var qi = azure ? new QiLook(new("1b4f86"), new("7cc6ee"), new("f2fcff")) : new QiLook(new("ff8424"), new("ffc060"), new("fff6d0"));
        _press = Qi(3, qi, 0.5f, name: "Pressure");
        _wind = Tails(2, qi.Mid, qi.High, "Wind");
        _rocks = Solids(Budget.Count(great ? 14 : 4), ElementMeshes.Rock, SolidLook.Stone, "Rocks");
        _dust = Mist(great ? 22 : 9, new("76664f"), azure ? new("a9dcff") : new("ffc070"));
        _sparks = Dust(great ? 90 : 26);
        if (!great) return;
        _light = AddLight(new("ff9a40"), 11);
        if (_light != null) _light.Position = new Vector3(-2, 2.5f, 0);
    }

    protected override void Fly(float t, float gain)
    {
        float y = _great ? 2.5f : 1.55f, born = Smooth(t / 0.22f), done = Since < 0 ? 1 : 1 - Smooth(Since / 0.35f);
        _dragon.Emit(new Transform3D(Basis.Identity, new Vector3(0.6f, y, 0)), new Color(Seed % 97 / 97f, 0.6f, Math.Min(born, done) * Math.Min(1, (Travelled + 2.5f) / _long + 0.25f), 0));
        const int fans = 3;
        for (int i = 0; i < fans; i++)
        {
            // Các lưỡi chưởng phong xếp quanh đầu rồng, mỗi lưỡi nghiêng một góc nên nhìn thành vòm nén gió.
            float u = i / (fans - 1f) * 2 - 1, r = _half * (0.55f + 0.12f * (i % 3));
            var tilt = new Basis(Vector3.Right, u * 0.95f);
            Arc(_press, new Vector3(-r * 0.62f - 0.25f * (i % 2), y * 0.75f, 0), tilt, 0.08f * MathF.Sin(t * 14 + i), 1.75f, r, 0.2f, 0.17f * gain, 0.22f + 0.1f * MathF.Sin(t * 11 + i * 1.7f), i * 0.17f + Seed % 9);
        }
        var rng = new VfxStream(Seed, 311);
        for (int i = 0; i < 2; i++)
        {
            // Hai vệt gió ở mép làn.
            float side = i * 2 - 1, k = rng.Next();
            Trail(_wind, new Vector3(0.7f - 1.7f * side * side, 0.35f + 2.1f * k, side * _half * 0.96f), new Vector3(1, 0.03f, 0), Math.Min(Travelled + 0.6f, 2.6f + 3.4f * k), 0.32f + 0.25f * k, 0.22f * gain);
        }
        for (int i = 0, n = _great ? 22 : 9; i < n; i++)
        {
            float k = (rng.Next() + t * 1.1f) % 1, z = (rng.Next() - 0.5f) * 1.7f * _half, back = 1 + (_great ? 8 : 4.5f) * k;
            if (back < Travelled + 1) _dust.Emit(new Vector3(-back, 0.45f + 1.1f * k, z), (_great ? 2.4f : 1.5f) + 1.8f * k, 1, new Color(i * 0.17f, 0.42f * gain * (1 - k) * Smooth(k * 6), k, 0));
        }
        for (int i = 0, n = Budget.Count(_great ? 14 : 4); i < n; i++)
        {
            float k = (rng.Next() + t * 1.5f) % 1, s = rng.Next(), side = rng.Next() * 2 - 1, back = k * Speed * 0.55f;
            if (back < Travelled) _rocks.Emit(Tumble(new Vector3(-back, 2.6f * s * 4 * k * (1 - k), side * _half * (0.3f + 0.6f * k)), (0.08f + 0.2f * s) * gain, s, t, 8), new Color(s, 0.5f * (1 - k), 1, 0));
        }
        for (int i = 0, n = Budget.Count(_great ? 90 : 26); i < n; i++)
        {
            float k = (rng.Next() + t * 1.7f) % 1, side = rng.Next() * 2 - 1, back = k * (_great ? 9 : 5);
            if (back < Travelled + 0.5f) _sparks.Emit(new Vector3(0.5f - back, 0.3f + (y + 1) * rng.Next(), side * _half * (0.2f + 0.7f * k)), Vector3.Right, 0.02f, 0.2f, _spark, 1.7f * (1 - k) * gain);
        }
        if (_light != null) _light.LightEnergy = 2 * gain;
    }
}

/// <summary>
/// Toàn Long Thương: con thủy long quấn quanh người mười giây, sáu ngọn thương xoay thành guồng, vệt thép và nước xoáy theo tay múa, mặt đất ướt gợn gió.
/// Dải xoáy theo twinVortex.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class CoilingSpearPreset : UltimatePreset
{
    private const float Reach = 5.46875f;
    private readonly SolidBatch _outer, _inner, _spears, _slash, _tide;
    private readonly BillboardBatch _spray, _mist;
    private readonly SparkBatch _drops;
    private readonly OmniLight3D? _light;

    public CoilingSpearPreset()
    {
        _outer = Dragons(1, DragonLook.Tide, 15.5f, 1.35f, 0.5f, 3.5f, 2.3f);
        _inner = Dragons(1, DragonLook.Azure, 9.5f, 1.15f, 0.35f, 2.1f, 3.4f);
        _spears = Relics(6, Relic.Spear, new("a8f4ff"), 1.05f, 0.05f, 0.55f);
        _slash = Slashes(6, new(new("2a4a58"), new("9ccbd8"), new("ffffff"), 0.25f));
        _tide = Qi(10, QiLook.Tide, 0.12f, sweep: true, name: "Tide");
        _spray = Splashes(Budget.Count(22), new("7ccad6"), new("f0fdff"));
        _mist = Mist(12, new("8fb9bf"), new("d8fbff"));
        _drops = Dust(120);
        _light = AddLight(new("9fe8f4"), 8);
        if (_light != null) _light.Position = Vector3.Up * 2;
    }

    protected override float Seconds => 10.6f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.35f), shown = Smooth(t / 0.9f) * env, spin = t * 4.6f;
        _outer.Emit(new Transform3D(Basis.Identity, Vector3.Up * 0.7f), new Color(0.2f, 1.1f, shown, t * 2.3f));
        _inner.Emit(new Transform3D(Basis.Identity, Vector3.Up * 0.9f), new Color(0.7f, 1.1f, shown, -t * 0.2f + t * 3.4f + 2));
        for (int i = 0; i < 6; i++)
        {
            // Guồng thương: ba ngọn quét thấp, ba ngọn quét chếch, mũi luôn chĩa theo chiều quay.
            float a = -spin * (i % 2 == 0 ? 1 : 1.25f) + i * MathF.Tau / 6, lean = 0.12f + 0.3f * (i % 3), y = 0.9f + 0.55f * (i % 3);
            var outward = Radial(a, 0, 1);
            var ahead = new Vector3(MathF.Sin(a), 0, -MathF.Cos(a));
            var along = (outward * MathF.Cos(lean) + Vector3.Up * MathF.Sin(lean) + ahead * 0.35f).Normalized();
            var side = along.Cross(Vector3.Up).Normalized();
            const float len = 3.1f;
            _spears.Emit(new Transform3D(new Basis(side * len, along * len, side.Cross(along) * len), outward * 1.35f + Vector3.Up * y), new Color(i * 0.16f, 0.6f * env, env, 0));
            SlashTrail.Emit(_slash, Vector3.Up * (y + 0.6f), outward.Rotated(Vector3.Up, -0.85f), ahead, 1.7f, 4.2f, 0.7f, 1, 0.12f, 0.75f * env, i * 0.2f);
        }
        for (int i = 0; i < 10; i++)
        {
            float k = (t * 0.7f + i / 10f) % 1;
            Arc(_tide, Vector3.Up * (0.12f + 0.45f * (i % 3)), new Basis(new Vector3(MathF.Cos(i * 2), 0, MathF.Sin(i * 2)), 0.08f), t * 5 + i * 1.9f, 1.6f + 0.6f * (i % 2), Mathf.Lerp(1.6f, Reach, k), 0.35f, 0.7f * env * MathF.Sin(k * MathF.PI), 0.25f, i * 0.11f);
        }
        var rng = new VfxStream(Seed, 321);
        for (int i = 0, n = Budget.Count(22); i < n; i++)
        {
            float beat = t * 2 + rng.Next(), k = beat % 1, a = rng.Next() * MathF.Tau + MathF.Floor(beat) * 2.4f + t, r = 1.5f + (Reach - 1.9f) * rng.Next();
            _spray.Emit(Radial(a, 0, r), 0.9f * env, 1.3f * MathF.Sin(k * MathF.PI) * env, new Color(rng.Next(), 0.55f * env, k, 0));
        }
        for (int i = 0; i < 12; i++)
        {
            float a = i * 0.524f - t * 0.9f, r = Reach * (0.55f + 0.3f * (i % 3) / 2f);
            _mist.Emit(Radial(a, 0.35f, r), 1.7f, 1, new Color(i * 0.21f, 0.2f * env, 0.4f, 0));
        }
        Swirl(_drops, Budget.Count(120), 0.8f, Reach * 0.9f, 3.4f, t, -3.4f, new("ffffff"), new("93e6f0"), env, 0.018f);
        if (_light != null) _light.LightEnergy = 1.2f * env;
    }
}

/// <summary>Mỗi nửa giây một loạt thương đâm toả ra mọi hướng tới đúng mép vùng 5,47 m, nước và đất bật lên ở mũi thương.</summary>
public sealed class SpearFanPreset : UltimatePreset
{
    private const float Reach = 5.46875f;
    private readonly SolidBatch _spears, _wake, _rays, _rocks;
    private readonly BillboardBatch _splash, _dust;
    private readonly SparkBatch _sparks;

    public SpearFanPreset()
    {
        _spears = Relics(7, Relic.Spear, new("c8f8ff"), 1.1f, 0.05f, 0.55f);
        _wake = Beams(14, new("3fa9b8"), new("f2ffff"), "Wake");
        _rays = Beams(12, new("6fc4cf"), new("ffffff"));
        _rocks = Solids(Budget.Count(14), ElementMeshes.Rock, SolidLook.Stone, "Rocks");
        _splash = Splashes(7, new("7ccad6"), new("f0fdff"));
        _dust = Mist(8, new("8b9a94"), new("d8fbff"));
        _sparks = Dust(42);
    }

    protected override float Seconds => 0.75f;
    protected override float Outro => 0.2f;

    protected override void Draw(float t)
    {
        var rng = new VfxStream(Seed, 331);
        float turn = rng.Next() * MathF.Tau;
        for (int i = 0; i < 7; i++)
        {
            float late = 0.07f * rng.Next(), k = (t - late) / 0.42f, a = turn + (i + 0.5f * rng.Next()) * MathF.Tau / 7;
            if (k is <= 0 or >= 1) continue;
            float push = 1 - MathF.Pow(1 - Sat(k / 0.4f), 3), pull = Smooth((k - 0.6f) / 0.4f), tip = Mathf.Lerp(2.2f, Reach, push) - 1.2f * pull, seen = 1 - pull;
            var d = new Vector3(MathF.Cos(a), 0.06f, MathF.Sin(a)).Normalized();
            var side = d.Cross(Vector3.Up).Normalized();
            const float len = 2.9f;
            var at = d * tip + Vector3.Up * 0.95f;
            _spears.Emit(new Transform3D(new Basis(side * len, d * len, side.Cross(d) * len), at - d * len), new Color(i * 0.14f, 1.1f * seen, seen, 0));
            Ray(_wake, at + d * 0.25f, d, tip * 0.85f, 0.5f, 0.9f * seen);
            Ray(_wake, at + d * 0.35f + Vector3.Up * 0.1f, d, tip * 0.5f, 1.1f, 0.45f * seen);
            _splash.Emit(Radial(a, 0, Reach * 0.86f), 1.5f, 1.9f * MathF.Sin(Sat(k) * MathF.PI), new Color(rng.Next(), 0.8f, k, 0));
        }
        Radiate(_rays, Vector3.Up * 0.8f, Reach, 12, t / 0.4f, 0.35f, 0.5f, 3);
        Debris(_rocks, Reach * 0.7f, Budget.Count(14), t - 0.12f, 2.6f, 0.13f, 0.3f, 5);
        Billow(_dust, 2, Reach, 8, t, 0.7f, 1.1f, 0.35f, 7);
        for (int i = 0, n = Budget.Count(42); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = Reach * (0.6f + 0.5f * rng.Next()), r = v * (1 - MathF.Exp(-5 * t)), up = 1 + 2.5f * rng.Next();
            _sparks.Emit(Radial(a, 0.6f + up * t - 3 * t * t, r), Radial(a, 0.2f, 1), 0.018f, 0.15f, i % 3 == 0 ? Colors.White : new Color("9deaf4"), 1.8f * (1 - Smooth(t / 0.6f)));
        }
    }
}
