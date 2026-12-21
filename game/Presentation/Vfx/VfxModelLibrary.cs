using System.Collections.Generic;
using System.IO;
using Godot;

namespace VLKT.Presentation.Vfx;

/// <summary>Nạp model VFX gốc của map (data/raw/vfx/*.glb) một lần rồi nhân bản; thiếu file thì trả null để dùng hiệu ứng thay thế.</summary>
public sealed class VfxModelLibrary
{
    private readonly string _vfxDir;
    private readonly Dictionary<string, Node3D?> _templates = new();
    public int LoadedCount { get; private set; }
    public int MissingCount { get; private set; }
    public HashSet<string> MissingNames { get; } = new();

    private readonly string _modelsDir;

    public VfxModelLibrary(string rawDataDir)
    {
        _vfxDir = Path.Combine(rawDataDir, "vfx");
        _modelsDir = Path.Combine(rawDataDir, "models");
        Mdx.MdxMaterials.TextureDir = Path.Combine(_vfxDir, "tex");
    }

    /// <summary>Dựng model gốc với đúng particle, ribbon, vật liệu và chuỗi hoạt hoạ của MDX. holdSeconds âm = giữ tới khi gọi Destroy().</summary>
    public Mdx.MdxEffect? SpawnEffect(string modelName, float holdSeconds)
    {
        if (string.IsNullOrEmpty(modelName)) return null;
        string file = FileFor(modelName);
        var fx = Mdx.MdxEffect.Create(file, holdSeconds);
        if (fx != null) LoadedCount++; else { MissingCount++; MissingNames.Add(modelName); }
        return fx;
    }

    /// <summary>data/raw/vfx/&lt;tên&gt;.glb; model WC3 có thư mục mà chưa trích sang vfx thì dùng bản ở data/raw/models/&lt;đường dẫn&gt;.glb.</summary>
    private string FileFor(string modelName)
    {
        string file = Path.Combine(_vfxDir, Path.GetFileNameWithoutExtension(modelName) + ".glb");
        if (File.Exists(file) || !modelName.Contains('\\')) return file;
        string rel = Path.ChangeExtension(modelName.Replace('\\', '/'), ".glb");
        string alt = Path.Combine(_modelsDir, rel);
        return File.Exists(alt) ? alt : file;
    }

    public static Color TintFor(string element) => element switch
    {
        "Loi" => new Color(0.68f, 0.55f, 1.0f),
        "Phong" => new Color(0.65f, 0.95f, 1.0f),
        "Kim" => new Color(1.0f, 0.82f, 0.36f),
        "Moc" => new Color(0.35f, 0.95f, 0.45f),
        "Doc" => new Color(0.6f, 0.9f, 0.3f),
        "Thuy" => new Color(0.3f, 0.78f, 1.0f),
        "Hoa" => new Color(1.0f, 0.4f, 0.12f),
        "Tho" => new Color(0.9f, 0.72f, 0.35f),
        _ => new Color(1.0f, 0.85f, 0.4f)
    };

    /// <summary>Tên model trong dữ liệu (CLTS_vanloi.mdl) → file glb.</summary>
    public Node3D? Spawn(string modelName, Color tint)
    {
        if (string.IsNullOrEmpty(modelName)) return null;
        string key = $"{modelName}|{tint.ToHtml()}";
        if (!_templates.TryGetValue(key, out var tmpl) || (tmpl != null && !GodotObject.IsInstanceValid(tmpl)))
        {
            string file = FileFor(modelName);
            tmpl = VfxSidecarLoader.LoadModelWithVfx(file, isVfxEffect: true, vfxTint: tint);
            _templates[key] = tmpl;
            if (tmpl != null) LoadedCount++; else { MissingCount++; MissingNames.Add(modelName); }
        }
        return tmpl?.Duplicate() as Node3D;
    }

    // Only duplicates enter the scene tree. The library owns the detached originals.
    internal void ClearTemplates()
    {
        foreach (var template in _templates.Values)
            if (template != null && GodotObject.IsInstanceValid(template)) template.Free();
        _templates.Clear();
    }

    public static void PlayFirstAnimation(Node3D n)
    {
        var ap = ActorAnimator.FindAnimationPlayer(n);
        if (ap != null && ap.GetAnimationList().Length > 0) ap.Play(ap.GetAnimationList()[0]);
    }
}
