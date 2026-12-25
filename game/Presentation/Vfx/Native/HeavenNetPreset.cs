using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Thiên La Liên Châu Võng: tấm lưới dây bện bung trên cao, chụp xuống phủ vùng trói, mép neo bằng cọc thép; mắt lưới có hạt châu.
/// Dây có bề dày thật, võng theo trọng lượng và phập phồng vì người bên dưới giãy.
/// </summary>
public sealed class HeavenNetPreset : GuPreset
{
    protected override float Fleck => 0;
    private const int Spokes = 16, Hoops = 6;
    private const float Drop = 0.42f, Outro = 0.6f;
    private readonly float _radius;
    private readonly SolidBatch _cord, _bead, _peg, _front, _rays;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _sparks;
    private float _ended = -1;

    public HeavenNetPreset(float radius)
    {
        _radius = radius;
        var c = SectTone.Venom;
        _cord = Solids(Spokes * Hoops * 2, new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 1, RadialSegments = 6, Rings = 1 },
            new(new("b3a67c"), new("6d6040"), new("a8d890"), 0f, 0.8f, 9f), "Cords");
        _bead = Solids(Spokes * Hoops, new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 10, Rings = 6 }, new(new("7fd88a"), new("2f7a48"), new("f0ffe0"), 0.4f, 0.15f, 4f), "Beads");
        _peg = Solids(Spokes, ElementMeshes.Spike, new(new("8f9a9e"), new("4a5254"), new("d8ffe0"), 0.85f, 0.25f, 4f), "Pegs");
        _front = Qi(8, c.Qi, 0.08f, name: "Front");
        _rays = Beams(18, c.Mid, c.High);
        _mist = Mist(10, c.Mist, c.High);
        _sparks = Dust(70);
    }

    public override bool FadesItself => true;
    public override float Life => _ended >= 0 ? _ended + Outro : Math.Max(Hold, 1.6f);
    public override void EndEarly(float t) { if (_ended < 0) _ended = t; }

    protected override void Draw(float t)
    {
        float open = 1 - MathF.Pow(1 - Sat(t / 0.3f), 3), fall = Sat((t - 0.12f) / Drop), land = t - 0.12f - Drop;
        float gone = Smooth((t - (Life - Outro)) / Outro), shown = Smooth(t / 0.1f) * (1 - gone);
        Vector3 Knot(int ring, int spoke)
        {
            float k = ring / (float)Hoops, a = spoke * MathF.Tau / Spokes + 0.04f * MathF.Sin(ring * 3.1f + spoke), r = _radius * k * (0.25f + 0.75f * open);
            float heave = land > 0 ? 0.13f * MathF.Sin(t * 5 + spoke * 1.9f + ring * 2.3f) * (1 - k) : 0;
            float rest = 1.75f * (1 - k * k) + 0.06f + heave + 0.25f * MathF.Sin(spoke * 2.6f + ring) * k * (1 - k);
            float sky = 6.2f - 1.3f * k * k;
            return Radial(a, Mathf.Lerp(sky, rest, fall * fall) - 0.6f * gone * rest, r);
        }
        float glow = 0.25f + (land > 0 ? 1.1f * MathF.Exp(-3.5f * land) : 0.4f);
        for (int s = 0; s < Spokes; s++)
        {
            for (int h = 1; h <= Hoops; h++)
            {
                var at = Knot(h, s);
                Cord(Knot(h - 1, s), at, glow, shown, s * 0.13f + h);
                Cord(at, Knot(h, (s + 1) % Spokes), glow, shown, s * 0.31f + h);
                _bead.Emit(new Transform3D(Basis.Identity.Scaled(Vector3.One * shown), at), new Color(s * 0.1f, 0.5f * glow, 1, 0));
            }
            float bite = Smooth((land + 0.05f) / 0.12f);
            var foot = Radial(s * MathF.Tau / Spokes, 0, _radius);
            _peg.Emit(new Transform3D(Basis.FromScale(new Vector3(0.16f, -0.9f, 0.16f)), foot + Vector3.Up * (0.75f + 4 * (1 - bite) - 0.8f * gone)), new Color(s * 0.2f, glow, bite * shown, 0));
        }
        if (land <= 0) return;
        float push = 1 - MathF.Exp(-6 * land), rest01 = 1 - Smooth(land / 0.8f);
        for (int i = 0; i < 8; i++)
            Arc(_front, Vector3.Up * 0.3f, new Basis(new Vector3(MathF.Cos(i * 2f), 0, MathF.Sin(i * 2f)), 0.04f), i * MathF.Tau / 8, 0.9f, _radius * push, 0.3f, 0.7f * rest01, 0.3f, i * 0.17f);
        Radiate(_rays, Vector3.Up * 0.5f, _radius, 18, land / 0.45f, 0.4f, 0.6f, 3);
        Billow(_mist, 2, _radius, 10, land, 1.3f, 2.2f, 0.32f, 7);
        var rng = new VfxStream(Seed, 651);
        for (int i = 0, n = Budget.Count(70); i < n; i++)
        {
            float k = (rng.Next() + t * 0.35f) % 1, a = rng.Next() * MathF.Tau, r = _radius * MathF.Sqrt(rng.Next());
            _sparks.Emit(Radial(a, 0.1f + 1.8f * k, r), Vector3.Up, 0.02f, 0.1f, SectTone.Venom.SparkB, 1.3f * shown * MathF.Sin(k * MathF.PI));
        }
    }

    private void Cord(Vector3 from, Vector3 to, float glow, float shown, float seed)
    {
        var d = to - from;
        float len = d.Length();
        if (len < 0.01f) return;
        var y = d / len;
        var x = y.Cross(Mathf.Abs(y.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized();
        _cord.Emit(new Transform3D(new Basis(x * shown, d, x.Cross(y) * shown), (from + to) / 2), new Color(seed % 1, 0.4f * glow, 1, 0));
    }
}
