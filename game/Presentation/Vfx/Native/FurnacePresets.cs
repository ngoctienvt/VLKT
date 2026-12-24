using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

// Eteru (Apache-2.0) combat/furrows, combat/crater, blocks/ground/fractureDebris.
// Detached chips, an incandescent seam and colder basalt edges share the same footprint.
public sealed class FurnacePreset : EmberPreset
{
    public enum Shape { Fault, Landing, Fracture, Sun }
    private readonly Shape _shape;
    private readonly SolidBatch _stone, _rifts;
    private readonly BillboardBatch _ash;
    private static readonly SolidLook Basalt = new(new("211d26"), new("573631"), new("ff5a0b"), .32f, .61f, 5f);

    public FurnacePreset(Shape shape) : base(104)
    {
        _shape = shape;
        _stone = Solids(60, ElementMeshes.Rock, Basalt, "Basalt");
        _rifts = Threads(96, new("c43105"), new("ffdf74"), "Fissures");
        _ash = Mist(18, new("39303b"), new("ff7425"));
    }

    public override float Life => _shape == Shape.Fault ? 1.04f : 1.2f;

    protected override void Draw(float t)
    {
        if (_shape == Shape.Fault) { Plough(t); return; }
        bool crush = _shape == Shape.Fracture, sun = _shape == Shape.Sun;
        float r = crush ? 3.90625f : sun ? 4.375f : 4.6875f;
        float heat = 1 - Smooth((t - .13f) / .64f), open = Smooth(t / .115f);
        float glow = open * heat;
        int count = crush ? 12 : sun ? 9 : 6;
        for (int i = 0; i < count; i++)
        {
            float a = MathF.Tau * (i + .17f * MathF.Sin(i * 9) + .06f * MathF.Sin(i * 3.7f)) / count;
            var prev = Floor(a, .04f);
            for (int j = 1; j <= 6; j++)
            {
                float k = j / 6f;
                float angle = a + (crush ? .24f * MathF.Sin(i * 5 + j * 4) : (sun ? .83f : -.46f) * k)
                    + .08f * MathF.Sin(i * 2.7f + j * 1.9f);
                var p = Floor(angle, r * k * open);
                if (glow > .01f)
                    Thread(_rifts, prev, p, (.115f - .079f * k) * glow, heat, k, heat);
                prev = p;
                float size = (.8f + .22f * MathF.Sin(j * 8 + i)) * glow;
                if (sun || !crush || j == 2)
                    Fire(p, size, size * (sun ? 3.6f - 2.8f * k : 1.8f * k), heat, i * .31f + k);
            }
            float u = Sat(t * (1.06f + .21f * MathF.Cos(i)));
            float puff = (.55f + u * 1.65f);
            if (u < 1) _ash.Emit(Floor(a, r * (.5f + u * .35f)) + Vector3.Up * u, puff, puff,
                new Color(i * .17f % 1, (crush ? .76f : .35f) * (1 - u), u, 0));
            for (int j = 0; j < (crush ? 4 : 2); j++)
            {
                float seed = (i * .318f + j * .71f) % 1;
                float age = Sat((t - .04f * j) * (1.15f + seed));
                float h = 4 * age * (1 - age);
                var p = Floor(a + .11f * j, r * (.12f + .83f * age));
                float size = (crush ? .29f + .54f * seed : .18f) * h;
                if (size > .01f)
                    _stone.Emit(Tumble(p + Vector3.Up * h * (.45f + 2 * seed), size, seed, t, 6), new Color(seed, heat, 1, 0));
            }
        }
        Spray(t, .89f, r, sun ? 4 : 2, 90);
    }

    // The sweep node travels along local +X. Evaluate the moving wake on the current terrain.
    private void Plough(float t)
    {
        float power = Smooth(t / .05f);
        var floor = GroundNow(5, 3);
        for (int i = 0; i < 23; i++)
        {
            float z = (i / 11f - 1) * 2.34375f;
            float k = MathF.Abs(z) / 2.34375f;
            float x = -.86f * k * k;
            var p = new Vector3(x, floor(x, z), z);
            float h = (.45f + (1 - k) * 1.9f) * (.87f + .17f * MathF.Sin(t * 22 + i * 2)) * power;
            Fire(p, .61f, h, .94f, i * .19f);
            float u = (i * .689f + t * 2.5f) % 1;
            var at = p + new Vector3(-2.1f * u, 4 * u * (1 - u) * (.5f + .48f * k), 0);
            _stone.Emit(Tumble(at, .42f * (1 - u), i * .7f, t, 9), new Color(u, 1 - u, 1, 0));
            Fire(at, .47f, 1 - u, .8f * (1 - u), u);
            if (i % 2 == 0)
                _ash.Emit(p + Vector3.Left * (1 + u), 1.2f, 1 + u, new Color(k, .5f * (1 - u), u, 0));
        }
    }
}

// Counter-rotating outer corona and a compact, rising solar core.
public sealed class SunPlumePreset : EmberPreset
{
    private readonly SolidBatch _shells, _corona;
    public SunPlumePreset() : base(48)
    {
        _shells = Shaded(5, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "SolarPlume", 1);
        _corona = Qi(6, Copper, .24f, sweep: true);
    }
    public override float Life => 1.12f;
    protected override void Draw(float t)
    {
        float u = Smooth(t / .18f), power = u * (1 - Smooth((t - .16f) / .84f));
        if (power < .01f) return;
        for (int i = 0; i < 5; i++)
        {
            float w = (.49f + .34f * i) * power;
            _shells.Emit(new Transform3D(Basis.FromScale(new(w, (5.6f - .73f * i) * MathF.Sqrt(power), w)), Vector3.Zero),
                new Color(.19f * i, .87f * power, t + .61f * i, i % 2 == 0 ? 5 : -4));
        }
        for (int i = 0; i < 3; i++)
            Arc(_corona, Vector3.Up * (.69f + 1.6f * t), new Basis(Vector3.Right, .24f),
                i * 2.094f + t * 8, 2.05f, (1.65f + t) * u, .28f, power, 0, i * .3f);
        Spray(t, Life, 2.4f, 5.6f, 44);
    }
}
