using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

// Short, body-sized accents. No ground explosion on movement or guard activation.
public sealed class EmberMotionPreset : EmberPreset
{
    public enum Style { Leap, Rush, Spark, Reverse, Crest }
    private readonly Style _style;
    private readonly SolidBatch _ribbons;
    public EmberMotionPreset(Style style) : base(36)
    {
        _style = style;
        _ribbons = Qi(6, style == Style.Leap
            ? new QiLook(new("644d47"), new("f6ae65"), new("ffffdf")) : Copper, .21f, sweep: true);
    }

    public override float Life => _style switch
    {
        Style.Spark => .28f, Style.Leap => .41f, Style.Rush => .35f, _ => .64f
    };

    protected override void Draw(float t)
    {
        if (_style == Style.Crest)
        {
            // The crest travels with the sweep and disappears with its projectile.
            Arc(_ribbons, Vector3.Up * .39f + Vector3.Left * 2.34f, Basis.Identity, 0, MathF.PI,
                2.34375f, .45f, 1, 0, .58f);
            return;
        }
        float k = Sat(t / Life), envelope = 1 - Smooth((k - .35f) / .65f);
        bool reverse = _style == Style.Reverse, spark = _style == Style.Spark;
        float radius = reverse ? 1.78f - k : spark ? .42f : .69f;
        for (int i = -1; i <= 1; i += 2)
        {
            var tilt = new Basis(Vector3.Right, i * (reverse ? .77f : .38f));
            float h = spark ? .03f : reverse ? 1.1f : .31f + k * .51f;
            Arc(_ribbons, Vector3.Up * h, tilt, k * 5 + i * 1.57f, i * 3.2f, radius, .15f, envelope, k * .4f, .48f);
            if (_style == Style.Rush)
                for (int j = 0; j < 9; j++)
                    Fire(new Vector3(i * .37f, j * .1f, -.14f * j), .47f, .96f - j * .08f, envelope, .11f * j);
        }
        Spray(t, Life, radius, spark ? .6f : 1.5f, 30);
    }
}
