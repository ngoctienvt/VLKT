using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// SunneV / Eteru (Apache-2.0). Reuse the Trận Kỳ ports of waterSplash.js and
// infernoPlume.js for one strike. The renderer drives each pulse from the host.
public sealed class ElementBurstPreset : NativePreset
{
    private readonly NativePalette _p;
    private readonly SolidBatch _pieces;
    private readonly SolidBatch? _volume;
    private readonly SparkBatch _sparks;
    private readonly SurfacePart? _wave;
    private readonly OmniLight3D? _light;
    private readonly int _count;
    private readonly bool _fire, _water, _metal, _earth;

    // Scale in overrides is the strike radius divided by 3.125 m.
    public ElementBurstPreset(NativePalette p, bool clustered = false)
    {
        _p = p;
        _fire = p == NativePalette.Fire;
        _metal = p == NativePalette.Metal;
        _water = p == NativePalette.Water;
        _earth = p == NativePalette.Earth;
        // Dense volleys need one silhouette, not overlapping lights and shock fronts.
        if (!clustered) _wave = AddWave(p, false);
        _count = Budget.Count(clustered ? 3 : _water ? 48 : _metal ? 12 : 20);
        _sparks = AddSparks(clustered ? 12 : 44);
        if (!clustered) _light = AddLight(p.Light, 4f);
        var (mesh, look) = p switch
        {
            _ when _metal => (ElementMeshes.Sword, SolidLook.GoldSword),
            _ when _earth || _fire => (ElementMeshes.Rock, SolidLook.Stone),
            _ when _water => (ElementMeshes.Drop, SolidLook.WaterDrop),
            _ when p == NativePalette.Wood => (ElementMeshes.Leaf, SolidLook.LeafGreen),
            _ => (ElementMeshes.Spike, MobBoltPreset.Ice),
        };
        _pieces = AddSolids(_count, mesh, look, "Fragments", shadows: false);
        if (_water || _fire)
            _volume = AddShaded(3, ElementMeshes.Tube,
                _fire ? ElementVolumeShaders.FlameShell : ElementVolumeShaders.WaterCrown, "Plume", 1);
    }

    public override float Life => _wave == null ? 0.48f : 0.78f;

    public override void Tick(float t)
    {
        float phase = Sat(t / Life), env = 1 - Smooth((phase - 0.4f) / 0.6f);
        float rise = Smooth(t / 0.11f);
        float radius = 3.125f * (1 - MathF.Pow(1 - Sat(t / 0.36f), 3));
        _wave?.Set("age", t);
        // Large areas keep their full footprint, without towers of oversized debris.
        float trim = 1f / Math.Max(1f, Root.GlobalBasis.Scale.X / 1.5f);
        _wave?.Show(radius, 0.42f * env);
        if (_light != null) _light.LightEnergy = 2.1f * (1 - Smooth(t / 0.39f));
        _sparks.Clear();
        if (_wave != null) StrikeAccents.Needles(_sparks, Vector3.Up * 0.18f, t, 0.8f * trim, Budget.Count(10), Seed, _p);
        StrikeAccents.ContactSparks(_sparks, Vector3.Zero, t, 1.25f * trim, Budget.Count(_wave == null ? 12 : 32), Seed, _p);
        _sparks.Flush();

        if (_volume != null)
        {
            _volume.Clear();
            float seed = Seed % 89 / 89f;
            if (_water)
            {
                // Expanding fluted crown. Keep foam inside the outer shock front.
                _volume.Emit(new Transform3D(Basis.FromScale(new Vector3(2.4f, 2.3f, 2.4f)), Vector3.Zero),
                    new Color(seed, env, phase, 9));
                _volume.Emit(new Transform3D(Basis.FromScale(new Vector3(1.2f, 3.1f, 1.2f)), Vector3.Zero),
                    new Color(1 - seed, env, Sat(phase * 1.4f), 6));
            }
            else
            {
                for (int i = 0; i < (Budget.Detail < 1 ? 2 : 3); i++)
                {
                    float width = (1 + 0.47f * i) * (0.55f + 0.45f * rise);
                    var size = new Vector3(width, (4.6f - i * 0.8f) * rise, width);
                    _volume.Emit(new Transform3D(Basis.FromScale(size), Vector3.Zero),
                        new Color((seed + i * 0.37f) % 1, rise * env, t + seed * 3, i == 1 ? -4.6f : 4.6f));
                }
            }
            _volume.Node.Scale = new Vector3(1, trim, 1);
            _volume.Flush();
        }

        _pieces.Clear();
        var rng = new VfxStream(Seed, 23);
        for (int i = 0; i < _count; i++)
        {
            float a = i * 2.39996f + rng.Next() * 0.32f;
            float q = Sat((phase - rng.Next() * 0.11f) * 1.14f);
            float size = 0.55f + 0.45f * rng.Next();
            float arc = 4 * q * (1 - q);
            float reach = (0.45f + rng.Next() * 0.48f) * radius;
            float height = arc * size * (_water ? 2.85f : 1.65f);
            var basis = new Basis(Vector3.Up, a);
            float length = size * env * rise;
            if (_metal)
            {
                height = 1.9f * (1 - Smooth(q * 3));
                length *= 2.35f;
            }
            else
            {
                basis *= new Basis(Vector3.Forward, _water ? 0.6f : q * 5 + i);
                length *= _water ? 0.19f : _earth ? 0.78f : 0.48f;
            }
            var pos = new Vector3(MathF.Cos(a) * reach, height, -MathF.Sin(a) * reach);
            var scale = _water ? new Vector3(0.55f, 1.7f, 0.55f) : Vector3.One;
            pos.Y *= trim;
            _pieces.Emit(new Transform3D(basis.ScaledLocal(scale * length * trim), pos), new Color(size, env * 0.55f, 1, 0));
        }
        _pieces.Flush();
    }
}
