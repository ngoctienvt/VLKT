using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Thọ thương: ba vết chém hở trên ngực rực đỏ theo nhịp tim, máu chảy dài, giọt rơi xuống đất.</summary>
public sealed class WoundAfflictionPreset : AfflictionPreset
{
    private readonly SolidBatch _drops;
    private readonly BillboardBatch _cuts, _spray;

    public WoundAfflictionPreset()
    {
        _cuts = Boards(1, AfflictionShaders.Gash, "Cuts", 3);
        _drops = Solids(26, ElementMeshes.Drop, BloodDrop, "Drops");
        _spray = Mist(6, new("5a0a08"), new("b8241a"));
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 11);
        float heart = MathF.Pow(0.5f + 0.5f * MathF.Sin(t * 5.4f), 4), kick = MathF.Max(Kick(t), Onset(t));
        float size = 1.12f * K * (1 + 0.05f * heart + 0.12f * kick);
        _cuts.Emit(new Vector3(0, BodyHeight * 0.6f, 0), size, size, new Color(Seed % 83 / 83f, shown, Sat(t / 0.28f), MathF.Max(0.35f * heart, kick)));
        for (int i = 0; i < Amount(14); i++)
        {
            float a = (i % 2) * MathF.PI + (rng.Next() - 0.5f) * 1.3f, fall = (t * 1.05f + rng.Next()) % 1;
            Fling(_drops, Over(a, 0.42f + 0.2f * rng.Next(), 0.02f * K), Radial(a, 0, 0.18f), fall * 0.7f, (0.036f + 0.026f * rng.Next()) * K * shown, 0.01f, 0.25f, rng.Next());
        }
        if (t >= 0.9f) return;
        for (int i = 0; i < 12; i++)
        {
            float a = (rng.Next() - 0.5f) * 2;
            Fling(_drops, Skin(a, 0.62f, 0.05f), Radial(a, 0.8f + 1.4f * rng.Next(), 1.1f + 1.2f * rng.Next()), t, 0.04f * K, 0.01f, 0.35f, rng.Next());
            if (i < 6) _spray.Emit(Skin(a, 0.62f, (0.1f + 0.4f * t) * K), (0.2f + 0.4f * t) * K, 1, new Color(rng.Next(), 0.55f * (1 - t / 0.9f), t / 0.9f, 0));
        }
    }
}

/// <summary>Trúng độc: độc khí xanh lục bốc quanh thân, bọt độc phồng rồi vỡ, dịch độc nhỏ giọt; mỗi nhịp độc khí đậm lên.</summary>
public sealed class PoisonAfflictionPreset : AfflictionPreset
{
    private readonly BillboardBatch _fume, _bubbles;
    private readonly SolidBatch _drops;

    public PoisonAfflictionPreset()
    {
        _fume = Mist(20, new("2f4a12"), new("8fc22e"));
        _bubbles = Bubbles(12);
        _drops = Solids(8, ElementMeshes.Drop, PoisonDrop, "Drops");
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 12);
        float kick = MathF.Max(Kick(t), Onset(t));
        for (int i = 0; i < Amount(18); i++)
        {
            // Hai phần ba khói bốc xoắn quanh thân, còn lại là là sát đất.
            bool low = i % 3 == 0;
            float life = (t * (0.3f + 0.15f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau + life * 1.9f, seed = rng.Next();
            var p = low ? Radial(a, 0.1f * K, Cloak(0) + (0.1f + 0.4f * life) * K) : Over(a, 0.1f + 0.85f * life, (0.24f + 0.08f * life) * K);
            _fume.Emit(p, (0.42f + 0.34f * life) * K, 1, new Color(seed, (0.6f + 0.3f * kick) * shown * MathF.Sin(MathF.PI * life), life * 0.7f, 0));
        }
        for (int i = 0; i < Amount(11); i++)
        {
            float pace = 0.75f + 0.5f * rng.Next(), run = t * pace + rng.Next(), age = run % 1, turn = MathF.Floor(run) * 2.4f;
            float a = rng.Next() * MathF.Tau + turn, h = 0.2f + 0.65f * rng.Next(), size = (0.1f + 0.12f * rng.Next()) * (0.35f + 0.65f * age) * K;
            _bubbles.Emit(Over(a, h + 0.08f * age, 0.03f * K), size, size, new Color(rng.Next(), shown, age, 0));
            if (i >= 7) continue;
            Fling(_drops, Over(a, h, 0.02f), Radial(a, 0.1f, 0.2f), age * 0.65f, 0.034f * K * shown, 0.01f, 0.3f, rng.Next());
        }
    }
}

/// <summary>Thiêu đốt: lửa liếm từ chân lên vai bám theo thân, tàn đỏ bay lên, khói mỏng trên đầu.</summary>
public sealed class BurnAfflictionPreset : AfflictionPreset
{
    private readonly BillboardBatch _flames, _smoke;
    private readonly SolidBatch _sheath;
    private readonly SparkBatch _embers;
    private readonly Color _ember;

    public BurnAfflictionPreset(BuffLook look)
    {
        _smoke = Mist(5, new("2a2320"), new("7a3a1c"));
        _flames = Boards(24, ElementShaders.Flame, "Flames", 2).Tint(new("ffd98a"), new("ff6a14"), new("8a1404"), 1.05f);
        _sheath = Shaded(2, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "Sheath", 1);
        _sheath.Material.SetShaderParameter("intensity", 1.25f);
        _ember = new Color("ff7a1e");
        // Chiêu có lửa màu riêng (vd. lửa xanh) thì theo màu của chiêu.
        if (look.BaseOverride is { } own)
        {
            var body = BuffMotifPreset.ToColor(own);
            _flames.Tint(look.HighlightOverride is { } hi ? BuffMotifPreset.ToColor(hi) : body.Lightened(0.5f), body, body.Darkened(0.65f), 1.05f);
            _ember = body;
            _sheath.Material.SetShaderParameter("core", body.Lightened(0.55f));
            _sheath.Material.SetShaderParameter("body", body);
            _sheath.Material.SetShaderParameter("tip", body.Darkened(0.65f));
        }
        _embers = Dust(22);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 13);
        float kick = MathF.Max(Kick(t), Onset(t));
        for (int i = 0; i < 2; i++)
        {
            // Hai lớp vỏ lửa ngược chiều nối các lưỡi lửa rời thành một khối ôm người.
            float wide = (Cloak(0.3f) + (0.1f + 0.07f * i) * K) * 1.25f, tall = BodyHeight * (0.95f + 0.2f * i + 0.15f * kick) * Smooth(t / 0.4f);
            _sheath.Emit(new Transform3D(Basis.FromScale(new Vector3(wide, tall, wide)), Vector3.Zero), new Color(0.31f + 0.4f * i, 0.85f * shown, t * 0.8f + i * 3, i == 0 ? 2.2f : -1.8f));
        }
        int n = Amount(22);
        for (int i = 0; i < n; i++)
        {
            float h = 0.02f + 0.74f * MathF.Pow((i + 0.5f) / n, 1.15f), a = i * 2.39996f + 0.25f * MathF.Sin(t * 1.3f + i), seed = rng.Next();
            float flick = 0.75f + 0.25f * MathF.Sin(t * (9 + 5 * seed) + seed * 30), born = Smooth((t - h * 0.5f) / 0.25f);
            float size = (0.98f - 0.5f * h) * (0.75f + 0.5f * rng.Next()) * K * born * (0.4f + 0.6f * shown);
            _flames.Emit(Over(a, h, -0.06f * K), size * 0.62f, size * (1.15f + 0.4f * kick) * flick, new Color(seed, shown * (0.62f + 0.35f * kick), 0.3f + 0.5f * kick, 0));
        }
        for (int i = 0; i < Amount(20); i++)
        {
            float life = (t * (0.55f + 0.4f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau + MathF.Sin(t * 2 + i) * 0.5f;
            var p = Radial(a, BodyHeight * (0.15f + 1.15f * life), Cloak(0.5f) + (0.02f + 0.2f * life) * K);
            _embers.Emit(p, new Vector3(MathF.Sin(t * 4 + i) * 0.5f, 1, MathF.Cos(t * 3 + i) * 0.5f), 0.008f * K, 0.02f * K, _ember, shown * (1 - life) * 1.8f);
        }
        for (int i = 0; i < Amount(5); i++)
        {
            float life = (t * 0.4f + i / 5f) % 1;
            _smoke.Emit(new Vector3(0.12f * MathF.Sin(i * 2.1f + t), BodyHeight * (0.95f + 0.4f * life), 0.12f * MathF.Cos(i * 1.7f + t)), (0.35f + 0.5f * life) * K, 1, new Color(rng.Next(), 0.4f * shown * MathF.Sin(MathF.PI * life), life, 0));
        }
    }
}

/// <summary>Giảm phòng: khí hộ thể quanh thân nứt đỏ, từng mảnh bong ra rồi rơi xuống đất.</summary>
public sealed class SunderAfflictionPreset : AfflictionPreset
{
    private static readonly SolidLook Shard = new(new Color("8a5a2c"), new Color("c08a48"), new Color("ff4a1c"), 0.5f, 0.35f, 5f, 0.3f);
    private readonly SolidBatch _ward, _shards;

    public SunderAfflictionPreset()
    {
        _ward = Shaded(1, GuMeshes.Shell, AfflictionShaders.Fracture, "Ward", 2);
        _shards = Solids(26, ElementMeshes.Rock, Shard, "Shards");
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 14);
        float r = Cloak(0.5f) + 0.14f * K;
        _ward.Emit(new Transform3D(Basis.FromScale(new Vector3(r, BodyHeight * 0.47f, r)), new Vector3(0, BodyHeight * 0.52f, 0)), new Color(Seed % 89 / 89f, shown, MathF.Max(Kick(t), Onset(t)), 0));
        for (int i = 0; i < Amount(12); i++)
        {
            float run = t * (0.5f + 0.25f * rng.Next()) + rng.Next(), age = run % 1, a = rng.Next() * MathF.Tau + MathF.Floor(run) * 2.4f, h = 0.3f + 0.5f * rng.Next();
            Chip(Radial(a, h * BodyHeight, r), a, 0.35f, age * 0.95f, (0.075f + 0.05f * rng.Next()) * K * shown, rng.Next(), t);
        }
        if (t >= 1) return;
        for (int i = 0; i < 14; i++)
        {
            float a = rng.Next() * MathF.Tau, h = 0.25f + 0.55f * rng.Next();
            Chip(Radial(a, h * BodyHeight, r), a, 1.3f + rng.Next(), t, 0.11f * K, rng.Next(), t);
        }
    }

    /// <summary>Mảnh hộ thể dẹt, lộn vòng khi rơi, nguội dần từ đỏ rực.</summary>
    private void Chip(Vector3 from, float a, float speed, float age, float size, float seed, float t)
    {
        var p = from + Radial(a, 0.3f, speed) * age + Vector3.Down * (3.2f * age * age);
        if (p.Y < 0.01f) return;
        var spin = Basis.FromEuler(new Vector3(seed * 40 + t * 5, seed * 71 + t * 3, seed * 23));
        _shards.Emit(new Transform3D(spin * Basis.FromScale(new Vector3(size, size * 0.22f, size * 0.8f)), p), new Color(seed, 1.1f * (1 - Sat(age * 1.3f)) + 0.1f, 1, 0));
    }
}

/// <summary>Giảm công: chân khí tản khỏi người, từng vành khí xám tím trượt từ vai xuống đất và tan, khói nặng chìm theo.</summary>
public sealed class WeakenAfflictionPreset : AfflictionPreset
{
    private static readonly QiLook Ash = new(new("201c30"), new("5a5278"), new("a79dcc"));
    private readonly SolidBatch _bands;
    private readonly BillboardBatch _sink;
    private readonly SparkBatch _motes;

    public WeakenAfflictionPreset()
    {
        _bands = Qi(8, Ash, 0.38f, sweep: true, name: "Drain");
        _sink = Mist(14, new("3b3650"), new("8d84b0"));
        _motes = Dust(18);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 15);
        for (int i = 0; i < 4; i++)
        {
            float life = (t * 0.42f + i / 4f) % 1, fall = life * life * 0.4f + life * 0.6f, h = Mathf.Lerp(0.86f, 0.04f, fall);
            float radius = Cloak(h) + (0.05f + 0.2f * fall * fall) * K, fade = Smooth(life / 0.18f) * (1 - Smooth((life - 0.72f) / 0.28f));
            var tilt = new Basis(new Vector3(MathF.Cos(i * 1.9f), 0, MathF.Sin(i * 1.9f)), 0.22f * (1 - fall));
            for (int k = 0; k < 2; k++)
                Arc(_bands, new Vector3(0, h * BodyHeight, 0), tilt, -t * 1.6f + i * 1.3f + k * MathF.PI, -2.7f, radius, 0.06f * K, 0.6f * shown * fade, 0.15f + 0.4f * life, i * 0.23f + k * 0.11f);
        }
        for (int i = 0; i < Amount(13); i++)
        {
            float life = (t * (0.32f + 0.12f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau - life, h = 0.8f * (1 - life * life);
            _sink.Emit(Over(a, h, (0.1f + 0.25f * life * life) * K) + Vector3.Up * 0.08f, (0.38f + 0.36f * life) * K, 1, new Color(rng.Next(), 0.55f * shown * MathF.Sin(MathF.PI * life), life * 0.6f, 0));
        }
        var pale = new Color("8f82c8");
        for (int i = 0; i < Amount(16); i++)
        {
            float life = (t * (0.6f + 0.3f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau;
            _motes.Emit(Radial(a, BodyHeight * (0.85f - 0.8f * life * life), Cloak(0.5f) + (0.02f + 0.12f * rng.Next()) * K), Vector3.Down, 0.008f * K, (0.03f + 0.09f * life) * K, pale, shown * MathF.Sin(MathF.PI * life) * 0.9f);
        }
    }
}

/// <summary>Bất lợi khác: oan hồn lượn quanh người trong hắc khí, ma trơi tím chập chờn sát đất.</summary>
public sealed class CurseAfflictionPreset : AfflictionPreset
{
    private readonly SolidBatch _souls;
    private readonly BillboardBatch _dark, _fires;

    protected override float Outro => 0.7f;

    public CurseAfflictionPreset()
    {
        _dark = Mist(12, new("140c1e"), new("4a2a72"));
        _souls = Shaded(3, CorpseKit.WraithQuad, CorpseShaders.Wraith, "Souls", 1);
        _souls.Material.SetShaderParameter("core", new Color("c3a2ee"));
        _souls.Material.SetShaderParameter("body", new Color("5c3596"));
        _souls.Material.SetShaderParameter("deep", new Color("12081f"));
        _fires = Boards(7, CorpseShaders.Wisp, "GhostFire", 2).Tint(new("e6d2ff"), new("7a3fd0"), new("22083f"), 1.2f);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 16);
        float leave = Leaving(t);
        for (int i = 0; i < Amount(3); i++)
        {
            float ph = MathF.Tau * i / 3, seed = rng.Next();
            Vector3 P(float s)
            {
                float a = ph + s * 1.7f;
                return Radial(a, BodyHeight * (0.58f + 0.24f * MathF.Sin(s * 1.1f + i * 2.1f)) + leave * 0.6f, Cloak(0.55f) + (0.18f + 0.07f * MathF.Sin(s * 1.6f + i)) * K);
            }
            var at = P(t);
            CorpseKit.Wraith(_souls, at, P(t + 0.05f) - at, 0.95f * K * (0.3f + 0.7f * Smooth(t / 0.6f)), 0.4f * K, seed, 0.9f * Smooth(t / 0.3f), leave, 0.6f + Kick(t) * 0.4f);
        }
        for (int i = 0; i < Amount(11); i++)
        {
            float life = (t * 0.32f + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 0.7f;
            _dark.Emit(Over(a, 0.05f + 0.75f * life, (0.12f + 0.06f * life) * K), (0.42f + 0.36f * life) * K, 1, new Color(rng.Next(), 0.62f * shown * MathF.Sin(MathF.PI * life), life * 0.6f, 0));
        }
        for (int i = 0; i < Amount(6); i++)
        {
            float a = MathF.Tau * i / 6 + t * 0.5f, seed = rng.Next(), bob = 0.05f * MathF.Sin(t * 2.3f + i * 1.7f);
            float size = (0.24f + 0.1f * seed) * K * shown;
            _fires.Emit(Radial(a, (0.06f + bob) * K, Cloak(0) + (0.18f + 0.1f * seed) * K), size * 0.55f, size * 1.3f, new Color(seed, 0.9f * shown, 0.4f, 0));
        }
    }
}
