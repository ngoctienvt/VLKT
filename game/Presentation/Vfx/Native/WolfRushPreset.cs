using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Dương Gia Bôn Lang Thương: hồn sói của model gốc há miệng lao tới (giữ lưới và hoạt hoạ gốc, chất liệu mới), hai bên là mũi thương khí,
/// sau lưng là bờm gió, dưới chân đất đá bị cày lên.
/// </summary>
public sealed class WolfRushPreset : TravelPreset
{
    protected override float Fleck => 0;
    private static readonly SectTone Tone = SectTone.Spear;
    private readonly RelicPuppet _wolf;
    private readonly SolidBatch _mane, _fans, _rocks;
    private readonly MotifLot _spears;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;

    public WolfRushPreset() : base(0.5f)
    {
        _wolf = new RelicPuppet(Root, "DGT_bonlangthuong", new[] { 0, 2 }, new PuppetLook(new Color("5fcfe6"), 1.1f, Molten: 0.25f, Metal: 0f, Wash: new Color(0.5f, 0.85f, 0.95f, 0.3f)), clip: "Stand");
        _mane = Tails(18, Tone.Mid, Tone.High, "Mane");
        _fans = Qi(4, Tone.Qi, 0.2f, name: "Pressure");
        _rocks = Solids(14, ElementMeshes.Rock, SolidLook.Stone, "Rocks");
        _spears = Motifs(Motif.Spear, Tone, 2);
        _dust = Mist(8, Tone.Mist, Tone.High);
        _sparks = Dust(40);
        if (AddLight(Tone.Mid, 6) is { } lamp) lamp.LightEnergy = 1.0f;
    }

    protected override void Fly(float t, float gain)
    {
        // Đầu sói lao nhanh hơn thân: nhô thêm ra trước lúc mới bật, há miệng theo hoạt hoạ gốc.
        float lunge = 1 - MathF.Exp(-7 * t), size = 2.7f * (0.7f + 0.3f * lunge);
        _wolf.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * size), new Vector3(0.2f + 0.5f * lunge, 0.15f, 0));
        _wolf.Pose(t * 1.6f, 0.8f, gain, t);

        var rng = new VfxStream(Seed, 683);
        for (int i = 0; i < 18; i++)
        {
            float a = i * 2.4f, r = 0.5f + 0.75f * rng.Next(), wave = 0.12f * MathF.Sin(t * 13 + i);
            var head = new Vector3(0.1f - 0.8f * rng.Next(), 1.4f + (r + wave) * 0.8f * MathF.Sin(a), (r + wave) * MathF.Cos(a));
            Trail(_mane, head, new Vector3(1, 0.05f * MathF.Sin(a), 0), MathF.Min(Travelled + 0.4f, 2.2f + 1.6f * rng.Next()), 0.24f, 0.55f * gain);
        }
        for (int i = 0; i < 4; i++)
            Arc(_fans, new Vector3(0.9f, 1.3f, 0), new Basis(Vector3.Right, (i - 1.5f) * 0.75f), 0, 1.5f, 1.35f, 0.22f, 0.35f * gain, 0.25f, i * 0.19f);
        for (int i = -1; i <= 1; i += 2)
            _spears.Put(new Vector3(2.1f + 0.6f * lunge, 1.0f, i * 0.95f), new Vector3(1, 0.02f, -0.06f * i), 2.4f, i * 0.3f + 0.5f, 0.9f, gain, t * 9);
        for (int i = 0; i < 14; i++)
        {
            float k = (rng.Next() + t * 2.4f) % 1, side = rng.Next() * 2 - 1, back = MathF.Min(Travelled, 3.2f) * k;
            float s = (0.07f + 0.1f * rng.Next()) * gain * (1 - k);
            _rocks.Emit(new Transform3D(new Basis(new Vector3(side, 1, 0.3f).Normalized(), t * 9 + i).Scaled(Vector3.One * s), new Vector3(0.6f - back, 1.5f * k * (1 - k) * 2.2f, side * 1.1f)), new Color(0, 0, 1, 0));
        }
        for (int i = 0; i < 8; i++)
        {
            float k = (i * 0.125f + t * 1.5f) % 1;
            _dust.Emit(new Vector3(0.3f - MathF.Min(Travelled, 3.4f) * k, 0.35f + 0.4f * k, (rng.Next() - 0.5f) * 1.8f), 0.7f + 1.1f * k, 1, new Color(i * 0.13f, 0.34f * gain * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(40); i < n; i++)
        {
            float k = (rng.Next() + t * 2.2f) % 1, a = rng.Next() * MathF.Tau;
            _sparks.Emit(new Vector3(1.2f - 3.4f * k, 1.3f + 0.9f * MathF.Sin(a), 1.1f * MathF.Cos(a)), Vector3.Right, 0.018f, 0.16f, Tone.SparkB, 1.4f * gain * (1 - k));
        }
    }
}
