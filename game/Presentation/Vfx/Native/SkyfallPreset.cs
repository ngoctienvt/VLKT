using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Eteru combat/meteor.js, SunneV, Apache-2.0. Adapt meteorPoint and plume
// timing for a vertical fall. The impact is a separate host strike.
public sealed class SkyfallPreset : NativePreset
{
    private readonly SolidBatch _rock;
    private readonly BillboardBatch _plume;
    private readonly SparkBatch _warning;
    private readonly NativePalette _p;
    private readonly float _delay;
    private readonly bool _ice;

    public SkyfallPreset(float delay, bool ice = false)
    {
        _delay = delay;
        _ice = ice;
        _p = ice ? NativePalette.Water : NativePalette.Fire;
        _rock = AddSolids(1, ice ? ElementMeshes.Spike : ElementMeshes.Rock, ice ? MobBoltPreset.Ice : SolidLook.Stone, "Meteor", false);
        _plume = AddBillboards(7, ElementShaders.Flame, "Mantle", 1);
        _plume.Material.SetShaderParameter("core", _p.Core);
        _plume.Material.SetShaderParameter("body", _p.Edge);
        _plume.Material.SetShaderParameter("tip", _p.Body);
        _warning = AddSparks(34);
    }

    public override float Life => _delay + 0.1f;
    public override void Tick(float t)
    {
        float u = Sat(t / _delay), f = u * (0.16f + 0.84f * u);
        float gain = Smooth(u * 5) * (1 - Smooth((t - _delay) / 0.1f));
        var at = Vector3.Up * (0.4f + (1 - f) * 7.5f);
        _rock.Clear();
        var b = _ice ? new Basis(Vector3.Right, MathF.PI).Scaled(new Vector3(1.9f, 1.8f, 1.9f)) :
            Basis.FromEuler(new Vector3(t * 6, Seed % 13, t * 3)).Scaled(Vector3.One * 1.25f);
        _rock.Emit(new Transform3D(b.Scaled(Vector3.One * gain), at + (_ice ? Vector3.Up * 1.5f : Vector3.Zero)), new Color(0.3f, gain, 1, 0));
        _rock.Flush();
        _plume.Clear();
        _plume.Material.SetShaderParameter("clock", t);
        for (int i = 0; i < 7; ++i)
        {
            float a = i * 2.4f + t * 4;
            var offset = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * 0.45f;
            _plume.Emit(at + offset, 0.84f, 1.4f + f * 2.5f, new Color(i / 7f, gain * 0.48f, u, 0));
        }
        _plume.Flush();
        _warning.Clear();
        for (int i = 0; i < Budget.Count(34); ++i)
        {
            float a = i * 2.39996f;
            var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            _warning.Emit(dir * (3.05f - f * (i % 3)) + Vector3.Up * 0.08f,
                dir, 0.03f, 0.23f, _p.Edge, 1.6f * gain);
        }
        _warning.Flush();
    }
}
