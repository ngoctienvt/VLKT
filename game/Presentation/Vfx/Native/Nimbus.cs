using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Vầng hào quang tròn liền khối sau đầu tượng: đĩa sáng trong, hai đường viền và một vành cánh sen nhọn.
/// Tấm vuông 2 đơn vị trong mặt phẳng XY. INSTANCE_CUSTOM: r = góc xoay của vành cánh (rad), g = độ hiện.
/// </summary>
internal static class Nimbus
{
    private static QuadMesh? _sheet;
    internal static QuadMesh Sheet => _sheet ??= new QuadMesh { Size = Vector2.One * 2 };

    /// <summary>Một vầng ở at, vuông góc trục X, bán kính radius.</summary>
    internal static void Emit(SolidBatch batch, Vector3 at, float radius, float turn, float gain)
    {
        if (radius < 0.05f || gain < 0.01f) return;
        batch.Emit(new Transform3D(new Basis(Vector3.Forward * radius, Vector3.Up * radius, Vector3.Right * radius), at), new Color(turn % MathF.Tau, gain, 0, 0));
    }

    internal const string Shader = @"
shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform vec3 mid : source_color;
uniform vec3 high : source_color;
varying vec4 inst;
void vertex(){ inst = INSTANCE_CUSTOM; }
float line(float d, float w){ return 1.0 - smoothstep(w, w + 0.014, abs(d)); }
void fragment(){
  vec2 p = UV * 2.0 - 1.0;
  float r = length(p), a = atan(p.y, p.x) + inst.r;
  // 16 cánh nhọn: mép vành lùi vào giữa hai cánh.
  float f = abs(fract(a * 16.0 / TAU) - 0.5) * 2.0;
  float edge = mix(0.97, 0.83, pow(f, 1.6));
  float petal = (1.0 - smoothstep(edge - 0.014, edge, r)) * smoothstep(0.745, 0.76, r);
  float disc = 1.0 - smoothstep(0.735, 0.75, r);
  float lines = max(max(line(r - 0.745, 0.012), line(r - 0.60, 0.006)), petal * line(r - edge + 0.018, 0.010));
  float fill = disc * (0.16 + 0.30 * r * r) + petal * mix(0.55, 0.30, f);
  float cover = clamp(fill + lines * 0.9, 0.0, 1.0) * inst.g;
  if (cover <= 0.004) discard;
  ALBEDO = mix(mid, high, clamp(lines + 0.35 * petal, 0.0, 1.0)) * cover;
  ALPHA = cover * 0.85;
}";
}