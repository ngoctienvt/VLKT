using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Vệt gió theo người khi bay Khinh Công: hạt sáng mềm phát ở ngực, nằm lại trong không gian thế giới rồi tan,
/// tạo thành dải khí kéo dài theo quỹ đạo bay.
/// </summary>
public static class KhinhCongAirTrail
{
    private const float ChestHeight = 0.95f;
    private const float Lifetime = 0.5f;

    private static StandardMaterial3D? _material;

    /// <summary>Gắn vệt gió vào ModelRoot (đi theo độ cao bay); trả về node để dừng phát khi tiếp đất.</summary>
    public static CpuParticles3D Attach(Node3D modelRoot)
    {
        var p = new CpuParticles3D
        {
            Name = "KhinhCongTrail",
            Amount = 48,
            Lifetime = Lifetime,
            LocalCoords = false,
            Mesh = new QuadMesh { Size = new Vector2(0.55f, 0.55f), Material = SoftGlow() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.28f,
            Direction = Vector3.Up,
            Spread = 180f,
            InitialVelocityMin = 0.05f,
            InitialVelocityMax = 0.35f,
            Gravity = new Vector3(0, 0.4f, 0),
            ScaleAmountMin = 0.7f,
            ScaleAmountMax = 1.3f,
            ScaleAmountCurve = ShrinkCurve(),
            ColorRamp = FadeRamp(),
            Position = new Vector3(0, ChestHeight, 0),
            Emitting = true
        };
        modelRoot.AddChild(p);
        return p;
    }

    /// <summary>Ngừng phát; hạt còn lại tan hết rồi node tự giải phóng.</summary>
    public static void Stop(CpuParticles3D trail)
    {
        if (!GodotObject.IsInstanceValid(trail)) return;
        trail.Emitting = false;
        trail.GetTree()?.CreateTimer(Lifetime + 0.1).Connect("timeout", Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(trail)) trail.QueueFree();
        }));
    }

    private static StandardMaterial3D SoftGlow() => _material ??= new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        VertexColorUseAsAlbedo = true,
        AlbedoTexture = new GradientTexture2D
        {
            Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } },
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
            Width = 64,
            Height = 64
        },
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = false
    };

    /// <summary>Trắng ngả xanh ngọc (khí Phong), mờ dần về 0.</summary>
    private static Gradient FadeRamp() => new()
    {
        Colors = new[] { new Color(0.85f, 1f, 0.97f, 0.55f), new Color(0.6f, 0.95f, 0.9f, 0.3f), new Color(0.5f, 0.85f, 0.9f, 0f) },
        Offsets = new[] { 0f, 0.45f, 1f }
    };

    private static Curve ShrinkCurve()
    {
        var c = new Curve();
        c.AddPoint(new Vector2(0, 1f));
        c.AddPoint(new Vector2(1, 0.35f));
        return c;
    }
}
