using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Attach at the struck actor's chest, re-sample the distance during the pull.
// The links have the same mesh and alternating twist as ChainSealPreset.
public sealed class ChainPullPreset : GuPreset
{
    private readonly SolidBatch _links;
    private readonly SparkBatch _sparks;
    private const int Capacity = 40;

    public ChainPullPreset()
    {
        _links = Solids(Capacity, ElementMeshes.Link, SolidLook.GoldChain, "Lariat");
        _sparks = Dust(24);
    }

    public override float Life => 0.62f;

    protected override void Draw(float t)
    {
        KeepUpright();
        var hand = LocalOrigin(Vector3.Zero);
        float length = hand.Length();
        StrikeAccents.ContactSparks(_sparks, Vector3.Zero, t, 0.75f, Budget.Count(24), Seed, NativePalette.Metal);
        if (length < 0.05f) return;
        int count = Math.Clamp((int)MathF.Ceiling(length / 0.25f), 1, Capacity);
        var dir = hand / length;
        var side = (MathF.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up).Cross(dir).Normalized();
        var frame = new Basis(side, dir.Cross(side), dir);
        float fade = 1 - Smooth((t - 0.45f) / 0.17f);
        for (int i = 0; i < count; ++i)
        {
            float u = (i + 0.5f) / count;
            var p = hand * u + Vector3.Down * (MathF.Sin(u * MathF.PI) * 0.18f * (1 - Smooth(t * 6)));
            var b = frame * new Basis(Vector3.Back, i % 2 * MathF.PI / 2 + t * 3);
            float hot = Sat(1 - MathF.Abs(t * 2.8f - u) * 5);
            _links.Emit(new Transform3D(b.ScaledLocal(new Vector3(0.19f, 0.19f, length / count * 0.7f) * fade), p),
                new Color(u, 0.25f + hot, 1, 0));
        }
    }
}
