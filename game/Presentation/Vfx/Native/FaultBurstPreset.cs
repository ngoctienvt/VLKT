using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

public enum FaultMaterial { Shale, Glacier, Magma, Fangs, Iron }

// Eteru, SunneV, Apache-2.0. ground/fractureDebris.js and elements/iceRibbons.js.
// Local Y is up. Instance batches replace the JS geometry tracker. Host supplies the centre.
public sealed class FaultBurstPreset : NativePreset
{
    private readonly FaultMaterial _kind;
    private readonly NativePalette _p;
    private readonly SolidBatch _teeth, _chips;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _sparks;
    private readonly SurfacePart? _wave;
    private readonly SolidBatch? _cracks;
    private readonly int _count, _bits;
    private readonly bool _small;

    public FaultBurstPreset(FaultMaterial kind, bool small = false)
    {
        _kind = kind;
        _small = small;
        _p = kind switch
        {
            FaultMaterial.Glacier => NativePalette.Thunder,
            FaultMaterial.Magma => NativePalette.Fire,
            FaultMaterial.Fangs => NativePalette.Water,
            FaultMaterial.Iron => NativePalette.Metal,
            _ => NativePalette.Earth
        };
        var (mesh, look) = kind switch
        {
            FaultMaterial.Glacier => (ElementMeshes.Spike, MobBoltPreset.Ice),
            FaultMaterial.Fangs => (GuMeshes.Talon, new SolidLook(new("e7e6c4"), new("7d9e98"), new("68cfde"), 0.2f, 0.45f, 3)),
            FaultMaterial.Magma => (ElementMeshes.Spike, new SolidLook(new("47211c"), new("1d1514"), new("ff6014"), 0.25f, 0.6f, 6)),
            FaultMaterial.Iron => (ElementMeshes.Spike, MobBoltPreset.Steel),
            _ => (ElementMeshes.Rock, SolidLook.Stone)
        };
        _count = small ? 3 : Math.Max(8, Budget.Count(kind == FaultMaterial.Iron ? 27 : 16));
        _bits = Budget.Count(small ? 7 : 28);
        _teeth = AddSolids(_count, mesh, look, "Fault", false);
        _chips = AddSolids(_bits, ElementMeshes.Rock, look, "Chips", false);
        _mist = AddSmoke(small ? 1 : 7, kind == FaultMaterial.Glacier ? new Color("9bcadf") : _p.Body, _p.Edge);
        _sparks = AddSparks(small ? 10 : 32);
        if (!small && kind is FaultMaterial.Shale or FaultMaterial.Magma or FaultMaterial.Glacier)
        {
            _cracks = AddShaded(1, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
            _cracks.Material.SetShaderParameter("heat", kind == FaultMaterial.Magma ? _p.Edge : _p.Light);
        }
        else if (!small) _wave = AddWave(_p, false);
    }

    public override float Life => _small ? 0.54f : 0.87f;

    public override void Tick(float t)
    {
        float phase = Sat(t / Life), fade = 1 - Smooth((phase - 0.5f) * 2);
        float trim = 1 / Math.Max(1, Root.GlobalBasis.Scale.X / 1.25f);
        if (_cracks != null)
        {
            _cracks.Clear();
            _cracks.Emit(new Transform3D(new Basis(Vector3.Up, Seed % 91), Vector3.Zero),
                new Color(Seed % 97, fade * 0.92f, phase, 0));
            _cracks.Flush();
        }
        _wave?.Set("age", t);
        _wave?.Show(3.125f * Smooth(t / 0.25f), 0.36f * fade);
        _mist.Clear();
        _mist.Material.SetShaderParameter("clock", t);
        _teeth.Clear();
        var rng = new VfxStream(Seed, 221);
        for (int i = 0; i < _count; ++i)
        {
            float a = (i + rng.Next() * 0.38f) * MathF.Tau / _count;
            float z = rng.Next(), w = rng.Next(), onset = 0.06f + rng.Next() * 0.16f;
            float thrust = Smooth((phase - onset) / (0.34f + 0.02f * z));
            float r = 3.125f * (0.25f + 0.67f * z);
            float height = (1.25f + 1.85f * w) * thrust * fade * trim;
            float width = (0.55f + 0.43f * z) * fade;
            float tilt = 0.12f + z * 0.32f;
            if (_small && _kind == FaultMaterial.Magma)
            {
                r *= 0.34f;
                height *= 1.6f;
                width *= 1.7f;
            }
            if (_kind == FaultMaterial.Fangs)
            {
                // Two opposed jaws closing on the host's impact point.
                a = (i % 2) * MathF.PI + ((float)i / _count - 0.5f) * 2.5f;
                r = 2.7f - 0.72f * thrust;
                tilt = -0.45f;
            }
            if (_kind == FaultMaterial.Iron)
            {
                height *= 0.85f;
                width *= 0.2f;
                tilt = -0.32f;
            }
            var pos = new Vector3(MathF.Cos(a), 0, -MathF.Sin(a)) * r;
            if (_kind == FaultMaterial.Iron) pos.Y = (1 - thrust) * 3.2f;
            if (_kind == FaultMaterial.Shale) pos.Y = height * 0.18f;
            var b = new Basis(Vector3.Up, a) * new Basis(Vector3.Forward, tilt);
            if (height > 0.005f)
                _teeth.Emit(new Transform3D(b.ScaledLocal(new Vector3(width, height, width)), pos),
                    new Color(z, fade * (_kind == FaultMaterial.Magma ? 2.2f : 0.5f), 1, 0));
            if (i < (_small ? 1 : 7))
                _mist.Emit(pos, 1.8f * (phase + 0.5f), 1 + phase, new Color(w, fade * 0.48f, phase, 0));
        }
        _teeth.Flush();
        _mist.Flush();

        _chips.Clear();
        var debris = new VfxStream(Seed, 223);
        for (int i = 0; i < _bits; ++i)
        {
            float a = debris.Next() * MathF.Tau, y = debris.Next(), z = debris.Next(), w = debris.Next();
            var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var p = dir * (1.12f * (0.2f + 0.8f * y)) + Vector3.Up * (0.15f + 0.4f * z);
            p += (dir + Vector3.Up * (0.7f + 0.9f * w)).Normalized() * (4.1f * (0.5f + 0.6f * z) * t);
            p.Y = Math.Max(0.08f, p.Y - 4.905f * t * t) * trim;
            float size = (0.12f + 0.15f * z) * (1 - Smooth((phase - 0.84f) / 0.16f)) * trim;
            var spin = new Basis(new Vector3(1, 2, 1).Normalized(), t * 8 * (0.5f + y));
            _chips.Emit(new Transform3D(spin.Scaled(Vector3.One * size), p), new Color(z, fade, 1, 0));
        }
        _chips.Flush();
        _sparks.Clear();
        StrikeAccents.ContactSparks(_sparks, Vector3.Up * 0.17f, t, trim * 1.4f, Budget.Count(_small ? 10 : 32), Seed, _p);
        _sparks.Flush();
    }
}
