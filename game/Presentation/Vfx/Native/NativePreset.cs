using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Một hiệu ứng dựng sẵn: dựng các lớp (sét, tia lửa, ấn, sóng, đèn) một lần rồi mỗi khung <see cref="Tick"/> tính lại
/// toàn bộ hình từ thời gian — như Eteru, không có trạng thái tích luỹ nên làm chậm/tua vẫn đúng hình.
/// Gốc toạ độ: điểm đặt hiệu ứng (mặt đất với hiệu ứng đặt tại chỗ, ngực/chân với hiệu ứng gắn người).
/// </summary>
public abstract class NativePreset
{
    public Node3D Root { get; } = new() { Name = "NativeVfx" };
    protected readonly VfxQualityBudget Budget = NativeVfxJuice.Budget;
    protected readonly uint Seed = GD.Randi();

    /// <summary>Thời gian sống tự nhiên (giây) khi không bị giữ.</summary>
    public abstract float Life { get; }

    /// <summary>Vẽ khung ở thời điểm t (giây kể từ khi xuất hiện, đã nhân TimeScale).</summary>
    public abstract void Tick(float t);

    protected DischargeMesh AddDischarge(NativePalette p, float intensity = 2.2f)
    {
        var m = new DischargeMesh(p, intensity);
        Root.AddChild(m.Node);
        return m;
    }

    protected SparkBatch AddSparks(int baseCount)
    {
        var s = new SparkBatch(Math.Max(8, Budget.Count(baseCount)));
        Root.AddChild(s.Node);
        return s;
    }

    protected SurfacePart AddSeal(NativePalette p, int flavor)
    {
        var mat = NativeVfxShaders.Material(NativeVfxShaders.Seal, p);
        mat.SetShaderParameter("flavor", (float)flavor);
        return AddPlane(mat, 2f, "Seal", 0.03f);
    }

    protected SurfacePart AddWave(NativePalette p, bool tilted)
    {
        var mat = NativeVfxShaders.Material(NativeVfxShaders.Wave, p);
        mat.SetShaderParameter("tilted", tilted ? 1f : 0f);
        mat.SetShaderParameter("seed", (float)(Seed % 541) * 0.067f);
        // Lưới 2.4 như Eteru: mép sóng (r = 1 trong shader) nằm đúng ở bán kính = Scale của nút.
        return AddPlane(mat, 2.4f, "Wave", 0.045f);
    }

    private SurfacePart AddPlane(ShaderMaterial mat, float size, string name, float lift)
    {
        var mi = new MeshInstance3D
        {
            Name = name, Mesh = new PlaneMesh { Size = new Vector2(size, size) }, MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, lift, 0), Visible = false,
        };
        Root.AddChild(mi);
        return new SurfacePart(mi, mat);
    }

    protected SurfacePart AddFlare(NativePalette p, float size = 1f)
    {
        var mat = NativeVfxShaders.Material(NativeVfxShaders.Flare, p);
        var mi = new MeshInstance3D
        {
            Name = "Flare", Mesh = new QuadMesh { Size = new Vector2(size, size) }, MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false,
        };
        Root.AddChild(mi);
        return new SurfacePart(mi, mat);
    }

    protected SurfacePart AddOrb(NativePalette p, float radius)
    {
        var mat = NativeVfxShaders.Material(NativeVfxShaders.Orb, p);
        var mi = new MeshInstance3D
        {
            Name = "Orb", Mesh = new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 24, Rings = 12 },
            MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        Root.AddChild(mi);
        return new SurfacePart(mi, mat);
    }

    /// <summary>Đèn chớp (theo ngân sách); null trên máy yếu.</summary>
    protected OmniLight3D? AddLight(Color color, float range) => NativeVfxJuice.TryLight(Root, color, range);

    protected static float Smooth(float x) => VfxEase.Smooth(x);
    protected static float Sat(float x) => VfxEase.Sat(x);
}

/// <summary>Một mặt phẳng shader (ấn, sóng, đốm loé, cầu): đặt cỡ và độ sáng mỗi khung.</summary>
public sealed class SurfacePart
{
    public MeshInstance3D Node { get; }
    public ShaderMaterial Material { get; }

    public SurfacePart(MeshInstance3D node, ShaderMaterial material) { Node = node; Material = material; }

    /// <summary>Hiện với bán kính và độ sáng; tắt hẳn khi gần như không thấy (đỡ tốn tô điểm ảnh).</summary>
    public void Show(float radius, float gain)
    {
        bool on = gain > 0.002f && radius > 0.001f;
        Node.Visible = on;
        if (!on) return;
        Node.Scale = new Vector3(radius, radius, radius);
        Set("gain", gain);
    }

    public void Set(string name, float value) => Material.SetShaderParameter(name, value);
}
