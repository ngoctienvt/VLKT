using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// SunneV, Eteru (Apache-2.0), blocks/prismatic/solarLensing.js.
// Use a clipped ground plane for the disc so its edge stays at the skill radius.
// Only the small horizon writes a dark silhouette over the arena.
public sealed class SolarLensPreset : NativePreset
{
    private readonly ShaderMaterial _disc, _core;
    private readonly SparkBatch _infall;
    private readonly int _count;
    public override float Life { get; }

    public SolarLensPreset(float seconds)
    {
        Life = seconds;
        _count = Budget.Count(42);
        _infall = AddSparks(_count);
        _disc = Layer(new PlaneMesh { Size = new Vector2(6.25f, 6.25f) }, Bands, "Accretion", 0);
        _core = Layer(new SphereMesh { Radius = 0.88f, Height = 1.76f, RadialSegments = 24, Rings = 12 },
            Horizon, "Horizon", 1);
        Root.Position = Vector3.Up * 0.85f;
    }

    private ShaderMaterial Layer(Mesh mesh, string code, string name, int priority)
    {
        var material = new ShaderMaterial { Shader = NativeVfxShaders.Get(code), RenderPriority = priority };
        Root.AddChild(new MeshInstance3D
        {
            Name = name, Mesh = mesh, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        return material;
    }

    public override void Tick(float t)
    {
        float gain = Smooth(t / 0.18f) * (1 - Smooth((t - Life + 0.35f) / 0.35f));
        _disc.SetShaderParameter("clock", t);
        _disc.SetShaderParameter("gain", gain);
        _core.SetShaderParameter("gain", gain);
        _infall.Clear();
        var rng = new VfxStream(Seed, 73);
        for (int i = 0; i < _count; i++)
        {
            float u = (rng.Next() + t * 0.85f) % 1;
            float r = Mathf.Lerp(3.1f, 0.85f, u);
            float a = rng.Next() * Mathf.Tau + t * 2.8f - 3.2f / r;
            var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var pos = dir * r + Vector3.Up * (rng.Next() - 0.5f) * (1 - u);
            _infall.Emit(pos, new Vector3(-dir.Z, 0, dir.X), 0.015f, 0.15f,
                NativePalette.Cosmos.Spark, gain * Mathf.Sin(u * Mathf.Pi) * 2);
        }
        _infall.Flush();
    }

    private const string Horizon = @"
shader_type spatial;
render_mode unshaded, depth_draw_never, shadows_disabled;
uniform float gain;
void fragment() {
    float grazing = 1.0 - clamp(abs(dot(NORMAL,VIEW)),0.0,1.0);
    float fres = pow(grazing,4.2);
    float razor = pow(grazing,9.0);
    vec3 rim = mix(vec3(1.0,0.45,1.6),vec3(2.5),min(1.0,razor*1.4));
    ALBEDO = mix(vec3(0.004,0.004,0.008),rim,min(1.0,fres*1.2));
    ALPHA = 0.98*gain;
}";

    private const string Bands = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform float clock;
uniform float gain;
void fragment() {
    vec2 p = (UV-0.5)*6.25;
    float r = length(p);
    if (r < 0.85 || r > 3.125) discard;
    float a = atan(p.y,p.x);
    float u = (r-0.85)/2.275;
    float swirl = a+3.2/r-clock*2.8;
    float wave = smoothstep(0.22,0.92,0.5+0.5*sin(r*14.0-clock*4.2+swirl*3.0));
    float doppler = 0.75+0.45*sin(a-0.4);
    float lens = exp(-14.0*u)*smoothstep(0.0,0.08,u);
    float edge = exp(-5.0*u)*smoothstep(0.0,0.14,u);
    vec3 silver = mix(vec3(0.66,0.32,1.0),vec3(0.96,0.98,1.0)*1.55,0.65);
    ALBEDO = mix(vec3(0.07,0.04,0.19),silver,min(1.0,wave*0.78+lens*0.95))*doppler*(0.75+1.5*edge)*1.8;
    ALPHA = min(0.98,(edge*0.92+0.32*wave*(1.0-u)+lens*0.65)*gain);
}";
}
