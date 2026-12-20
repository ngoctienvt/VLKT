using System.Collections.Generic;
using Godot;
using VLKT.Presentation;

namespace VLKT.World;

/// <summary>
/// Vật liệu từng surface của mesh doodad nạp từ GLB:
/// - sửa lớp cộng sáng/nhân màu của WC3 (filterMode 3/4/5 trong sidecar .vfx.json) mà GLB chỉ ghi được là alpha BLEND,
///   nên nền đen của texture glow/khói không còn hiện thành mảng đen;
/// - ghép bản texture nâng cấp semi-realistic (nếu có) và ghi lại để bật/tắt cùng công tắc terrain semi.
/// </summary>
public sealed class DoodadSurfaceMaterials
{
    private readonly ModelTextureUpgrades? _upgrades;
    private readonly List<(Mesh mesh, int surface, Material wc3, Material semi)> _switchable = new();

    public DoodadSurfaceMaterials(ModelTextureUpgrades? upgrades)
    {
        _upgrades = upgrades;
    }

    public ModelTextureUpgrades? Upgrades => _upgrades;
    /// <summary>Số surface có bản semi (đổi được khi bật/tắt chế độ semi).</summary>
    public int SwitchableSurfaceCount => _switchable.Count;
    /// <summary>Số surface đã chuyển sang cộng sáng/nhân màu.</summary>
    public int AdditiveSurfaceCount { get; private set; }
    /// <summary>Chế độ đang áp cho surface mới nạp.</summary>
    public bool SemiEnabled { get; private set; }

    /// <summary>
    /// Thông tin của một file GLB để xử lý các surface của nó: sidecar (filterMode từng geoset), vật liệu glTF theo chỉ số
    /// và tên ảnh albedo của từng vật liệu.
    /// </summary>
    public sealed record GlbContext(VfxSidecar? Sidecar, Godot.Collections.Array<Material> GltfMaterials, string?[] ImageNames);

    public GlbContext ReadContext(string glbPath, GltfState state) => new(
        VfxSidecarLoader.TryReadSidecarForGlb(glbPath),
        state.GetMaterials(),
        _upgrades != null ? ModelTextureUpgrades.ReadMaterialImageNames(glbPath) : System.Array.Empty<string?>());

    /// <summary>
    /// Xử lý một surface có texture của mesh doodad: gán vật liệu đã sửa lên mesh (dùng chung cho mọi MultiMesh instance).
    /// <paramref name="surfaceIsGeoset"/> = true khi mesh có đúng số surface bằng số geoset trong sidecar
    /// (mdx2glb xuất mỗi geoset thành một primitive theo thứ tự), mới tra được filterMode theo chỉ số surface.
    /// </summary>
    public void Apply(Mesh mesh, int surface, StandardMaterial3D mat, GlbContext ctx, bool surfaceIsGeoset)
    {
        var layer = surfaceIsGeoset ? VfxSidecarLoader.ResolveSurfaceLayer(ctx.Sidecar, surface) : null;
        if (layer != null && layer.FilterMode is 3 or 4 or 5)
        {
            mesh.SurfaceSetMaterial(surface, ToEffectMaterial(mat, layer));
            AdditiveSurfaceCount++;
            return;
        }

        mesh.SurfaceSetMaterial(surface, mat);
        if (_upgrades == null)
            return;
        int gltfIndex = ctx.GltfMaterials.IndexOf(mat);
        string? image = gltfIndex >= 0 && gltfIndex < ctx.ImageNames.Length ? ctx.ImageNames[gltfIndex] : null;
        if (image == null || _upgrades.CreateUpgraded(mat, image) is not { } semi)
            return;
        _switchable.Add((mesh, surface, mat, semi));
        if (SemiEnabled)
            mesh.SurfaceSetMaterial(surface, semi);
    }

    /// <summary>Đổi toàn bộ surface đã nạp sang vật liệu semi hoặc vật liệu WC3 gốc.</summary>
    public void SetSemiEnabled(bool enabled)
    {
        SemiEnabled = enabled;
        foreach (var (mesh, surface, wc3, semi) in _switchable)
            mesh.SurfaceSetMaterial(surface, enabled ? semi : wc3);
    }

    /// <summary>
    /// WC3 3 = Additive, 4 = AddAlpha: cộng màu lên nền (nền đen thành trong suốt), không ghi độ sâu, không nhận sáng.
    /// 5 = Modulate: nhân màu lên nền. Độ đậm lấy theo alpha tĩnh của lớp (vd vòng sáng cổng dịch chuyển 0.2–0.5).
    /// </summary>
    private static StandardMaterial3D ToEffectMaterial(StandardMaterial3D src, VfxLayerDef layer)
    {
        var fx = (StandardMaterial3D)src.Duplicate();
        fx.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        fx.BlendMode = layer.FilterMode == 5 ? BaseMaterial3D.BlendModeEnum.Mul : BaseMaterial3D.BlendModeEnum.Add;
        fx.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        fx.DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled;
        fx.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        var c = fx.AlbedoColor;
        fx.AlbedoColor = new Color(c.R, c.G, c.B, c.A * Mathf.Clamp(layer.Alpha, 0f, 1f));
        return fx;
    }
}
