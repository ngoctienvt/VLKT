using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Eteru (Apache-2.0), blocks/combat/ribbonSlash and blocks/duel/infernoPlume.
// The blade edge and the cooling trail share a clock, even when the lab slows time.
public abstract class EmberPreset : GuPreset
{
    protected static readonly QiLook Copper = new(new("600c04"), new("fb5011"), new("fff5ad"));
    protected readonly SparkBatch Coals;
    private readonly BillboardBatch _flames;
    private Func<float, float, float>? _ground;

    protected EmberPreset(int count)
    {
        Coals = Dust(count);
        _flames = Boards(count, ElementShaders.Flame, "Tongues", 2);
    }

    protected Vector3 Floor(float angle, float radius)
    {
        var p = Radial(angle, 0, radius);
        _ground ??= GroundNow(12, 5);
        p.Y = _ground(p.X, p.Z) + 0.045f;
        return p;
    }

    protected void Fire(Vector3 p, float width, float height, float intensity, float seed)
    {
        if (height > .015f && intensity > .01f)
            _flames.Emit(p, width, height, new Color(seed % 1, intensity, .28f, 0));
    }

    protected void Spray(float age, float duration, float radius, float lift, int count, int salt = 0)
    {
        if (age < 0 || age >= duration) return;
        for (int i = 0; i < Budget.Count(count); i++)
        {
            var rng = new VfxStream(Seed, salt + i);
            float u = age / duration * (1 + rng.Next() * .65f);
            if (u >= 1) continue;
            float a = rng.Next() * MathF.Tau, r = radius * (.32f + .68f * rng.Next());
            float h = lift * (.2f + .8f * rng.Next());
            var p = Radial(a, .15f + h * u * (2 - u), r * u);
            Coals.Emit(p, Radial(a, 2 * h * (1 - u), r).Normalized(), .024f * (1 - u),
                (.07f + rng.Next() * .27f) * (1 - u), new Color("ffb638"), 1.7f * (1 - u));
        }
    }
}

public sealed class EmberBladePreset : EmberPreset
{
    private readonly SolidBatch _edge;
    private readonly bool _spin;
    public EmberBladePreset(bool spin) : base(96)
    {
        _spin = spin;
        _edge = Qi(10, Copper, .31f, sweep: true, name: "TemperedEdge");
    }

    public override float Life => _spin ? 1.09f : .95f;

    protected override void Draw(float t)
    {
        if (_spin)
        {
            // Five passes, opening into an outward fan on the knockback beat.
            const float radius = 4.375f;
            float a = -t * MathF.Tau / .25f;
            float on = Smooth(t / .10f) * (1 - Smooth((t - .625f) / .23f));
            for (int j = 0; j < 2; j++)
            {
                float phase = a + j * MathF.PI;
                var tilt = new Basis(Vector3.Right, j == 0 ? .13f : -.17f);
                Arc(_edge, Vector3.Up * .96f, tilt, phase, -2.98f, radius, .45f, on, 0, j * .71f);
                Arc(_edge, Vector3.Up * .86f, tilt, phase + .45f, -2.4f, radius * .78f, .23f, .65f * on, 0, .3f);
                for (int i = 0; i < 16; i++)
                {
                    float k = i / 16f;
                    Fire(Floor(phase + k * 2.8f, radius * (.9f - k * .28f)), .74f,
                        (1 - k) * (1.4f + .4f * MathF.Sin(8 * i + t * 15)), on * .64f, k);
                }
            }
            for (int j = 1; j <= 5; j++)
                Spray(t - j * .125f, .41f, radius, j == 5 ? 2.6f : 1.1f, 18, j * 41);
            return;
        }

        // Opposite inclinations make the second cut cross the cooling first edge.
        for (int i = 0; i < 2; i++)
        {
            float age = t - .25f * (i + 1), side = i == 0 ? 1 : -1;
            if (age < -.16f || age > .44f) continue;
            float u = Smooth((age + .16f) / .24f), fade = Smooth((age - .04f) / .29f);
            float angle = side * (u * 2.55f - 1.6f) + i * MathF.PI;
            var tilt = new Basis(Vector3.Right, .56f * side);
            for (int j = 0; j < 3; j++)
                Arc(_edge, Vector3.Up * (1.04f + .09f * j), tilt, angle - side * j * .14f,
                    side * 4.24f, 2.34375f - j * .24f, .34f, u * (1 - .25f * j), fade, j * .28f);
            for (int j = 0; j < 20; j++)
            {
                float k = j / 20f;
                var p = tilt * Radial(angle - side * (k - .5f) * 4, 0, 2.02f) + Vector3.Up * 1.04f;
                Fire(p, .5f, .35f + .48f * MathF.Sin(k * MathF.PI), .6f * u * (1 - fade), k);
            }
            Spray(age, .43f, 2.34f, 2.2f, 42, 100 * i);
        }
    }
}

// A narrow jet rooted on the actual victim. Each damage tick creates one jet.
public sealed class BrandPreset : EmberPreset
{
    private readonly SolidBatch _shells;
    public BrandPreset() : base(28) =>
        _shells = Shaded(3, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "Brand", 1);
    public override float Life => .86f;
    protected override void Draw(float t)
    {
        float power = Smooth(t / .07f) * (1 - Smooth((t - .13f) / .66f));
        for (int i = 0; i < 3; i++)
        {
            float w = (.26f + .16f * i) * power;
            if (w > .01f)
                _shells.Emit(new Transform3D(Basis.FromScale(new(w, (2.65f - .4f * i) * power, w)), Vector3.Zero),
                    new Color(.33f * i, power, t, i == 1 ? -5 : 5));
        }
        for (int i = 0; i < 7; i++)
        {
            var rng = new VfxStream(Seed, 410 + i);
            float angle = rng.Next() * MathF.Tau + t * (4.5f + rng.Next() * 2.5f);
            float radius = .24f + rng.Next() * .25f;
            Fire(Radial(angle, .05f, radius), .38f + rng.Next() * .32f,
                power * (1.0f + .7f * rng.Next()), power, rng.Next());
        }
        Spray(t, Life, .94f, 3.4f, 26);
    }
}
