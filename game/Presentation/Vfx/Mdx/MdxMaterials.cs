using System.Collections.Generic;
using System.IO;
using Godot;

namespace VLKT.Presentation.Vfx.Mdx;

/// <summary>Nạp texture hiệu ứng gốc (đã đổi sang PNG) và dựng vật liệu theo chế độ trộn của MDX (filterMode).</summary>
public static class MdxMaterials
{
    /// <summary>Thư mục data/raw/vfx/tex; đặt một lần lúc khởi tạo thư viện hiệu ứng.</summary>
    public static string TextureDir { get; set; } = "";
    private static readonly Dictionary<string, Texture2D?> Textures = new();
    private static readonly Dictionary<string, Shader> Shaders = new();
    private static readonly Dictionary<string, ShaderMaterial> Cache = new();

    public static Texture2D? Texture(string? key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (Textures.TryGetValue(key, out var t) && (t == null || GodotObject.IsInstanceValid(t))) return t;
        string file = Path.Combine(TextureDir, key + ".png");
        Texture2D? tex = null;
        if (File.Exists(file))
        {
            var img = Image.LoadFromFile(file);
            if (img != null) { img.GenerateMipmaps(); tex = ImageTexture.CreateFromImage(img); }
        }
        Textures[key] = tex;
        return tex;
    }

    /// <summary>Kiểu trộn của particle/ribbon: 0 pha trộn alpha, 1 cộng, 2 và 3 nhân, 4 cộng theo alpha.</summary>
    public static string BlendOfEmitter(int filterMode) => filterMode switch { 0 => "blend_mix", 2 or 3 => "blend_mul", _ => "blend_add" };

    /// <summary>Kiểu trộn của lớp vật liệu mesh: 0/1 đục (1 cắt alpha), 2 pha trộn, 3/4 cộng, 5/6 nhân.</summary>
    public static string BlendOfLayer(int filterMode) => filterMode switch { 2 => "blend_mix", 3 or 4 => "blend_add", 5 or 6 => "blend_mul", _ => "blend_mix" };

    /// <param name="atlas">true khi UV lấy từ ô trong atlas truyền qua INSTANCE_CUSTOM (particle).</param>
    public static ShaderMaterial Make(string? texKey, string blend, bool atlas, bool twoSided = true, bool depthWrite = false, bool alphaCut = false)
    {
        string id = $"{texKey}|{blend}|{atlas}|{twoSided}|{depthWrite}|{alphaCut}";
        if (Cache.TryGetValue(id, out var cached) && GodotObject.IsInstanceValid(cached)) return cached;
        string skey = $"{blend}|{atlas}|{twoSided}|{depthWrite}|{alphaCut}";
        if (!Shaders.TryGetValue(skey, out var sh))
        {
            string uv = atlas ? "UV = UV * INSTANCE_CUSTOM.zw + INSTANCE_CUSTOM.xy;" : "";
            string cut = alphaCut ? "if (t.a < 0.5) discard;" : "";
            sh = new Shader
            {
                Code = $@"shader_type spatial;
render_mode unshaded, {(twoSided ? "cull_disabled" : "cull_back")}, {(depthWrite ? "depth_draw_opaque" : "depth_draw_never")}, {blend};
uniform sampler2D tex : source_color, filter_linear_mipmap, repeat_enable;
uniform bool has_tex = true;
uniform float alpha_mul = 1.0;
uniform vec3 tint = vec3(1.0);
void vertex() {{ {uv} }}
void fragment() {{
    vec4 t = has_tex ? texture(tex, UV) : vec4(1.0);
    {cut}
    ALBEDO = t.rgb * COLOR.rgb * tint;
    ALPHA = t.a * COLOR.a * alpha_mul;
}}"
            };
            Shaders[skey] = sh;
        }
        var mat = new ShaderMaterial { Shader = sh };
        var texture = Texture(texKey);
        mat.SetShaderParameter("has_tex", texture != null);
        if (texture != null) mat.SetShaderParameter("tex", texture);
        Cache[id] = mat;
        return mat;
    }
}
