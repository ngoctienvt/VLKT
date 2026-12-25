using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Ngọc Long Xuyên Nguyệt: rồng băng thân uốn lượn lao thẳng, kéo theo hơi lạnh, mảnh băng và cánh hoa.</summary>
public sealed class JadeDragonPreset : TravelPreset
{
    protected override float Fleck => 0;
    private static readonly DragonLook Ice = new(new("5f9fc4"), new("f4fdff"), new("a6e2ff"), 0.34f, 0.35f);
    private readonly SolidBatch _dragon, _tails, _fans;
    private readonly MotifLot _shards, _petals;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _sparks;

    public JadeDragonPreset() : base(0.5f)
    {
        _dragon = DragonBody.Batch(Root, 1, Ice, 5.4f, 1.35f, 0.55f);
        Track(_dragon);
        _tails = Tails(2, SectTone.Frost.Mid, SectTone.Frost.High);
        _fans = Qi(3, SectTone.Frost.Qi, 0.2f, name: "Pressure");
        _shards = Motifs(Motif.Ice, SectTone.Frost, 5);
        _petals = Motifs(Motif.Petal, SectTone.Blossom, 5);
        _mist = Mist(8, SectTone.Frost.Mist, SectTone.Frost.High);
        _sparks = Dust(50);
        if (AddLight(SectTone.Frost.Mid, 6) is { } lamp) lamp.LightEnergy = 1.1f;
    }

    protected override void Fly(float t, float gain)
    {
        _dragon.Emit(new Transform3D(Basis.Identity, new Vector3(0.6f, 1.25f, 0)), new Color(Seed % 7 * 0.14f, 0.9f, gain, 0));
        var rng = new VfxStream(Seed, 661);
        for (int i = 0; i < 2; i++)
        {
            float a = i * 3.14f + t * 6, r = 0.55f + 0.6f * rng.Next();
            Trail(_tails, new Vector3(-0.4f - rng.Next(), 1.25f + r * 0.7f * Mathf.Sin(a), r * Mathf.Cos(a)), Vector3.Right, Mathf.Min(Travelled + 0.3f, 3.6f), 0.26f, 0.5f * gain);
        }
        for (int i = 0; i < 3; i++)
            Arc(_fans, new Vector3(0.1f, 1.25f, 0), new Basis(Vector3.Right, (i - 1) * 1.1f), 0, 1.6f, 1.1f, 0.2f, 0.4f * gain, 0.25f, i * 0.2f);
        for (int i = 0; i < 5; i++)
        {
            float k = (rng.Next() + t * 1.1f) % 1, s = rng.Next(), a = rng.Next() * Mathf.Tau + t * 5, back = 5.5f * k;
            if (back > Travelled + 0.3f) continue;
            var at = new Vector3(-back, 1.2f + (0.5f + 0.5f * k) * Mathf.Sin(a), (0.6f + 0.7f * k) * Mathf.Cos(a));
            _shards.Put(at, new Vector3(1, 0.4f * Mathf.Sin(a), 0.4f * Mathf.Cos(a)), 0.3f + 0.35f * s, s, 0.8f, gain * Smooth((1 - k) * 4), a);
            _petals.Put(at + new Vector3(-0.4f, 0.3f * Mathf.Cos(a), 0.2f), new Vector3(Mathf.Sin(s * 40 + t * 6), 0.4f, Mathf.Cos(s * 30 + t * 6)), 0.26f, s, 1, gain * Smooth((1 - k) * 4), s * 7 + t * 4);
        }
        for (int i = 0; i < 8; i++)
        {
            float k = (rng.Next() + t) % 1;
            if (5 * k < Travelled) _mist.Emit(new Vector3(-5 * k, 0.6f, (rng.Next() - 0.5f) * 1.6f), 1.1f + k, 1, new Color(i * 0.2f, 0.28f * gain * (1 - k), k, 0));
        }
        for (int i = 0, n = Budget.Count(50); i < n; i++)
        {
            float k = (rng.Next() + t * 1.4f) % 1;
            if (6 * k < Travelled) _sparks.Emit(new Vector3(-6 * k, 1.2f + (rng.Next() - 0.5f) * 1.6f, (rng.Next() - 0.5f) * 2), Vector3.Right, 0.02f, 0.13f, SectTone.Frost.SparkA, 1.8f * (1 - k) * gain);
        }
    }
}
