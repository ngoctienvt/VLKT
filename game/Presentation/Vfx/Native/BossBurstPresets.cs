using System;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Càn Khôn Đại Na Di: tám vách sáng vàng dựng thành bát giác nở tới mép vùng 15,6 m, lửa vàng nổ ở tâm,
/// thân võ tướng giáp đỏ của bản gốc hiện phía trên.
/// </summary>
public sealed class OctagonWallPreset : GuPreset
{
    private const float Radius = 15.625f;
    private static ArrayMesh? _mesh;
    private readonly SolidBatch _walls, _cracks;
    private readonly BillboardBatch _titan, _flames, _blaze;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public OctagonWallPreset()
    {
        _walls = Shaded(3, _mesh ??= BuildWalls(), Wall, "Octagon", 1);
        _cracks = Shaded(3, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("ffb020"));
        _titan = Boards(1, Titan, "Titan", 3);
        if (MdxMaterials.Texture("DaiNaDi") is { } skin) _titan.Material.SetShaderParameter("skin", skin);
        _flames = Boards(Budget.Count(80), ElementShaders.Flame, "Flames", 1);
        _flames.Material.SetShaderParameter("core", new Color("fff6c0"));
        _flames.Material.SetShaderParameter("body", new Color("ffb01e"));
        _flames.Material.SetShaderParameter("tip", new Color("a84a04"));
        _blaze = Mist(20, new("d88a1c"), new("fff0a0"));
        _sparks = Dust(100);
        _light = AddLight(new("ffc85a"), 14);
        if (_light != null) _light.Position = Vector3.Up * 3;
    }

    public override float Life => 1.7f;

    protected override void Draw(float t)
    {
        float fade = 1 - Smooth((t - 1.05f) / 0.65f), wide = Radius * (0.2f + 0.8f * (1 - MathF.Pow(1 - Sat(t / 0.75f), 2.2f)));
        for (int i = 0; i < 3; i++)
        {
            float late = Sat((t - 0.1f * i) / 0.12f), r = wide * (1 - 0.17f * i), tall = (4.6f - i) * Smooth(t / 0.15f) * (0.35f + 0.65f * fade);
            _walls.Emit(new Transform3D(new Basis(Vector3.Up, 0.39f + t * (i % 2 == 0 ? 0.35f : -0.45f)).Scaled(new Vector3(r, tall, r)), Vector3.Zero), new Color(i * 0.31f, late * fade * (1 - 0.3f * i), 0, 0));
            _cracks.Emit(new Transform3D(new Basis(Vector3.Up, Seed % 6 + i * 2.1f).Scaled(Vector3.One * (Radius * (0.62f - 0.12f * i) / 3.125f)), Vector3.Zero), new Color(i * 0.3f, fade, Sat(t / 0.4f) * 0.36f, 0));
        }
        float seen = Smooth(t / 0.18f) * (1 - Smooth((t - 1) / 0.5f));
        _titan.Emit(Vector3.Up * (6.2f + 0.5f * Smooth(t)), 9.5f * (0.85f + 0.15f * Smooth(t / 0.3f)), 1, new Color(0.3f, seen, 0, 0));
        var rng = new VfxStream(Seed, 131);
        for (int i = 0, n = Budget.Count(80); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, u = MathF.Sqrt(rng.Next()), s = rng.Next(), lit = Smooth((t - 0.35f * u) / 0.12f) * (1 - Smooth((t - 0.5f - 0.3f * u) / 0.5f));
            _flames.Emit(new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * (u * Radius * 0.36f), (2.6f + 1.6f * s) * lit, (4.8f - 2.2f * u) * (0.7f + 0.5f * s) * lit, new Color(s, 0.42f * lit, 0.7f, 0));
        }
        for (int i = 0; i < 20; i++)
        {
            float a = i * 2.4f + Seed % 5, u = MathF.Sqrt(i / 20f), grow = 1 - MathF.Exp(-3.5f * t);
            _blaze.Emit(new Vector3(MathF.Cos(a) * u * 6.5f * grow, 1 + 1.6f * t, MathF.Sin(a) * u * 6.5f * grow), 3.2f + 2 * grow, 1, new Color(i * 0.17f, 0.75f * Smooth(t / 0.1f) * (1 - Smooth((t - 0.3f) / 0.9f)), 0.1f + 0.5f * Sat(t), 0));
        }
        for (int i = 0, n = Budget.Count(100); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = wide * MathF.Sqrt(rng.Next()), v = 1.5f + 4 * rng.Next();
            _sparks.Emit(new Vector3(MathF.Cos(a) * r, 0.2f + v * t, MathF.Sin(a) * r), Vector3.Up, 0.03f, 0.22f, new Color("ffcf5a"), 1.9f * fade * Smooth(t / 0.15f));
        }
        if (_light != null) _light.LightEnergy = 2.4f * seen;
    }

    /// <summary>Tám vách đứng, đỉnh bát giác cách tâm 1; UV.x dọc vách, UV.y từ chân lên.</summary>
    private static ArrayMesh BuildWalls()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 8; i++)
        {
            var a = Radial(i * MathF.Tau / 8, 0, 1); var b = Radial((i + 1) * MathF.Tau / 8, 0, 1);
            void Add(Vector3 p, float u, float v) { st.SetUV(new Vector2(u + i, v)); st.SetNormal((a + b).Normalized()); st.AddVertex(p + Vector3.Up * v); }
            Add(a, 0, 0); Add(b, 1, 0); Add(b, 1, 1);
            Add(a, 0, 0); Add(b, 1, 1); Add(a, 0, 1);
        }
        return st.Commit();
    }

    private const string Wall = @"
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
" + ElementShaders.Noise + @"
void vertex(){ inst = INSTANCE_CUSTOM; }
void fragment(){
  float h = UV.y, side = fract(UV.x), corner = min(side, 1.0 - side);
  float lick = fbm(vec2(UV.x * 5.0 + inst.r * 9.0, h * 1.6 - clock * 1.9));
  float rays = 0.55 + 0.45 * noise(vec2(UV.x * 26.0, clock * 1.3 + inst.r * 5.0));
  float curtain = pow(1.0 - h, 1.4) * smoothstep(h - 0.25, h + 0.35, lick + 0.12) * rays;
  float foot = exp(-h * 26.0), post = exp(-corner * 38.0) * (1.0 - h);
  float a = (curtain * 0.62 + foot * 1.1 + post * 0.7) * inst.g;
  if (a <= 0.004) discard;
  ALBEDO = mix(vec3(1.0, 0.52, 0.06), vec3(1.0, 0.92, 0.55), clamp(foot + post, 0.0, 1.0));
  ALPHA = clamp(a, 0.0, 1.0);
}";

    /// <summary>Ảnh võ tướng của bản gốc: nền đen thành trong suốt, chân ảnh tan vào hào quang.</summary>
    private const string Titan = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform sampler2D skin : source_color, filter_linear_mipmap, repeat_disable;
uniform float clock = 0.0;
varying vec4 inst;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  vec3 c = MODEL_MATRIX[3].xyz;
  float s = length(MODEL_MATRIX[0].xyz);
  vec3 w = c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s;
  POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(w, 1.0);
}
void fragment(){
  vec3 c = texture(skin, UV).rgb;
  float lum = max(c.r, max(c.g, c.b)), n = fbm(UV * 5.0 + vec2(0.0, clock * 0.8));
  float a = smoothstep(0.06, 0.34, lum) * (1.0 - smoothstep(0.62, 0.95, UV.y + (n - 0.5) * 0.4)) * smoothstep(0.0, 0.04, UV.x) * smoothstep(1.0, 0.96, UV.x);
  a *= smoothstep(1.0 - inst.g, 1.25 - inst.g, n + 0.25);
  if (a <= 0.004) discard;
  ALBEDO = c * 1.35 + vec3(1.0, 0.5, 0.1) * 0.10;
  ALPHA = a * 0.95;
}";
}

/// <summary>Vụ nổ thái cổ: quầng sáng ngọc lam phồng lên rồi vỡ thành vô số bụi sáng bay lên, phủ đúng vùng 6,25 m.</summary>
public sealed class AncientBurstPreset : GuPreset
{
    private const float Radius = 6.25f;
    private static readonly Color Mint = new("7ff0d4");
    private readonly SolidBatch _shell;
    private readonly BillboardBatch _glow, _mist, _core;
    private readonly SparkBatch _dust;
    private readonly OmniLight3D? _light;

    public AncientBurstPreset()
    {
        _shell = Shaded(2, SongMeshes.Dome, Dharma.Bell, "Shell", 1);
        _shell.Material.SetShaderParameter("deep", new Color("2fae98"));
        _shell.Material.SetShaderParameter("high", new Color("d8fff2"));
        _glow = Mist(14, new("c4fff0"), new("ffffff"));
        _core = Boards(9, Glow, "Core", 3);
        _mist = Mist(12, new("2f8f84"), new("a8ffe8"));
        _dust = Dust(260);
        _light = AddLight(Mint, 11);
        if (_light != null) _light.Position = Vector3.Up * 2;
    }

    public override float Life => 1.9f;

    protected override void Draw(float t)
    {
        float burst = Smooth(t / 0.1f) * (1 - Smooth((t - 0.25f) / 0.75f)), fade = 1 - Smooth((t - 0.9f) / 1), grow = 1 - MathF.Exp(-4.5f * t);
        for (int i = 0; i < 2; i++)
        {
            float gone = Sat((t - 0.12f * i) / 0.65f), r = Radius * (0.25f + 0.75f * grow) * (1 - 0.2f * i);
            _shell.Emit(new Transform3D(new Basis(Vector3.Up, i * 2 + t).Scaled(new Vector3(r, r * 0.6f, r)), Vector3.Zero), new Color(i * 0.4f, 0.7f * (1 - gone), gone, 0));
        }
        for (int i = 0; i < 14; i++)
        {
            float a = i * 2.4f + Seed % 5, u = MathF.Sqrt(i / 14f) * Radius * 0.55f * (0.4f + 0.6f * grow);
            _glow.Emit(new Vector3(MathF.Cos(a) * u, 0.9f + 0.9f * t, MathF.Sin(a) * u), 3 + grow, 1, new Color(i * 0.17f, 0.95f * burst, 0, 0));
        }
        // Lõi trắng ngọc rực lên ngay lúc nổ rồi tàn chậm, đúng dáng gốc.
        float core = Smooth(t / 0.08f) * (1 - Smooth((t - 0.35f) / 1.1f));
        for (int i = 0; i < 9; i++)
            _core.Emit(Radial(i * 2.4f, 1 + 0.5f * t, Radius * 0.42f * MathF.Sqrt(i / 9f)), (i == 0 ? 7.5f : 5) * (0.6f + 0.4f * grow), 1, new Color(i * 0.21f, core * (i == 0 ? 1 : 0.5f), 0, 0));
        for (int i = 0; i < 12; i++)
        {
            float a = i * 2.4f + t * 0.3f, r = Radius * 0.75f * MathF.Sqrt((i + 0.5f) / 12) * grow;
            _mist.Emit(new Vector3(MathF.Cos(a) * r, 0.7f + 0.6f * t, MathF.Sin(a) * r), 3.6f, 1, new Color(i * 0.13f, 0.26f * fade * Smooth(t / 0.2f), 0.3f, 0));
        }
        var rng = new VfxStream(Seed, 133);
        for (int i = 0, n = Budget.Count(260); i < n; i++)
        {
            // Bụi bung ra từ quầng sáng rồi lững lờ bốc lên, xoáy nhẹ.
            float a = rng.Next() * MathF.Tau + 0.7f * t, u = MathF.Sqrt(rng.Next()), up = 0.6f + 3.4f * rng.Next(), late = 0.3f * rng.Next(), k = Math.Max(0, t - late);
            float r = Radius * u * (0.35f + 0.65f * (1 - MathF.Exp(-3 * k)));
            _dust.Emit(new Vector3(MathF.Cos(a) * r, 0.3f + up * (1 - MathF.Exp(-1.6f * k)) * (1.25f - 0.6f * u), MathF.Sin(a) * r), Vector3.Up, 0.032f, 0.17f, i % 4 == 0 ? Colors.White : Mint, 2.2f * fade * Smooth(k / 0.1f) * (0.6f + 0.4f * MathF.Sin(t * 12 + i)));
        }
        if (_light != null) _light.LightEnergy = 2.6f * burst;
    }

    private const string Glow = @"
shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
varying vec4 inst;
" + ElementShaders.Noise + @"
void vertex(){
  inst = INSTANCE_CUSTOM;
  vec3 c = MODEL_MATRIX[3].xyz;
  float s = length(MODEL_MATRIX[0].xyz);
  vec3 w = c + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s;
  POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(w, 1.0);
}
void fragment(){
  vec2 v = (UV - 0.5) * 2.0;
  float n = fbm(v * 3.0 + vec2(inst.r * 19.0, clock * 0.6));
  float r = clamp(length(v) + (n - 0.5) * 0.35, 0.0, 1.0);
  float a = pow(1.0 - r, 1.7) * inst.g * smoothstep(1.0, 0.85, length(v));
  if (a <= 0.003) discard;
  ALBEDO = mix(vec3(0.12, 0.75, 0.58), vec3(0.85, 1.0, 0.95), smoothstep(0.25, 0.8, a));
  ALPHA = a;
}";
}
