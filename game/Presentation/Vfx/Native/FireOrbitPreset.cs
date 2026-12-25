using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Eteru twinVortex.js (SunneV, Apache-2.0). Keep the twisting ribs and
// counter-rotating shells, but sample the orbit from the authored ring step.
public sealed class FireOrbitPreset : NativePreset
{
    public const string Key = "fire_orbit";
    private readonly SolidBatch _heads;
    private readonly SolidBatch? _coins;
    private readonly BillboardBatch _wake;
    private readonly SparkBatch _cinders;
    private readonly VfxStep _ring;
    public const string WindKey = "wind_orbit";
    private readonly bool _wind;
    private readonly int _samples;

    public FireOrbitPreset(VfxStep ring, bool wind = false)
    {
        _ring = ring;
        _wind = wind;
        _samples = Math.Max(17, Budget.Count(36));
        _heads = AddShaded(ring.Count * 2, ElementMeshes.Tube, Vortex, "FlameTwist", 2);
        _heads.Material.SetShaderParameter("wind", wind);
        // Bản gốc của trận gió là các đồng Thái Cực trắng, nên mỗi trục gió mang một đồng.
        if (wind) _coins = AddShaded(ring.Count, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _wake = AddBillboards(ring.Count * _samples, ElementShaders.Flame, "FlameTrail", 1);
        _cinders = AddSparks(ring.Count * 24);
    }

    public override float Life => (float)(_ring.Every * _ring.Repeat) + 0.45f;

    public override void Tick(float t)
    {
        _heads.Clear();
        _coins?.Clear();
        _wake.Clear();
        _cinders.Clear();
        _wake.Material.SetShaderParameter("clock", t);
        float duration = Life - 0.45f;
        float gain = Smooth(t / 0.12f) * (1 - Smooth((t - duration) / 0.45f));
        float radius = (float)_ring.Radius;
        var rng = new VfxStream(Seed, 45);
        for (int i = 0; i < _ring.Count; ++i)
        {
            Vector3 At(float age)
            {
                double sample = Math.Clamp((t - age) / _ring.Every, 0, _ring.Repeat - 1);
                float a = Mathf.DegToRad((float)(_ring.StartDeg + i * _ring.StepDeg + sample * _ring.RotationStepDeg));
                return new Vector3(MathF.Cos(a), 0, -MathF.Sin(a)) * radius;
            }
            for (int k = 0; k < 2; ++k)
            {
                float r = k == 0 ? 0.95f : 0.62f;
                var size = new Vector3(r, 3.4f + k * 1.2f, r) * gain;
                _heads.Emit(new Transform3D(Basis.FromScale(size), At(0)), new Color(t, gain, k == 0 ? 1 : -1, rng.Next()));
            }
            _coins?.Emit(new Transform3D((new Basis(Vector3.Right, 0.35f) * new Basis(Vector3.Up, t * 10 + i)).Scaled(Vector3.One * (0.95f * gain)), At(0) + Vector3.Up * 1.3f), new Color(i * 0.2f, gain, gain, 0));
            for (int j = 0; !_wind && j < _samples; ++j)
            {
                float u = j / (float)_samples;
                if (t < u * 0.45f) break;
                float power = (1 - u) * gain;
                _wake.Emit(At(u * 0.45f), (0.85f + power) * radius / 7, 2.8f * power, new Color(rng.Next(), power * 0.44f, 0.4f, 0));
            }
            for (int j = 0; j < Budget.Count(24); ++j)
            {
                float u = (rng.Next() + t * 1.9f) % 1;
                if (t < u * 0.52f) continue;
                var p = At(u * 0.52f) + Vector3.Up * (0.4f + u * rng.Next() * 2.3f);
                _cinders.Emit(p, Vector3.Up, 0.019f, 0.11f, (_wind ? NativePalette.Wind : NativePalette.Fire).Spark, (1 - u) * gain * 2);
            }
        }
        _heads.Flush();
        _coins?.Flush();
        _wake.Flush();
        _cinders.Flush();
    }

    private const string Vortex = @"
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform bool wind;
varying vec4 d;
" + ElementShaders.Noise + @"
void vertex(){
    d = INSTANCE_CUSTOM;
    float spin = (d.x*5.2+UV.y*5.5)*d.z;
    float c = cos(spin), s = sin(spin);
    float rib = 1.0+0.14*sin(UV.x*37.699+UV.y*8.0-d.x*9.0);
    VERTEX.xz = mat2(vec2(c,s),vec2(-s,c))*VERTEX.xz*rib*(1.0-0.72*UV.y);
}
void fragment(){
    float spiral = smoothstep(0.25,0.92,sin(UV.x*25.1327+UV.y*12.0*d.z-d.x*11.0)*0.5+0.5);
    float n = fbm(vec2(UV.x*6.0,UV.y*5.0-d.x*4.5)+d.w);
    float fade = smoothstep(0.0,0.14,UV.y)*(1.0-smoothstep(0.76,1.0,UV.y));
    vec3 base = wind ? vec3(0.04,0.38,0.75) : vec3(0.95,0.09,0.01);
    vec3 peak = wind ? vec3(0.65,1.0,0.95) : vec3(1.0,0.74,0.21);
    ALBEDO = mix(base,peak,n*spiral)*fade*d.y*spiral*n*2.1;
}";
}
