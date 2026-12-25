using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

public enum VolleyHead { Moth, Swarm, Dart, Knife, Hatchet, Cinder }

// Eteru (SunneV, Apache-2.0), blocks/barrage.js: tapered core and halo.
// SkillVfxPlayer drives the trajectory. Geometry faces +X, including homing turns.
public sealed class VolleyPreset : GuPreset
{
    private readonly VolleyHead _head;
    private readonly SolidBatch _body, _tails;
    private readonly SparkBatch _dust;
    private readonly NativePalette _p;
    private readonly int _count;

    public VolleyPreset(VolleyHead head)
    {
        _head = head;
        _p = head switch
        {
            VolleyHead.Moth or VolleyHead.Swarm => NativePalette.Wood,
            VolleyHead.Cinder => NativePalette.Fire,
            VolleyHead.Hatchet => NativePalette.Wind,
            VolleyHead.Knife => NativePalette.Cosmos,
            _ => NativePalette.Metal
        };
        _count = head switch { VolleyHead.Swarm => Budget.Count(5), VolleyHead.Knife => 3, VolleyHead.Hatchet => 2, _ => 1 };
        _body = head switch
        {
            VolleyHead.Moth => Insects(1, GuMeshes.Moth, GuLook.Jade, "Spirit"),
            VolleyHead.Swarm => Insects(_count, GuMeshes.Fly, GuLook.Poison, "Hornets"),
            VolleyHead.Cinder => Solids(1, ElementMeshes.Rock, new SolidLook(new("471307"), new("211616"), new("ff7414"), 0.2f, 0.63f, 5), "Cinder"),
            VolleyHead.Hatchet => Solids(2, GuMeshes.Talon, MobBoltPreset.Steel, "Cleaver"),
            _ => Solids(_count, ElementMeshes.Spike, MobBoltPreset.Steel, "Needles")
        };
        _tails = Shaded(_count, ElementMeshes.Stroke, Tail, "Barrage", 2);
        _tails.Material.SetShaderParameter("mid", _p.Edge);
        _tails.Material.SetShaderParameter("high", _p.Core);
        _dust = Dust(18);
    }

    public override float Life => 0.5f;

    protected override void Draw(float t)
    {
        float born = Smooth(t / 0.085f);
        var rng = new VfxStream(Seed, 71);
        for (int i = 0; i < _count; i++)
        {
            float a = i * MathF.Tau / _count + t * 9;
            var p = Vector3.Zero;
            if (_head == VolleyHead.Swarm || _head == VolleyHead.Moth)
            {
                p = new Vector3(-0.22f * i, 0.12f * MathF.Cos(a), 0.22f * MathF.Sin(a));
                _body.Emit(Pose(p, Vector3.Right, Vector3.Up, _count == 1 ? 1.2f : 0.54f), new Color(rng.Next(), 0.35f, 1, 1));
            }
            else if (_head == VolleyHead.Cinder)
                _body.Emit(Tumble(p, 1.13f, rng.Next(), t, 8), new Color(0.4f, 2.1f, 1, 0));
            else if (_head == VolleyHead.Hatchet)
            {
                var b = new Basis(Vector3.Up, a) * new Basis(Vector3.Right, 1.3f);
                _body.Emit(new Transform3D(b, p), new Color(0.2f, 0.65f, 1, 0));
                p = b.Y * 0.66f;
            }
            else
            {
                p = new Vector3(-0.2f * i, 0.18f * MathF.Sin(a), 0.27f * MathF.Cos(a));
                float thick = _head == VolleyHead.Dart ? 0.32f : 0.48f;
                var b = new Basis(Vector3.Forward, MathF.PI / 2).ScaledLocal(new Vector3(thick, 1.12f, thick));
                _body.Emit(new Transform3D(b, p - Vector3.Right * 0.66f), new Color(0.4f, 1, 1, 0));
            }
            float width = _head == VolleyHead.Cinder ? 1.25f : _head == VolleyHead.Moth ? 0.7f : 0.37f;
            var scale = new Vector3((2.1f + 0.8f * rng.Next()) * born, width, width);
            _tails.Emit(new Transform3D(Basis.FromScale(scale), p), new Color(0, born, 0, 0));
        }
        for (int i = 0; i < Budget.Count(18); ++i)
        {
            float k = (rng.Next() + t * 1.8f) % 1, a = rng.Next() * MathF.Tau;
            float r = (0.12f + k * 0.35f) * born;
            _dust.Emit(new Vector3(-2.2f * k * born, r * MathF.Cos(a), r * MathF.Sin(a)), Vector3.Right,
                0.016f, 0.13f, _p.Spark, born * 1.8f * (1 - k));
        }
    }

    internal const string Tail = @"
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 mid : source_color;
uniform vec3 high : source_color;
uniform float clock;
varying float gain;
void vertex(){gain = INSTANCE_CUSTOM.g;}
void fragment(){
    float x = UV.x;
    float w = (0.1 + 0.9*x)*sqrt(max(0.001,1.0-smoothstep(0.944,1.0,x)));
    float r = abs(2.0*UV.y-1.0)/w;
    float line = 1.0-smoothstep(0.14,0.31,r);
    float halo = exp(-r*r*5.0);
    float nose = smoothstep(0.78,0.97,x);
    vec3 col = mix(mid,high,line*x)+nose*halo*vec3(0.46);
    ALBEDO = col*(0.64*line+halo)*smoothstep(0.0,0.76,x)*gain;
}";
}
