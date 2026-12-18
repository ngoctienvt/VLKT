using Godot;

namespace VLKT.Presentation.Vfx;

/// <summary>Hình khối thay thế khi thiếu model gốc, và các phần bổ trợ (vòng trận pháp, tia, cột sáng).</summary>
public static class VfxProcedural
{
    private static StandardMaterial3D Glow(Color c, float energy = 2.5f, float alpha = 0.8f) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        AlbedoColor = new Color(c.R * energy, c.G * energy, c.B * energy, alpha),
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    /// <summary>Vòng sáng phẳng nở ra rồi mờ dần (sóng xung kích / vòng trận).</summary>
    public static Node3D Ring(Color tint, float radius, float life)
    {
        var mi = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.88f, OuterRadius = 1.0f, Rings = 24, RingSegments = 6 },
            MaterialOverride = Glow(tint),
            Scale = new Vector3(0.2f, 0.05f, 0.2f)
        };
        mi.Ready += () =>
        {
            var tw = mi.CreateTween().SetParallel(true);
            tw.TweenProperty(mi, "scale", new Vector3(radius, 0.05f, radius), life * 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(mi.MaterialOverride, "albedo_color:a", 0f, life);
        };
        return mi;
    }

    /// <summary>Cột sáng dựng đứng (sét giáng, trụ trận).</summary>
    public static Node3D Pillar(Color tint, float radius, float height, float life)
    {
        var mi = new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius * 0.4f, BottomRadius = radius, Height = height },
            MaterialOverride = Glow(tint, 3f, 0.9f),
            Position = new Vector3(0, height / 2f, 0)
        };
        mi.Ready += () => mi.CreateTween().TweenProperty(mi.MaterialOverride, "albedo_color:a", 0f, life);
        return mi;
    }

    /// <summary>Quả cầu năng lượng (đạn thay thế).</summary>
    public static Node3D Orb(Color tint, float radius) => new MeshInstance3D
    {
        Mesh = new SphereMesh { Radius = radius, Height = radius * 2f },
        MaterialOverride = Glow(tint, 3f, 1f)
    };

    /// <summary>Vệt chém hình quạt nằm ngang.</summary>
    public static Node3D Slash(Color tint, float radius, float life)
    {
        var mi = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = radius * 0.7f, OuterRadius = radius, Rings = 16, RingSegments = 4 },
            MaterialOverride = Glow(tint, 3f, 0.9f),
            Scale = new Vector3(1f, 0.04f, 1f)
        };
        mi.Ready += () => mi.CreateTween().TweenProperty(mi.MaterialOverride, "albedo_color:a", 0f, life);
        return mi;
    }

    public static OmniLight3D Light(Color tint, float energy, float range, float life)
    {
        var l = new OmniLight3D { LightColor = tint, LightEnergy = energy, OmniRange = range, ShadowEnabled = false };
        l.Ready += () => l.CreateTween().TweenProperty(l, "light_energy", 0f, life);
        return l;
    }
}
