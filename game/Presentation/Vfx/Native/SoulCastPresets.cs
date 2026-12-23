using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Tà Linh Đại Pháp lúc gồng: các bóng hồn trồi từ đất quanh chỗ gọi, lượn vòng rồi bị hút về một điểm. Gắn vào người thi triển.</summary>
public sealed class SoulGatherPreset : GuPreset
{
    private const int Souls = 11;
    private readonly float _forward;
    private readonly SolidBatch _souls;
    private readonly BillboardBatch _mist;

    public SoulGatherPreset(float forward)
    {
        _forward = forward;
        _souls = Shaded(Souls, CorpseKit.WraithQuad, CorpseShaders.Wraith, "Souls", 2);
        _mist = Mist(20, CorpseLooks.VoidTint, CorpseLooks.VoidUnder);
    }

    public override float Life => 1.5f;

    protected override void Draw(float t)
    {
        var at = AheadOf(Root, _forward);
        KeepUpright();
        var ground = GroundNow(6, _forward + 2);
        at.Y = ground(at.X, at.Z);
        var rng = new VfxStream(Seed, 1);
        float full = Smooth(t / 1.5f);
        for (int i = 0; i < Souls; i++)
        {
            float phase = rng.Next(), k = (phase * 0.8f + t * (0.62f + 0.2f * rng.Next())) % 1, start = i * 2.4f, seed = rng.Next();
            Vector3 P(float u) => at + Radial(start + 3.4f * u, 0.1f + 1.5f * Smooth(u * 1.4f) - 0.3f * u, 2.1f * (1 - MathF.Pow(u, 1.6f)) + 0.05f);
            _souls.Material.SetShaderParameter("clock", t);
            CorpseKit.Wraith(_souls, P(k), P(k + 0.03f) - P(k), 1.35f * (0.6f + 0.4f * MathF.Sin(MathF.PI * k)), 0.62f, seed, 0.8f * Smooth(t / 0.3f) * Smooth(k / 0.15f), Smooth((k - 0.82f) / 0.18f), 0.4f + 0.6f * seed);
        }
        for (int i = 0; i < 20; i++)
        {
            float k = (i / 20f + t * 0.8f) % 1, a = i * 2.4f + 3 * k, r = 0.55f * (1 - 0.5f * k), size = 0.35f + 0.5f * full;
            _mist.Emit(at + Radial(a, 0.3f + 1.2f * k, r), size, size, new Color(i * 0.31f % 1, 0.7f * full * MathF.Sin(MathF.PI * k), 0.3f, 0));
        }
    }

    /// <summary>Điểm cách người thi triển forward mét về phía trước mặt (toạ độ hiệu ứng sau khi giữ thẳng đứng).</summary>
    internal static Vector3 AheadOf(Node3D root, float forward)
    {
        for (Node? n = root.GetParent(); n != null; n = n.GetParent())
            if (n is Node3D body and not Vfx.Mdx.MdxEffect && n.GetParent() is Node3D and not Vfx.Mdx.MdxEffect)
            {
                var d = body.GlobalBasis.X;
                d.Y = 0;
                if (d.LengthSquared() > 1e-4f) return d.Normalized() * forward;
            }
        return Vector3.Right * forward;
    }
}

/// <summary>Oán Hồn hiện hình: lá bùa cháy, bầy hồn chập vào nhau thành thân, khói đen tản ra sát đất.</summary>
public sealed class SoulArrivePreset : GuPreset
{
    private readonly SolidBatch _souls, _paper;
    private readonly BillboardBatch _mist, _flames;
    private readonly OmniLight3D? _light;

    public SoulArrivePreset()
    {
        _souls = Shaded(10, CorpseKit.WraithQuad, CorpseShaders.Wraith, "Souls", 2);
        _paper = Shaded(1, CorpseKit.Paper, CorpseShaders.Talisman, "Talisman", 3);
        _mist = Mist(40, CorpseLooks.VoidTint, CorpseLooks.VoidUnder);
        _flames = Boards(8, CorpseShaders.Wisp, "Flames", 2).Ghostly(1.4f);
        _light = AddLight(CorpseLooks.GhostLight, 4.5f);
    }

    public override float Life => 1.5f;

    protected override void Draw(float t)
    {
        var ground = GroundNow(6, 2.6f);
        float close = Smooth(t / 0.42f), out_ = Smooth((t - 0.3f) / 1.1f);
        for (int i = 0; i < 10; i++)
        {
            float a = i * MathF.Tau / 10 + 1.8f * close, r = 1.7f * (1 - close) + 0.05f;
            var p = Radial(a, 0.4f + 0.22f * i % 1.4f + 0.3f, r);
            CorpseKit.Wraith(_souls, p, -p with { Y = 0.15f }, 1.5f, 0.75f, i * 0.137f, 0.9f * Smooth(t / 0.06f), Smooth((t - 0.3f) / 0.25f), 0.9f);
        }
        CorpseKit.Talisman(_paper, new Vector3(0, 2.35f, 0), 0.5f + t * 2, 0.6f, Smooth(t / 0.05f), Sat(t / 0.5f), 1);
        for (int i = 0; i < 40; i++)
        {
            float a = i * 2.4f, seed = i * 0.37f % 1, low = i % 2, size = 0.65f + 0.9f * out_;
            float r = low > 0 ? 0.3f + 1.9f * out_ * (0.5f + 0.5f * seed) : 0.35f + 0.3f * out_, x = MathF.Cos(a) * r, z = MathF.Sin(a) * r;
            float h = low > 0 ? 0.2f + 0.2f * seed : 0.3f + 1.6f * seed + 0.4f * out_;
            _mist.Emit(new Vector3(x, ground(x, z) + h, z), size, size, new Color(seed, 0.85f * Smooth((t - 0.1f) / 0.15f) * (1 - out_), out_, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float k = Sat((t - 0.25f - 0.04f * i) / 0.6f), s = 0.35f * MathF.Sin(MathF.PI * k);
            _flames.Emit(Radial(i * 0.8f, 0.25f + 1.3f * k, 0.45f), s, s * 2, new Color(i * 0.17f % 1, 0.8f, 0.3f, 0));
        }
        if (_light != null) { _light.Position = Vector3.Up * 1.3f; _light.LightEnergy = 1.5f * Smooth((t - 0.2f) / 0.15f) * (1 - Smooth((t - 0.4f) / 0.6f)); }
    }
}

/// <summary>Đòn của Oán Hồn: bầy bóng hồn lao xuyên qua từng người trúng; đợt sau từ hướng ngược lại. Phủ đúng vùng của đòn.</summary>
public sealed class SoulSwarmPreset : PetStrikePreset
{
    private const int PerVictim = 3, Loose = 7;
    private readonly SolidBatch _souls;
    private readonly BillboardBatch _mist;

    public SoulSwarmPreset() : base(WaveRadius("n003"))
    {
        _souls = Shaded(MaxVictims * PerVictim + Loose, CorpseKit.WraithQuad, CorpseShaders.Wraith, "Souls", 2);
        _mist = Mist(30, CorpseLooks.VoidTint, CorpseLooks.VoidUnder);
    }

    public override float Life => 0.62f;

    protected override void DrawBlow(float t)
    {
        float turn = Heading + (Blow.Wave % 2 == 0 && Blow.Turn % 2 == 0 ? 0 : MathF.PI);
        var rng = new VfxStream(Seed, 1);
        void Fly(Vector3 through, float a, float late, float size, float seed)
        {
            float k = (t - late) / 0.42f;
            if (k is <= 0 or >= 1) return;
            var d = Radial(a, 0, 1);
            Vector3 P(float u) => through + d * (Radius * 0.85f * (2 * u - 1)) + Vector3.Up * (0.5f * (2 * u - 1) * (2 * u - 1) + 0.12f * MathF.Sin(u * 9 + seed * 20));
            CorpseKit.Wraith(_souls, P(k), P(k + 0.02f) - P(k), 1.9f * size, 0.85f * size, seed, 0.95f * Smooth(k / 0.12f), Smooth((k - 0.66f) / 0.34f), 1);
        }
        int slot = 0;
        foreach (var v in Victims)
        {
            for (int i = 0; i < PerVictim; i++) Fly(v.Feet + Vector3.Up * v.Chest, turn + (i - 1) * 0.5f + 0.15f * rng.Next(), 0.05f * i + 0.02f * slot, 1 - 0.12f * i, rng.Next());
            float hit = (t - 0.2f) / 0.34f;
            for (int i = 0; i < 3 && hit is > 0 and < 1; i++)
                _mist.Emit(v.Feet + Vector3.Up * v.Chest + Radial(i * 2.1f, 0.1f * i, 0.3f + 0.35f * hit), 0.6f + 0.5f * hit, 0.6f + 0.5f * hit, new Color(i * 0.3f, 0.75f * (1 - hit), hit, 0));
            slot++;
        }
        for (int i = 0; i < Loose; i++)
        {
            float off = (i + 0.5f) / Loose * 2 - 1;
            var side = Radial(turn + MathF.PI / 2, 0, off * Radius * 0.72f);
            Fly(side + Vector3.Up * (0.7f + 0.8f * rng.Next()), turn + 0.2f * (rng.Next() - 0.5f), 0.1f * rng.Next(), 0.75f, rng.Next());
        }
    }
}
