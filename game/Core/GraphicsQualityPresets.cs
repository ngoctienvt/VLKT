namespace VLKT.Core;

/// <summary>Mức chất lượng đồ hoạ người chơi chọn trong Cài đặt. Cao = hình như trước khi có tuỳ chọn này.</summary>
public enum GraphicsQuality { Low = 0, Medium = 1, High = 2 }

/// <summary>Những thứ tốn GPU được bật/tắt theo từng mức.</summary>
public sealed record GraphicsQualityPreset(
    bool Shadows, int ShadowSplits, float ShadowMaxDistance,
    bool Ssao, bool Glow, int Msaa3D, bool VolumetricFog);

public static class GraphicsQualityPresets
{
    public static GraphicsQualityPreset For(GraphicsQuality quality) => quality switch
    {
        // Thấp: tắt bóng, SSAO, glow, khử răng cưa MSAA, sương thể tích; còn FXAA (rẻ).
        GraphicsQuality.Low => new(Shadows: false, ShadowSplits: 2, ShadowMaxDistance: 60f,
            Ssao: false, Glow: false, Msaa3D: 0, VolumetricFog: false),
        // Trung bình: bóng 2 tầng phủ vùng nhìn mặc định (25–55 m), bỏ SSAO, MSAA và sương thể tích.
        GraphicsQuality.Medium => new(Shadows: true, ShadowSplits: 2, ShadowMaxDistance: 70f,
            Ssao: false, Glow: true, Msaa3D: 0, VolumetricFog: false),
        _ => new(Shadows: true, ShadowSplits: 4, ShadowMaxDistance: 120f,
            Ssao: true, Glow: true, Msaa3D: 2, VolumetricFog: true),
    };
}
