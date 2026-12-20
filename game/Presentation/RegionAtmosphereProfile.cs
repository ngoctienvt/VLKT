using Godot;

namespace VLKT.Presentation;

/// <summary>Loại hạt môi trường bay quanh camera, tạo "chất" riêng cho từng khu.</summary>
public enum AmbientParticleKind { FallingLeaves, DustMotes }

/// <summary>
/// Hồ sơ không khí của một khu vực: mặt trời, bầu trời, ánh sáng nền, sương, hậu kỳ và hạt môi trường.
/// Mọi trường số/màu đều nội suy được để chuyển khu mượt (xem <see cref="Lerp"/>).
/// Độ cao sương tính tương đối so với mặt đất điểm hồi sinh của khu, vì địa hình WC3 có cao độ tuyệt đối khác nhau.
/// </summary>
public sealed record RegionAtmosphereProfile
{
    public string Id { get; init; } = "default";

    // Mặt trời: góc nghiêng (pitch, radian, âm = chiếu xuống) và hướng (yaw, radian)
    public float SunPitch { get; init; } = -1.2418f;
    public float SunYaw { get; init; } = 0.55f;
    public float SunEnergy { get; init; } = 1.0754f;
    public Color SunColor { get; init; } = new(1.0f, 0.9793f, 0.9493f);
    public float ShadowOpacity { get; init; } = 0.42f;

    // Bầu trời thủ tục
    public Color SkyTop { get; init; } = new(0.385f, 0.454f, 0.55f);
    public Color SkyHorizon { get; init; } = new(0.6463f, 0.6558f, 0.6708f);
    public Color GroundHorizon { get; init; } = new(0.6463f, 0.6558f, 0.6708f);
    public Color GroundBottom { get; init; } = new(0.2f, 0.169f, 0.133f);

    // Ánh sáng nền: trộn giữa ánh sáng lấy từ bầu trời (mặt hướng lên nhận màu trời, mặt hướng xuống nhận màu đất)
    // và màu phẳng AmbientColor. AmbientSkyContribution = 1 là chỉ lấy từ trời.
    public Color AmbientColor { get; init; } = new(0.76f, 0.80f, 0.84f);
    // Năng lượng chỉ nhân phần màu phẳng; 0.74 bù cho trời xanh nhạt hơn màu phẳng cũ (0.62, không lấy từ trời)
    // để mặt đất ở các khu dùng hồ sơ mặc định giữ độ sáng như trước.
    public float AmbientEnergy { get; init; } = 0.74f;
    public float AmbientSkyContribution { get; init; } = 0.6f;

    // Sương theo độ sâu: trong vùng chơi (gần camera) giữ trong, chỉ phủ dần phần xa như mực loãng.
    // FogDensity = độ đậm tối đa ở xa (0..1). Camera WC3 cách đất 30–60m nên không dùng sương hàm mũ (làm đục cả mặt đất).
    public float FogDensity { get; init; }
    public float FogDepthBegin { get; init; } = 80f;
    public float FogDepthEnd { get; init; } = 300f;
    public Color FogColor { get; init; } = new(0.8f, 0.8f, 0.8f);
    public float FogSunScatter { get; init; }
    public float FogAerialPerspective { get; init; }
    public float FogSkyAffect { get; init; } = 1f;
    public float FogHeightAboveGround { get; init; } = 2f;
    public float FogHeightDensity { get; init; }

    // Sương thể tích (tia nắng xuyên tán cây)
    public float VolumetricDensity { get; init; }
    public Color VolumetricAlbedo { get; init; } = new(0.82f, 0.88f, 0.96f);
    public float VolumetricAnisotropy { get; init; } = 0.2f;

    // Hậu kỳ
    public float Exposure { get; init; } = 1.02f;
    public float Contrast { get; init; } = 1.02f;
    public float Saturation { get; init; } = 1.02f;
    public float GlowIntensity { get; init; } = 0.25f;
    public float GlowBloom { get; init; } = 0.06f;

    // Chỉnh màu (split-toning): nhân sắc vào vùng tối và vùng sáng; tông được chuẩn hoá độ sáng nên chỉ đổi sắc.
    // Cả hai màu xám/trắng = không chỉnh (xem RegionColorGradingLut).
    public Color GradeShadowTint { get; init; } = Colors.White;
    public Color GradeHighlightTint { get; init; } = Colors.White;

    /// <summary>Hạt môi trường của khu; mảng rỗng = không có.</summary>
    public AmbientParticleKind[] Particles { get; init; } = System.Array.Empty<AmbientParticleKind>();

    public bool UsesFog => FogDensity > 0.0001f || FogHeightDensity > 0.0001f;
    public bool UsesVolumetricFog => VolumetricDensity > 0.0001f;

    /// <summary>Nội suy hai hồ sơ; hạt môi trường lấy theo đích (đổi ngay đầu quá trình chuyển).</summary>
    public static RegionAtmosphereProfile Lerp(RegionAtmosphereProfile a, RegionAtmosphereProfile b, float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return new RegionAtmosphereProfile
        {
            Id = b.Id,
            SunPitch = Mathf.LerpAngle(a.SunPitch, b.SunPitch, t),
            SunYaw = Mathf.LerpAngle(a.SunYaw, b.SunYaw, t),
            SunEnergy = Mathf.Lerp(a.SunEnergy, b.SunEnergy, t),
            SunColor = a.SunColor.Lerp(b.SunColor, t),
            ShadowOpacity = Mathf.Lerp(a.ShadowOpacity, b.ShadowOpacity, t),
            SkyTop = a.SkyTop.Lerp(b.SkyTop, t),
            SkyHorizon = a.SkyHorizon.Lerp(b.SkyHorizon, t),
            GroundHorizon = a.GroundHorizon.Lerp(b.GroundHorizon, t),
            GroundBottom = a.GroundBottom.Lerp(b.GroundBottom, t),
            AmbientColor = a.AmbientColor.Lerp(b.AmbientColor, t),
            AmbientEnergy = Mathf.Lerp(a.AmbientEnergy, b.AmbientEnergy, t),
            AmbientSkyContribution = Mathf.Lerp(a.AmbientSkyContribution, b.AmbientSkyContribution, t),
            FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
            FogDepthBegin = Mathf.Lerp(a.FogDepthBegin, b.FogDepthBegin, t),
            FogDepthEnd = Mathf.Lerp(a.FogDepthEnd, b.FogDepthEnd, t),
            FogColor = a.FogColor.Lerp(b.FogColor, t),
            FogSunScatter = Mathf.Lerp(a.FogSunScatter, b.FogSunScatter, t),
            FogAerialPerspective = Mathf.Lerp(a.FogAerialPerspective, b.FogAerialPerspective, t),
            FogSkyAffect = Mathf.Lerp(a.FogSkyAffect, b.FogSkyAffect, t),
            FogHeightAboveGround = Mathf.Lerp(a.FogHeightAboveGround, b.FogHeightAboveGround, t),
            FogHeightDensity = Mathf.Lerp(a.FogHeightDensity, b.FogHeightDensity, t),
            VolumetricDensity = Mathf.Lerp(a.VolumetricDensity, b.VolumetricDensity, t),
            VolumetricAlbedo = a.VolumetricAlbedo.Lerp(b.VolumetricAlbedo, t),
            VolumetricAnisotropy = Mathf.Lerp(a.VolumetricAnisotropy, b.VolumetricAnisotropy, t),
            Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t),
            Contrast = Mathf.Lerp(a.Contrast, b.Contrast, t),
            Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t),
            GlowIntensity = Mathf.Lerp(a.GlowIntensity, b.GlowIntensity, t),
            GlowBloom = Mathf.Lerp(a.GlowBloom, b.GlowBloom, t),
            GradeShadowTint = a.GradeShadowTint.Lerp(b.GradeShadowTint, t),
            GradeHighlightTint = a.GradeHighlightTint.Lerp(b.GradeHighlightTint, t),
            Particles = b.Particles,
        };
    }
}
