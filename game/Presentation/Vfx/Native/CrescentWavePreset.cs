using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Adapted from Eteru-ThreeJS-VFX (SunneV, Apache-2.0), blocks/combat/crescentWave.js.
// The player owns flight and contact. Remap the blade to +X and draw the wake with SparkBatch.
public sealed class CrescentWavePreset : NativePreset
{
    private readonly NativePalette _palette;
    private readonly SolidBatch _blades;
    private readonly SparkBatch _embers;
    private readonly int _count;

    public CrescentWavePreset(NativePalette palette)
    {
        _palette = palette;
        _blades = AddShaded(3, ElementMeshes.WaveEdge, Blade, "Crescent", 2);
        _blades.Material.SetShaderParameter("body", palette.Body);
        _blades.Material.SetShaderParameter("edge", palette.Edge);
        _blades.Material.SetShaderParameter("core", palette.Core);
        _count = Budget.Count(28);
        _embers = AddSparks(28);
    }

    public override float Life => 0.48f;

    public override void Tick(float t)
    {
        float phase = t / 1.4f;
        float grow = 0.85f + 0.35f * Smooth(phase / 0.35f);
        float radius = 1.5625f * (grow / 1.2f);
        float gain = Smooth(t / 0.06f) * (Hold < 0 ? 1 : 1 - Smooth((t - 0.18f) / 0.3f));
        _blades.Clear();
        for (int i = 0; i < 3; i++)
        {
            float r = radius * (1 - i * 0.13f);
            var basis = new Basis(Vector3.Right, 0.12f - i * 0.14f).Scaled(Vector3.One * r);
            _blades.Emit(new Transform3D(basis, new Vector3(-i * 0.37f, 0, 0)),
                new Color(Seed % 89 + i, gain * (i == 0 ? 1 : 0.38f / i), t, 0));
        }
        _blades.Flush();

        _embers.Clear();
        var rng = new VfxStream(Seed, 41);
        for (int i = 0; i < _count; i++)
        {
            float x = rng.Next(), a = (x - 0.5f) * 2.6f;
            float r = radius * (0.7f + 0.3f * rng.Next());
            float lag = (rng.Next() + phase * 2.2f) % 1;
            float fade = (1 - lag) * MathF.Sin(x * MathF.PI);
            float size = 0.05f + 0.07f * rng.Next();
            var p = new Vector3((MathF.Cos(a) * 0.7f - 1) * r - lag * 1.35f,
                MathF.Cos(a) * r * 0.36f, MathF.Sin(a) * r);
            _embers.Emit(p, Vector3.Right, size * 0.28f, size * 2.6f,
                i % 3 == 0 ? _palette.Core : _palette.Edge, 2.6f * fade * gain);
        }
        _embers.Flush();
    }

    private const string Blade = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 body : source_color;
uniform vec3 edge : source_color;
uniform vec3 core : source_color;
varying vec3 inst;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM.rgb; }
void fragment(){
    float horn = sin(UV.x * 3.14159265);
    float n = fbm(vec2(UV.x * 7.0, UV.y * 4.0 - inst.z * 4.5 + inst.x));
    float front = pow(UV.y, 3.6) * horn;
    float wake = smoothstep(0.1, 0.85, n * 0.55 + UV.y * 0.65) * horn;
    vec3 col = mix(body, edge, UV.y * 0.75 + n * 0.2);
    ALBEDO = mix(col, core * 1.6, front * 0.75) * 1.7;
    ALPHA = clamp((wake * 0.85 + front) * inst.y, 0.0, 1.0);
}";
}
