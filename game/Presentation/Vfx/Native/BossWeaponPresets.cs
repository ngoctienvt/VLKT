using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Một thanh kiếm từ trời cắm xuống: lưỡi (lưới gốc hoặc kiếm dựng sẵn), màu vệt, cỡ, và kiếm khí bung ra khi chạm đất.</summary>
public sealed record SwordDropLook(Relic? Blade, SolidLook Steel, Color Wake, Color WakeCore, float Length, float Girth, float Streak, SwordBurstLook Burst, float Planted, bool Glacier = false, Color? Wash = null)
{
    private static readonly SolidLook DreamSteel = new(new("9dc4ff"), new("4a74e0"), new("5a9bff"), 0.45f, 0.22f, 4f);
    private static readonly SolidLook IceSteel = new(new("a9cbe2"), new("3f7fb8"), new("6fc4ff"), 0.35f, 0.16f, 5f);
    private static readonly SolidLook StormSteel = new(new("cdd8ff"), new("6a62e8"), new("8a8cff"), 0.4f, 0.2f, 4f);
    private static readonly NativePalette Azure = new(new("2340c8"), new("5f8bff"), new("eef4ff"), new("a9c6ff"), new("6f95ff"));
    private static readonly NativePalette Storm = new(new("3a2fd0"), new("8c86ff"), new("ffffff"), new("c9ccff"), new("8f9cff"));
    private static readonly NativePalette Revenant = new(new("0b5a4c"), new("45d6b4"), new("e9fff8"), new("9ff5dc"), new("5fe0c0"));

    /// <summary>Triền Mộng: kiếm xanh mảnh, vệt sáng dài, chùm kim xanh, kiếm đứng lại một lúc.</summary>
    public static SwordDropLook Dream => new(null, DreamSteel, new("3f6dff"), new("eaf2ff"), 2.5f, 1.6f, 6.5f, new(Azure, 2.5f, 0.8f, 16, 10, false, 0.55f), 0.75f);
    /// <summary>Băng kiếm khổng lồ cắm xuống nền băng nứt.</summary>
    public static SwordDropLook Colossus => new(Relic.FrostRevenant, IceSteel, new("5fb4ff"), new("f4fbff"), 8.6f, 9.5f, 15f, new(NativePalette.Water, 6.25f, 1.15f, 30, 70, true, 0.8f, 1.2f, new Color("3f8fe0")), 0.85f, true, new Color(0.62f, 0.82f, 1f, 0.92f));
    /// <summary>Lạc Sương: thanh kiếm ngọc của bản gốc, đuôi sáng xanh ngọc.</summary>
    public static SwordDropLook Frostfall => new(Relic.FrostRevenant, IceSteel, new("1fae92"), new("d8fff4"), 4.6f, 5.6f, 11f, new(Revenant, 3.4f, 1.1f, 14, 26, true, 0.5f, 1f, new Color("3aa58c")), 1.1f);
    /// <summary>Bôn Lôi: vệt sáng cao vút, chùm kim xanh tím dày.</summary>
    public static SwordDropLook Thunderfall => new(null, StormSteel, new("5b5cff"), new("ffffff"), 3f, 2.2f, 13f, new(Storm, 2.34375f, 0.85f, 40, 14, false, 0.6f, 1.25f), 0.3f);
}

/// <summary>
/// Kiếm rơi tự tính giờ (bước đặt sẵn dưới đất đúng lúc trúng đòn): lao xuống trong 0,12 s, cắm phập, rung, rồi chìm xuống.
/// Vệt đuôi theo barrage.js của Eteru (SunneV, Apache-2.0); kiếm khí dùng <see cref="SwordBurstPreset"/>.
/// </summary>
public sealed class SwordDropPreset : NativePreset
{
    private const float DropSeconds = 0.12f, SinkSeconds = 0.3f;
    private readonly SwordDropLook _look;
    private readonly SolidBatch _blade, _wake;
    private readonly SwordBurstPreset _burst;
    private readonly FaultBurstPreset? _ice;

    public SwordDropPreset(SwordDropLook look)
    {
        _look = look;
        _blade = look.Blade is { } relic ? RelicMeshes.Batch(Root, 1, relic, look.Wake, 2f, look.Glacier ? 0.3f : 0.55f, 0.3f, shadows: true, wash: look.Wash)
            : AddSolids(1, ElementMeshes.Sword, look.Steel, "Sword");
        _wake = AddShaded(3, ElementMeshes.Stroke, VolleyPreset.Tail, "Wake", 2);
        _wake.Material.SetShaderParameter("mid", look.Wake);
        _wake.Material.SetShaderParameter("high", look.WakeCore);
        _burst = new SwordBurstPreset(look.Burst);
        Root.AddChild(_burst.Root);
        if (!look.Glacier) return;
        _ice = new FaultBurstPreset(FaultMaterial.Glacier);
        _ice.Root.Scale = Vector3.One * (look.Burst.Reach / 3.125f);
        Root.AddChild(_ice.Root);
    }

    public override float Life => DropSeconds + Math.Max(_burst.Life, _look.Planted + SinkSeconds);

    public override void Tick(float t)
    {
        float since = t - DropSeconds, size = _look.Length;
        _burst.Root.Visible = since >= 0 && since < _burst.Life;
        if (_burst.Root.Visible) _burst.Tick(since);
        if (_ice != null)
        {
            _ice.Root.Visible = since >= 0 && since < _ice.Life;
            if (_ice.Root.Visible) _ice.Tick(since);
        }
        _blade.Clear(); _wake.Clear();
        var rng = new VfxStream(Seed, 5);
        float lean = 0.05f + 0.12f * rng.Next(), around = rng.Next() * MathF.Tau, face = rng.Next() * MathF.Tau;
        float strike = since < 0 ? 0 : MathF.Exp(-since * 7), sink = Smooth((since - _look.Planted) / SinkSeconds);
        float tilt = since < 0 ? 0 : lean * Smooth(since / 0.05f) + MathF.Sin(t * 68) * 0.05f * strike;
        var basis = new Basis(new Vector3(MathF.Cos(around), 0, MathF.Sin(around)), tilt) * new Basis(Vector3.Up, face);
        float y = since < 0 ? -since / DropSeconds * _look.Streak : -size * (0.14f * Smooth(since / 0.04f) + sink);
        if (sink < 1)
            _blade.Emit(new Transform3D(basis.ScaledLocal(new Vector3(_look.Girth, size, _look.Girth)), Vector3.Up * y),
                new Color(Seed % 97 / 97f, (since < 0 ? 1 : 0.22f + 1.5f * strike) * (1 - sink), 1, 0));
        // Vệt sáng từ trời xuống còn đọng một nhịp sau khi kiếm đã cắm.
        float glow = Smooth(t / 0.03f) * (1 - Smooth(since / 0.42f)), foot = Math.Max(0, y);
        if (glow > 0.01f)
        {
            Streak(foot, _look.Streak * (1.1f - 0.35f * Smooth(since / 0.42f)), 0.24f + 0.09f * size, glow);
            Streak(foot, size * 1.5f, 0.35f + 0.2f * size, glow * 0.45f);
        }
        _blade.Flush(); _wake.Flush();
    }

    private void Streak(float foot, float length, float width, float power) =>
        _wake.Emit(new Transform3D(new Basis(Vector3.Down * length, Vector3.Right * width, Vector3.Down.Cross(Vector3.Right) * width), Vector3.Up * foot), new Color(0, power, 0, 0));
}

/// <summary>Thương tua đỏ của bản gốc đâm vọt từ dưới đất lên, mũi chĩa trời, gốc thương toé mảnh sáng vàng và đất đá.</summary>
public sealed class TasselSpearPreset : GuPreset
{
    private const float Height = 8.6f, Reach = 2.34375f;
    private readonly SolidBatch _spear, _shards, _soil, _cracks;
    private readonly SparkBatch _sparks;
    private readonly BillboardBatch _dust;

    public TasselSpearPreset()
    {
        _spear = Relics(1, Relic.Spear, new("ffd98a"), 1.35f, 0.08f, 0.55f);
        _shards = Shaded(9, ElementMeshes.Stroke, VolleyPreset.Tail, "Shards", 2);
        _shards.Material.SetShaderParameter("mid", new Color("f09a2c"));
        _shards.Material.SetShaderParameter("high", new Color("fff0b8"));
        _soil = Solids(Budget.Count(14), ElementMeshes.Rock, SolidLook.Stone, "Soil");
        _cracks = Shaded(1, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("e08a26"));
        _dust = Mist(4, new("6b5a42"), new("c79a4e"));
        _sparks = Dust(22);
    }

    public override float Life => 0.95f;

    protected override void Draw(float t)
    {
        var rng = new VfxStream(Seed, 9);
        float rise = 1 - MathF.Pow(1 - Sat(t / 0.11f), 3), sink = Smooth((t - 0.62f) / 0.28f), fade = 1 - Smooth((t - 0.5f) / 0.45f);
        float lean = 0.16f * (rng.Next() - 0.5f), turn = rng.Next() * MathF.Tau, shake = MathF.Sin(t * 75) * 0.035f * MathF.Exp(-t * 8);
        var pose = new Basis(Vector3.Up, turn) * new Basis(Vector3.Forward, lean + shake);
        _spear.Emit(new Transform3D(pose.Scaled(Vector3.One * Height), pose.Y * (Height * (rise * 1.02f - 1.02f - sink))), new Color(0.3f, 1.3f * MathF.Exp(-t * 7), 1, 0));
        _cracks.Emit(new Transform3D(new Basis(Vector3.Up, turn).Scaled(Vector3.One * (Reach * 0.8f / 3.125f)), Vector3.Zero), new Color(turn, fade, Sat(t / 0.14f) * 0.36f, 0));
        for (int i = 0; i < 9; i++)
        {
            float a = (i + 0.6f * rng.Next()) * MathF.Tau / 9, up = 0.5f + 0.8f * rng.Next(), age = t / 0.6f;
            float reach = Reach * (0.65f + 0.35f * rng.Next()), head = 1 - MathF.Pow(1 - Sat(age), 3), tail = Smooth((age - 0.25f) / 0.75f);
            var d = new Vector3(MathF.Cos(a) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(a) * MathF.Cos(up));
            var s = d.Cross(Vector3.Up).Normalized();
            float len = reach * (head - tail);
            if (len > 0.05f) _shards.Emit(new Transform3D(new Basis(d * len, s * 0.62f, d.Cross(s) * 0.62f), d * (reach * head)), new Color(0, 1 - Smooth((age - 0.5f) / 0.5f), 0, 0));
        }
        for (int i = 0, n = Budget.Count(14); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, s = rng.Next(), v = 1.6f + 2.2f * rng.Next();
            var p = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (0.2f + v * 0.55f * t) + Vector3.Up * Math.Max(0.04f, v * 1.5f * t - 4.9f * t * t);
            _soil.Emit(Tumble(p, (0.09f + 0.14f * s) * fade, s, t, 9), new Color(s, 0.1f, 1, 0));
        }
        for (int i = 0; i < 4; i++)
            _dust.Emit(new Vector3(MathF.Cos(i * 1.6f + turn), 0.35f, MathF.Sin(i * 1.6f + turn)) * (0.35f + t), 0.9f + 1.4f * t, 1, new Color(i * 0.21f, 0.34f * fade * Smooth(t / 0.05f), Sat(t), 0));
        StrikeAccents.ContactSparks(_sparks, Vector3.Up * 0.2f, t, 1.2f, Budget.Count(22), Seed, NativePalette.Metal, 0.1f);
    }
}

/// <summary>
/// Đồ long đao khổng lồ của bản gốc giơ cao, chém xuống rồi rạch đất lao đi; hai bên là tường lửa vàng, dưới đất là khe dung nham.
/// Gốc ở mũi đao; bề rộng đúng làn sát thương 6,25 m.
/// </summary>
public sealed class DragonSaberPreset : TravelPreset
{
    private const float Blade = 8.4f, HalfLane = 3.125f, ChopSeconds = 0.26f;
    private readonly SolidBatch _saber, _cracks, _arc, _tails;
    private readonly BillboardBatch _flames, _smoke;
    private readonly SparkBatch _sparks;

    public DragonSaberPreset() : base(0.75f)
    {
        _saber = Relics(4, Relic.DragonSaber, new("ffb52e"), 1.1f, 0.08f, 0.5f);
        _arc = Qi(1, new(new("a8640a"), new("ffc63a"), new("fff6c8")), 0.5f, sweep: true, name: "ChopArc");
        _cracks = Shaded(7, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("ff7a1c"));
        _flames = Flames(Budget.Count(120), new("fff6b4"), new("ffc21e"), new("a05a04"));
        _tails = Tails(4, new("ffb02a"), new("fff3c0"));
        _smoke = Mist(Budget.Count(12), new("4a3a28"), new("e08a2c"));
        _sparks = Dust(60);
    }

    protected override void Fly(float t, float gain)
    {
        float chop = Sat(t / ChopSeconds), swing = chop * chop * (3 - 2 * chop), after = Math.Max(0, t - ChopSeconds);
        float angle = 1.25f * (1 - swing) - 0.05f * MathF.Exp(-after * 9) * MathF.Sin(after * 60), born = Smooth(t / 0.05f);
        var handle = new Vector3(-Blade * 0.93f, 1.0f + 0.5f * (1 - swing), 0);
        for (int i = 0; i < (chop < 1 ? 3 : 1); i++)
        {
            float a = Math.Min(1.35f, angle + i * 0.2f);
            _saber.Emit(new Transform3D(new Basis(Vector3.Back, a).Scaled(Vector3.One * Blade), handle),
                new Color(i * 0.2f, (0.1f + 0.45f * (1 - Sat(after * 3))) * gain, i == 0 ? born * (Since < 0 ? 1 : gain) : 0.55f - i * 0.12f, 0));
        }
        if (chop > 0.1f && after < 0.25f)
            Arc(_arc, handle, new Basis(Vector3.Right, -MathF.PI / 2), 0.62f, 1.25f, Blade * 0.98f, 0.5f, 0.9f * (1 - Smooth(after / 0.25f)), Smooth(after / 0.25f), 0.3f);
        Path(t, gain, swing);
    }

    private void Path(float t, float gain, float swing)
    {
        float length = Travelled + 1;
        for (int i = 0; i < 7; i++)
        {
            float back = Travelled - i * 3f;
            if (back < 0) break;
            var turn = new Basis(Vector3.Up, i * 1.9f + Seed % 7).Scaled(new Vector3(1.05f, 1, 0.98f));
            _cracks.Emit(new Transform3D(turn, new Vector3(-back, 0.02f, 0)), new Color(i * 0.13f, gain, Sat((back + 0.5f) / 3) * 0.36f, 0));
        }
        var rng = new VfxStream(Seed, 41);
        for (int i = 0, n = Budget.Count(120); i < n; i++)
        {
            float back = rng.Next() * 21, edge = rng.Next(), tall = rng.Next(), seed = rng.Next();
            if (back > length) continue;
            // Lửa mọc dọc làn: hàng giữa rực và thấp, hai mép cao như tường.
            float z = (edge < 0.35f ? (edge / 0.35f - 0.5f) * 1.4f : (edge < 0.675f ? -1 : 1) * HalfLane * (0.7f + 0.24f * seed));
            float cool = MathF.Exp(-back / 11f), h = (edge < 0.35f ? 2f : 2.8f + 2.8f * tall) * cool * gain * swing;
            _flames.Emit(new Vector3(-back, 0, z), 1.6f + 1.2f * tall, h, new Color(seed, (0.45f + 0.5f * cool) * gain, 0.4f + 0.5f * tall, 0));
        }
        for (int i = 0; i < 4; i++)
            Trail(_tails, new Vector3(0.3f, 0.25f + 0.2f * (i % 2), (i - 1.5f) * 0.35f), Vector3.Right, Math.Min(length, 9 + 2 * i), 0.7f, 0.55f * gain * swing);
        for (int i = 0, n = Budget.Count(12); i < n; i++)
        {
            float back = rng.Next() * 15, s = rng.Next(), z = (rng.Next() - 0.5f) * 5;
            if (back < length) _smoke.Emit(new Vector3(-back, 1 + back * 0.12f, z), 1.6f + back * 0.12f, 1, new Color(s, 0.22f * gain * swing, Sat(back / 15), 0));
        }
        for (int i = 0, n = Budget.Count(60); i < n; i++)
        {
            float k = (rng.Next() + t * 1.7f) % 1, back = rng.Next() * 12, z = (rng.Next() - 0.5f) * 2 * HalfLane, v = rng.Next();
            if (back < length) _sparks.Emit(new Vector3(-back, 0.2f + k * (1.2f + 2.6f * v), z), new Vector3(0.3f, 1, 0), 0.024f, 0.13f, new Color("ffd05a"), 1.9f * (1 - k) * gain * swing);
        }
    }
}

/// <summary>Khảm đao của bản gốc quay tít như chong chóng, lưỡi kéo hai vệt cong bạc và tàn cam.</summary>
public sealed class WhirlingBladePreset : TravelPreset
{
    private readonly SolidBatch _blade, _arcs, _tails;
    private readonly SparkBatch _embers;

    public WhirlingBladePreset() : base(0.2f)
    {
        _blade = Relics(3, Relic.Cleaver, new("ff9a4a"), 1.7f, 0.18f, 0.5f);
        _arcs = Qi(4, new(new("3a2a24"), new("b9aea6"), new("fff4e6")), 0.42f, sweep: true, name: "Whirl");
        _tails = Tails(2, new("c0602a"), new("ffe2c0"));
        _embers = Dust(26);
    }

    protected override void Fly(float t, float gain)
    {
        float spin = -t * 19 - Seed % 6;
        var tilt = new Basis(Vector3.Right, 0.5f);
        for (int i = 0; i < 3; i++)
            _blade.Emit(new Transform3D((tilt * new Basis(Vector3.Up, spin + i * 0.34f)).ScaledLocal(new Vector3(2.7f, 3.4f, 2.7f)), Vector3.Zero), new Color(0.2f, 0.12f * gain, i == 0 ? gain : 0.5f - 0.14f * i, 0));
        for (int i = 0; i < 4; i++)
            Arc(_arcs, Vector3.Up * (0.03f * i), tilt, -(spin + i * MathF.PI) - 0.75f, 1.75f, 1.42f - 0.32f * (i / 2), 0.08f, (i < 2 ? 0.8f : 0.45f) * gain, 0.08f, i * 0.27f);
        for (int i = 0; i < 2; i++) Trail(_tails, new Vector3(0, 0, i == 0 ? 0.7f : -0.7f), Vector3.Right, Math.Min(Travelled + 0.4f, 3.2f), 0.28f, 0.45f * gain);
        var rng = new VfxStream(Seed, 13);
        for (int i = 0, n = Budget.Count(26); i < n; i++)
        {
            float k = (rng.Next() + t * 2.2f) % 1, a = rng.Next() * MathF.Tau + t * 9, back = k * Speed * 0.4f;
            if (back < Travelled + 0.5f) _embers.Emit(new Vector3(MathF.Cos(a) * 1.2f - back, MathF.Sin(a) * 0.5f - k * 0.3f, MathF.Sin(a) * 1.1f), new Vector3(1, 0.2f, 0), 0.016f, 0.1f, new Color("ffb060"), 1.5f * (1 - k) * gain);
        }
    }
}

/// <summary>Liềm khí đen dựng đứng, chân liềm bốc lửa (cam hoặc xanh độc), sau lưng kéo vệt đỏ sẫm là là mặt đất.</summary>
public sealed class ShadowSicklePreset : TravelPreset
{
    private readonly SolidBatch _sickle, _edge, _smear;
    private readonly BillboardBatch _fire, _smoke;
    private readonly SparkBatch _sparks;
    private readonly Color _hot;

    public ShadowSicklePreset(bool venom) : base(0.25f)
    {
        _hot = venom ? new("9dff5a") : new("ffb45a");
        _sickle = Solids(1, ElementMeshes.Crescent, new SolidLook(new("040305"), new("0c090d"), _hot, 0f, 0.5f, 6f), "Sickle");
        _edge = Qi(3, new(new("050406"), new("120c10"), venom ? new("2c5a1c") : new("6a2c10")), 0.5f, name: "SickleQi");
        _smear = Shaded(3, ElementMeshes.Stroke, ElementShaders.Ink, "Smear", 0);
        _smear.Material.SetShaderParameter("ink", new Color("4a0808"));
        _smear.Material.SetShaderParameter("gold", new Color("b02414"));
        _fire = venom ? Flames(Budget.Count(12), new("efffc0"), new("5fe02a"), new("0c5a14")) : Flames(Budget.Count(12), new("fff0c0"), new("ff7a1c"), new("8a1a04"));
        _smoke = Mist(6, new("1c0a0c"), venom ? new("2f7a1c") : new("a02c0c"));
        _sparks = Dust(20);
    }

    protected override void Fly(float t, float gain)
    {
        float grow = 0.55f + 0.45f * Smooth(t / 0.3f), sway = MathF.Sin(t * 7 + Seed % 6) * 0.06f, tall = 1.75f * grow;
        // Lưỡi liềm nằm trong mặt XZ: dựng Z lên trời, mũi tiến vẫn là +X, hơi vặn để nhìn từ trên vẫn thấy bề mặt.
        var upright = new Basis(Vector3.Up, 0.35f + sway) * new Basis(Vector3.Right, -MathF.PI / 2);
        var centre = new Vector3(0.55f, 1.62f * grow, 0);
        if (gain > 0.02f) _sickle.Emit(new Transform3D(upright.ScaledLocal(new Vector3(tall * 1.15f, tall * 0.8f, tall) * gain), centre), new Color(0.2f, 0, 1, 0));
        for (int i = 0; i < 3; i++)
            Arc(_edge, centre - Vector3.Right * (tall * (0.98f + 0.16f * i)), upright, 0, 2.45f - 0.3f * i, tall * (1.04f + 0.03f * i), 0.12f, (0.95f - 0.28f * i) * gain, 0.05f + 0.12f * i, i * 0.31f + Seed % 9 * 0.1f);
        float trail = Math.Min(Travelled + 0.3f, 3.6f);
        for (int i = 0; i < 3; i++)
            _smear.Emit(new Transform3D(new Basis(Vector3.Right * (trail * (1 - 0.18f * i)), Vector3.Back * (0.95f - 0.2f * i), Vector3.Up * 0.42f), new Vector3(0.4f, 0.16f + 0.05f * i, (i - 1) * 0.34f)), new Color(i * 0.3f + Seed % 11 * 0.09f, 0.85f * gain, 0, 0));
        var rng = new VfxStream(Seed, 17);
        for (int i = 0, n = Budget.Count(12); i < n; i++)
        {
            float k = rng.Next(), back = k * Math.Min(1.7f, Travelled + 0.4f), s = rng.Next();
            _fire.Emit(new Vector3(0.6f - back, 0, (rng.Next() - 0.5f) * 0.8f), (1.25f - 0.4f * k) * gain, (1.7f - 0.9f * k) * gain, new Color(s, 0.8f * gain, 0.5f, 0));
        }
        for (int i = 0; i < 6; i++)
        {
            float k = (i / 6f + t * 0.9f) % 1;
            if (k * 4 < Travelled) _smoke.Emit(new Vector3(-0.3f - k * 3.2f, 0.4f + k * 0.5f, 0), 0.9f + k, 1, new Color(i * 0.17f, 0.4f * gain * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(20); i < n; i++)
        {
            float k = (rng.Next() + t * 1.6f) % 1, z = rng.Next() - 0.5f;
            _sparks.Emit(new Vector3(0.6f - k * 2.4f, 0.2f + k * 2.2f * rng.Next(), z * 1.4f), new Vector3(-0.6f, 1, 0), 0.017f, 0.1f, _hot, 1.6f * (1 - k) * gain);
        }
    }
}

/// <summary>Phi tiêu răng cưa của bản gốc xoay tít, hút luồng khí xanh ngọc cuộn tròn bên dưới.</summary>
public sealed class JadeShurikenPreset : TravelPreset
{
    private static readonly Color Jade = new("5fe6b4");
    private readonly SolidBatch _star, _swirl;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _motes;

    public JadeShurikenPreset() : base(0.25f)
    {
        _star = Relics(2, Relic.Shuriken, Jade, 1.7f, 0.25f, 0.5f);
        _swirl = Qi(9, new(new("0c5a48"), new("4fcfa2"), new("e6fff4")), 0.55f, sweep: true, name: "Swirl");
        _mist = Mist(5, new("3f9a7c"), new("9ff5d4"));
        _motes = Dust(30);
    }

    protected override void Fly(float t, float gain)
    {
        float spin = t * 17 + Seed % 6;
        var tilt = new Basis(Vector3.Right, 0.2f) * new Basis(Vector3.Forward, 0.12f);
        for (int i = 0; i < 2; i++)
            _star.Emit(new Transform3D((tilt * new Basis(Vector3.Up, spin - i * 0.2f)).ScaledLocal(new Vector3(1.4f, 2.2f, 1.4f)), Vector3.Up * 0.12f), new Color(0.4f, 0.16f * gain, i == 0 ? gain : 0.45f, 0));
        for (int i = 0; i < 9; i++)
        {
            // Ba tầng xoắn, càng xuống thấp càng rộng, thành một phễu khí chứ không phải đĩa phẳng.
            int row = i / 3;
            Arc(_swirl, Vector3.Down * (0.12f + 0.24f * row), tilt, -(t * (13 - 2 * row) + i * MathF.Tau / 3 + row), 1.9f, 1.05f + 0.26f * row, 0.12f, (0.75f - 0.17f * row) * gain, 0.1f, i * 0.11f);
        }
        for (int i = 0; i < 5; i++)
        {
            float k = (i / 5f + t * 1.2f) % 1;
            if (k * 3 < Travelled) _mist.Emit(new Vector3(-k * 2.8f, -0.35f, MathF.Sin(i * 2.1f) * 0.5f), 1 + k, 1, new Color(i * 0.2f, 0.26f * gain * (1 - k), k, 0));
        }
        var rng = new VfxStream(Seed, 21);
        for (int i = 0, n = Budget.Count(30); i < n; i++)
        {
            float k = (rng.Next() + t * 1.5f) % 1, a = rng.Next() * MathF.Tau + t * 8, r = 1.55f - 0.7f * k;
            _motes.Emit(new Vector3(MathF.Cos(a) * r - k * 0.9f, -0.4f + 0.7f * k, MathF.Sin(a) * r), new Vector3(-MathF.Sin(a), 0.2f, MathF.Cos(a)), 0.015f, 0.12f, Jade, 1.6f * (1 - k) * gain);
        }
    }
}
