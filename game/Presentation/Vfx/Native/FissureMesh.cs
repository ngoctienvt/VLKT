using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

// Eteru ground/groundCrack.js, SunneV, Apache-2.0. Cache strips by LOD and
// rotate instances to avoid rebuilding all the vertices for every impact.
internal static class FissureMesh
{
    private static ArrayMesh? _high, _low;
    internal static ArrayMesh Get(float detail) => detail >= 1
        ? _high ??= Build(11, 20) : _low ??= Build(7, 10);

    private static ArrayMesh Build(int branches, int segments)
    {
        var rng = new VfxStream(201, 201);
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (int b = 0; b < branches; ++b)
        {
            float a = b * MathF.Tau / branches + (rng.Next() - 0.5f) * 0.38f;
            float step = 3.125f * (0.65f + 0.35f * rng.Next()) / segments;
            var p = Vector3.Up * 0.035f;
            for (int i = 0; i <= segments; ++i)
            {
                float u = i / (float)segments;
                a += (rng.Next() - 0.5f) * 0.82f;
                if (i > 0) p += new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * step;
                var normal = new Vector3(-MathF.Sin(a), 0, MathF.Cos(a));
                float w = 0.096f * (1 - u * 0.72f) * Math.Min(1, u * 5 + 0.25f);
                surface.SetUV(new Vector2(u, 0));
                surface.AddVertex(p - normal * w);
                surface.SetUV(new Vector2(u, 1));
                surface.AddVertex(p + normal * w);
                if (i == 0) continue;
                int j = 2 * (b * (segments + 1) + i);
                surface.AddIndex(j - 2); surface.AddIndex(j - 1); surface.AddIndex(j);
                surface.AddIndex(j); surface.AddIndex(j - 1); surface.AddIndex(j + 1);
            }
        }
        var mesh = surface.Commit();
        surface.Dispose();
        return mesh;
    }

    internal const string Shader = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 heat : source_color;
varying vec3 inst;
" + ElementShaders.Noise + @"
void vertex(){ inst=INSTANCE_CUSTOM.rgb; }
void fragment(){
    float etch = smoothstep(0.0,0.35,inst.z)*1.08;
    float reveal = 1.0-smoothstep(etch-0.08,etch,UV.x);
    float across = 1.0-abs(UV.y-0.5)*2.0;
    float n = fbm(vec2(UV.x*10.0,UV.y*4.0)+inst.x);
    float pulse = 0.8+0.2*sin(inst.z*4.5-UV.x*8.0);
    float fissure = pow(clamp(across,0.0,1.0),1.6);
    ALBEDO = mix(vec3(0.027,0.015,0.01),heat*2.8,smoothstep(0.48,0.95,fissure+n*0.19)*pulse*inst.y);
    ALPHA = reveal*inst.y*smoothstep(0.0,0.28,across);
}";
}
