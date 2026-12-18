using System.Collections.Generic;
using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Hạt môi trường (lá rơi, bụi hương lấp lánh...) bám theo điểm nhìn của camera.
/// Hạt sinh ra ở toạ độ thế giới (không theo emitter) nên khi camera di chuyển, lá vẫn rơi tự nhiên tại chỗ.
/// </summary>
public partial class AmbientParticleField : Node3D
{
    private readonly Dictionary<AmbientParticleKind, GpuParticles3D> _emitters = new();

    /// <summary>Bật đúng các loại hạt được yêu cầu; loại khác tắt dần (để hạt đang bay rơi nốt).</summary>
    public void SetKinds(IReadOnlyCollection<AmbientParticleKind> kinds)
    {
        foreach (var (kind, emitter) in _emitters)
            emitter.Emitting = Contains(kinds, kind);
        foreach (var kind in kinds)
        {
            if (_emitters.ContainsKey(kind)) continue;
            var emitter = kind == AmbientParticleKind.FallingLeaves ? BuildLeaves() : BuildDustMotes();
            _emitters[kind] = emitter;
            AddChild(emitter);
        }
    }

    public override void _Process(double delta)
    {
        // Wc3Camera là cha của Camera3D, vị trí của nó chính là điểm camera đang nhìn xuống
        if (GetViewport()?.GetCamera3D()?.GetParent() is Node3D focus)
            GlobalPosition = focus.GlobalPosition;
    }

    private static bool Contains(IReadOnlyCollection<AmbientParticleKind> kinds, AmbientParticleKind kind)
    {
        foreach (var k in kinds) if (k == kind) return true;
        return false;
    }

    /// <summary>Lá thông khô/lá phong nâu đỏ chao lượn chậm, xoay tròn khi rơi.</summary>
    private static GpuParticles3D BuildLeaves()
    {
        var colors = new Gradient();
        colors.SetColor(0, new Color(0.72f, 0.46f, 0.18f));
        colors.SetColor(1, new Color(0.55f, 0.22f, 0.12f));
        colors.AddPoint(0.5f, new Color(0.80f, 0.62f, 0.24f));

        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(26f, 5f, 26f),
            Direction = new Vector3(0.6f, -1f, 0.25f),
            Spread = 25f,
            InitialVelocityMin = 0.6f,
            InitialVelocityMax = 1.4f,
            Gravity = new Vector3(0.35f, -0.55f, 0.12f),
            TurbulenceEnabled = true,
            TurbulenceNoiseStrength = 1.4f,
            TurbulenceNoiseScale = 6f,
            TurbulenceInfluenceMin = 0.05f,
            TurbulenceInfluenceMax = 0.18f,
            AngleMin = 0f,
            AngleMax = 360f,
            AngularVelocityMin = -160f,
            AngularVelocityMax = 160f,
            ScaleMin = 0.7f,
            ScaleMax = 1.3f,
            ColorInitialRamp = new GradientTexture1D { Gradient = colors },
        };
        var material = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = 0.8f,
            AlbedoTexture = LeafShape(),
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold = 0.5f,
        };
        return new GpuParticles3D
        {
            Name = "FallingLeaves",
            Amount = 140,
            Lifetime = 9.0,
            Preprocess = 9.0,
            Position = new Vector3(0f, 9f, 0f),
            LocalCoords = false,
            VisibilityAabb = new Aabb(new Vector3(-40f, -20f, -40f), new Vector3(80f, 40f, 80f)),
            ProcessMaterial = process,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.26f, 0.13f), Material = material },
        };
    }

    /// <summary>Bụi hương/phấn nắng: chấm sáng ấm lơ lửng sát mặt đất, phát sáng nhẹ để bắt glow.</summary>
    private static GpuParticles3D BuildDustMotes()
    {
        var fade = new Gradient();
        fade.SetColor(0, new Color(1f, 0.85f, 0.55f, 0f));
        fade.SetColor(1, new Color(1f, 0.85f, 0.55f, 0f));
        fade.AddPoint(0.3f, new Color(1f, 0.85f, 0.55f, 1f));
        fade.AddPoint(0.7f, new Color(1f, 0.85f, 0.55f, 1f));

        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(18f, 1.6f, 18f),
            Direction = new Vector3(0f, 1f, 0f),
            Spread = 180f,
            InitialVelocityMin = 0.05f,
            InitialVelocityMax = 0.25f,
            Gravity = Vector3.Zero,
            TurbulenceEnabled = true,
            TurbulenceNoiseStrength = 0.6f,
            TurbulenceInfluenceMin = 0.02f,
            TurbulenceInfluenceMax = 0.06f,
            ScaleMin = 0.5f,
            ScaleMax = 1.2f,
            ColorRamp = new GradientTexture1D { Gradient = fade },
        };
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoTexture = SoftDot(),
            AlbedoColor = new Color(1.6f, 1.4f, 1.0f),
        };
        return new GpuParticles3D
        {
            Name = "DustMotes",
            Amount = 90,
            Lifetime = 6.0,
            Preprocess = 6.0,
            Position = new Vector3(0f, 1.8f, 0f),
            LocalCoords = false,
            VisibilityAabb = new Aabb(new Vector3(-30f, -10f, -30f), new Vector3(60f, 20f, 60f)),
            ProcessMaterial = process,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.07f, 0.07f), Material = material },
        };
    }

    /// <summary>Hình lá elip nhọn hai đầu, vẽ thủ tục để không cần asset ngoài.</summary>
    private static ImageTexture LeafShape()
    {
        const int w = 32, h = 16;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w * 2f - 1f;
            float v = (y + 0.5f) / h * 2f - 1f;
            float halfWidth = 1f - u * u; // thon dần về hai đầu
            bool inside = Mathf.Abs(v) <= halfWidth;
            float vein = Mathf.Abs(v) < 0.12f ? 0.8f : 1f; // gân giữa sẫm hơn
            img.SetPixel(x, y, inside ? new Color(vein, vein, vein, 1f) : new Color(1f, 1f, 1f, 0f));
        }
        return ImageTexture.CreateFromImage(img);
    }

    private static GradientTexture2D SoftDot()
    {
        var g = new Gradient();
        g.SetColor(0, new Color(1f, 1f, 1f, 1f));
        g.SetColor(1, new Color(1f, 1f, 1f, 0f));
        return new GradientTexture2D
        {
            Gradient = g,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Width = 32,
            Height = 32,
        };
    }
}
