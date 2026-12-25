using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Chất liệu của sinh vật gốc: màu rực ở viền, độ sáng da, phần da tự sáng, độ kim loại, màu nhuộm (alpha = mức nhuộm); Ghost = hồn khí trong mờ.</summary>
public sealed record PuppetLook(Color Glow, float Lift = 1, float Molten = 0, float Metal = 0.2f, Color? Wash = null, bool Ghost = false, int Layer = 0, bool Fade = false);

/// <summary>
/// Sinh vật của model gốc còn nguyên xương và hoạt hoạ (rồng lượn, phượng vỗ cánh, tượng Phật), chỉ thay chất liệu.
/// Khác <see cref="RelicMeshes"/> (một dáng đứng yên, vẽ theo lô): mỗi con là một nút riêng, dáng tính lại từ thời gian ở mỗi khung.
/// </summary>
public sealed class RelicPuppet
{
    private static readonly Dictionary<string, (Node3D Scene, MdxSidecar? Side)> Templates = new();
    private readonly Node3D _scene = new();
    private readonly AnimationPlayer? _player;
    private readonly Skeleton3D? _bones;
    private readonly string _clip = "";
    private readonly float _length = 1;
    private readonly List<ShaderMaterial> _skins = new();
    private readonly bool _centred;
    private readonly float _seed;

    /// <summary>Đặt vị trí, hướng, cỡ của cả con ở nút này.</summary>
    public Node3D Node { get; } = new() { Name = "Puppet", Visible = false };

    /// <param name="centred">true: kéo tâm các xương về gốc mỗi khung (hoạt hoạ gốc tự chạy đi xa).</param>
    public RelicPuppet(Node3D root, string model, int[] surfaces, PuppetLook look, bool centred = false, string clip = "", float seed = 0)
    {
        root.AddChild(Node);
        _centred = centred;
        _seed = seed;
        if (Template(model) is not { } made) return;
        _scene = (Node3D)made.Scene.Duplicate();
        Node.AddChild(_scene);
        int order = 0;
        foreach (var node in Walk(_scene))
        {
            if (node is AnimationPlayer player) _player = player;
            if (node is Skeleton3D bones) _bones ??= bones;
            if (node is not MeshInstance3D { Mesh: { } mesh } mi) continue;
            mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mi.ExtraCullMargin = 8;
            bool any = false;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++, order++)
            {
                bool on = Array.IndexOf(surfaces, order) >= 0;
                any |= on;
                mi.SetSurfaceOverrideMaterial(s, on ? Skin(made.Side, order, look) : Hidden);
            }
            mi.Visible = any;
        }
        if (_player == null) return;
        foreach (string name in _player.GetAnimationList())
            if (_clip == "" || name == clip) _clip = name;
        if (_clip == "") return;
        _length = Math.Max(0.05f, (float)_player.GetAnimation(_clip).Length);
        _player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
    }

    public float Length => _length;

    /// <summary>Đặt dáng ở giây at của hoạt hoạ (tự quay vòng nếu loop), độ rực power, phần đã hiện shown (0..1, mép tan cháy sáng).</summary>
    public void Pose(float at, float power, float shown, float clock, bool loop = true)
    {
        Node.Visible = shown > 0.01f;
        if (!Node.Visible) return;
        foreach (var m in _skins)
        {
            m.SetShaderParameter(Interned.Name("power"), power);
            m.SetShaderParameter(Interned.Name("shown"), shown);
            m.SetShaderParameter(Interned.Name("clock"), clock);
        }
        if (_player == null || _clip == "" || !_player.IsInsideTree()) return;
        if (_player.CurrentAnimation != _clip) _player.Play(_clip);
        _player.Seek(loop ? Mathf.PosMod(at, _length) : Math.Clamp(at, 0, _length - 0.001f), true);
        if (_centred && _bones != null) _scene.Position = -Centre();
    }

    private Vector3 Centre()
    {
        var sum = Vector3.Zero;
        int n = _bones!.GetBoneCount();
        for (int i = 0; i < n; i++) sum += _bones.GetBoneGlobalPose(i).Origin;
        return n == 0 ? sum : _bones.Transform * (sum / n);
    }

    private ShaderMaterial Skin(MdxSidecar? side, int order, PuppetLook look)
    {
        var mat = new ShaderMaterial { Shader = NativeVfxShaders.Get(look.Ghost ? GhostShader : look.Fade ? FadeShader : SolidShader), RenderPriority = look.Ghost ? 1 : 0 };
        if (side != null && order < side.Geosets.Count && side.Materials[side.Geosets[order].MaterialId].Layers is { Count: > 0 } layers
            && MdxMaterials.Texture(layers[Math.Min(look.Layer, layers.Count - 1)].Texture) is { } skin)
            mat.SetShaderParameter("skin", skin);
        mat.SetShaderParameter("glow", look.Glow);
        mat.SetShaderParameter("lift", look.Lift);
        mat.SetShaderParameter("molten", look.Molten);
        mat.SetShaderParameter("metal", look.Metal);
        mat.SetShaderParameter("wash", look.Wash ?? new Color(1, 1, 1, 0));
        mat.SetShaderParameter("seed", _seed);
        _skins.Add(mat);
        return mat;
    }

    private static (Node3D Scene, MdxSidecar? Side)? Template(string model)
    {
        if (Templates.TryGetValue(model, out var hit) && GodotObject.IsInstanceValid(hit.Scene)) return hit;
        string file = Path.Combine(MdxMaterials.TextureDir, "..", model + ".glb");
        var doc = new GltfDocument();
        var state = new GltfState();
        if (!File.Exists(file) || doc.AppendFromFile(file, state) != Error.Ok || doc.GenerateScene(state) is not Node3D scene)
        {
            GD.PushWarning($"[VFX] thiếu model gốc {model}");
            return null;
        }
        return Templates[model] = (scene, MdxSidecar.Load(Path.ChangeExtension(file, ".vfx.json")));
    }

    private static IEnumerable<Node> Walk(Node n)
    {
        yield return n;
        foreach (var c in n.GetChildren()) foreach (var d in Walk(c)) yield return d;
    }

    private static ShaderMaterial Hidden => new() { Shader = NativeVfxShaders.Get("shader_type spatial;\nrender_mode unshaded, depth_draw_never, shadows_disabled;\nvoid fragment(){ discard; }") };

    private const string Uniforms = @"
uniform sampler2D skin : source_color, filter_linear_mipmap, repeat_enable;
uniform vec3 glow : source_color;
uniform float lift = 1.0;
uniform float molten = 0.0;
uniform float metal = 0.2;
uniform vec4 wash : source_color = vec4(1.0, 1.0, 1.0, 0.0);
uniform float power = 1.0;
uniform float shown = 1.0;
uniform float clock = 0.0;
uniform float seed = 0.0;
varying vec3 obj;
" + ElementShaders.Noise + @"
void vertex(){ obj = VERTEX; }
";

    /// <summary>Như SolidShader nhưng hiện và tắt bằng độ trong, tượng luôn nguyên khối.</summary>
    private static readonly string FadeShader = SolidShader.Replace("render_mode ", "render_mode depth_prepass_alpha, ").Replace("left < 0.0 || ", "").Replace("float burn = (1.0 - smoothstep(0.0, 0.16, left)) * step(shown, 0.98);", "float burn = 0.0; ALPHA = clamp(shown, 0.0, 1.0);");

    private const string SolidShader = @"
shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx, shadows_disabled;
" + Uniforms + @"
void fragment(){
  vec4 c = texture(skin, UV);
  c.rgb = mix(c.rgb, wash.rgb * (0.25 + 1.5 * dot(c.rgb, vec3(0.3, 0.5, 0.2))), wash.a);
  float n = noise(UV * 14.0 + seed * 7.0) * 0.6 + noise(obj.xy * 5.0 + obj.z * 3.0) * 0.4;
  float left = shown * 1.15 - n;
  if (left < 0.0 || c.a < 0.3) discard;
  if (dot(NORMAL, VIEW) < 0.0) NORMAL = -NORMAL;
  float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.2);
  float burn = (1.0 - smoothstep(0.0, 0.16, left)) * step(shown, 0.98);
  float flow = smoothstep(0.45, 0.85, fbm(UV * 9.0 + vec2(-clock * 1.4, clock * 0.9) + seed));
  ALBEDO = c.rgb * lift; METALLIC = metal; ROUGHNESS = mix(0.75, 0.32, metal);
  EMISSION = glow * (power * (0.06 + 0.85 * edge + 0.22 * flow) + burn * 2.4) + c.rgb * molten * (0.7 + 0.6 * flow);
}";

    private const string GhostShader = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_always, shadows_disabled, fog_disabled;
" + Uniforms + @"
void fragment(){
  vec4 c = texture(skin, UV);
  float lum = dot(c.rgb, vec3(0.35, 0.45, 0.2)) * lift * max(c.a, 0.25);
  float edge = pow(1.0 - abs(dot(normalize(NORMAL), normalize(VIEW))), 1.6);
  float flow = fbm(UV * 8.0 + vec2(clock * 0.8, -clock * 1.5) + seed * 3.0);
  float a = (0.34 + 0.5 * edge + 0.55 * lum) * smoothstep(1.0 - shown, 1.25 - shown, flow + 0.55) * power;
  if (a <= 0.01) discard;
  ALBEDO = mix(glow * 0.35, mix(glow, vec3(1.0), 0.6) * 1.25, clamp(lum * 1.1 + edge * 0.7 + (flow - 0.5) * 0.5, 0.0, 1.0));
  ALPHA = clamp(a, 0.0, 0.96);
}";
}
