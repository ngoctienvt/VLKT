using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

// Eteru (Apache-2.0), combat/groupWard and blocks/duel/twinVortex.
// Compact wards leave the face readable. A real Proc event drives the impact highlight.
public sealed class SolarWardPreset : BodyPreset
{
    public enum Form { Furnace, Jade, Sunrise, Dragon }
    private readonly Form _form;
    private readonly SolidBatch _veil, _metal, _filament;
    private readonly SparkBatch _dust;
    private readonly Color _light;

    public SolarWardPreset(Form form)
    {
        _form = form;
        var look = form switch
        {
            Form.Jade => new QiLook(new("024249"), new("10baa0"), new("c3fff1")),
            Form.Dragon => new QiLook(new("7e220e"), new("ff8424"), new("ffec9b")),
            _ => new QiLook(new("773502"), new("efa423"), new("fff8b2"))
        };
        _light = look.High;
        _veil = Qi(12, look, .24f, sweep: form != Form.Furnace, stand: form == Form.Furnace);
        _metal = Solids(24, form == Form.Jade ? ElementMeshes.Spike : ElementMeshes.Rock,
            new SolidLook(look.Shadow, look.Mid, look.High, .74f, .24f, 3f), "Enamel");
        _filament = Threads(48, look.Mid, look.High, "GoldWire");
        _dust = Dust(24);
    }

    protected override void DrawBody(float t, float shown)
    {
        if (shown < .01f) return;
        float flash = 1 - Smooth((t - ProcAt) / .44f);
        float h = BodyHeight, r = Girth(.52f) + h * (.24f + .08f * flash);
        float power = shown * (.81f + .19f * flash);
        var waist = Vector3.Up * (.48f * h);
        switch (_form)
        {
            case Form.Furnace:
                // Curved bronze ribs separated by slits of furnace light.
                for (int i = 0; i < 6; i++)
                {
                    float a = i * MathF.Tau / 6 + t * .54f;
                    Arc(_veil, waist, Basis.Identity, a, .89f, r, h * .62f, power, 0, i * .14f);
                    var prev = Radial(a, .18f * h, r * .67f);
                    for (int j = 1; j <= 6; j++)
                    {
                        float k = j / 6f;
                        var p = Radial(a, h * (.18f + k * .58f), r * (.67f + .36f * MathF.Sin(MathF.PI * k)));
                        Thread(_filament, prev, p, .023f, power, k, flash);
                        prev = p;
                    }
                    Gem(prev, .14f * shown, a, flash);
                }
                break;
            case Form.Jade:
                // A staggered parry of green crystal blades.
                for (int i = 0; i < 5; i++)
                {
                    float a = t * 1.6f + i * MathF.Tau / 5;
                    var basis = new Basis(Vector3.Up, -a) * new Basis(Vector3.Right, .54f);
                    var p = Radial(a, h * (.19f + .08f * MathF.Sin(a * 2)), r);
                    _metal.Emit(new Transform3D(basis.ScaledLocal(new Vector3(.39f, h * .62f, .68f) * shown), p),
                        new Color(i * .17f, .21f + flash, 1, 0));
                    Arc(_veil, waist, new Basis(Vector3.Right, .41f), a, 1.08f, r, .14f, power, 0, .17f * i);
                }
                break;
            case Form.Sunrise:
                // Inward stream on the one-second recovery cadence.
                for (int i = 0; i < 3; i++)
                {
                    float k = (t + i / 3f) % 1;
                    Arc(_veil, Vector3.Up * h * (.05f + .57f * k), Basis.Identity, t * 4 + i * 2.09f,
                        2.9f, r * (1.58f - .96f * k), .16f, power * MathF.Sin(k * MathF.PI), 0, k);
                }
                break;
            case Form.Dragon:
                var last = Vector3.Zero;
                for (int i = 0; i <= 24; i++)
                {
                    float k = i / 24f, a = t * 3 - k * 7.2f;
                    var p = Radial(a, h * (.83f - .68f * k + .06f * MathF.Sin(a * 2)), r * .96f);
                    if (i > 0) Thread(_filament, last, p, .083f * (1 - k), power, k, .64f);
                    if (i % 3 == 0) Gem(p, (i == 0 ? .31f : .16f) * (1 - k) * shown, a, .35f);
                    last = p;
                }
                break;
        }
        for (int i = 0; i < Amount(Budget.Count(22)); i++)
        {
            float k = (t * (_form == Form.Sunrise ? 1 : .53f) + i * .618f) % 1;
            float a = i * 2.4f + k * 1.9f;
            var p = Radial(a, k * h, r * (_form == Form.Sunrise ? 1.6f - k : 1));
            _dust.Emit(p, Vector3.Up, .018f, .078f, _light, power * MathF.Sin(k * MathF.PI));
        }
    }

    private void Gem(Vector3 p, float size, float a, float light)
    {
        if (size > .001f) _metal.Emit(Tumble(p, size, a, a), new Color(.41f, light, 1, 0));
    }
}
