using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Đường bay hiển thị của Khinh Công, theo đúng map gốc (zxl/wbyx0): cung đối xứng 1280×u×(1−u) wc3 (đỉnh 5m),
/// đúng thời gian lướt của host, nhân vật giữ thẳng người và phát clip "walk" ở tốc độ thường (SetUnitAnimation "walk",
/// không đổi time scale). Bản trước thêm ngả người / nhún / chân gần như dừng ở đỉnh nên nhìn như giơ chân và ngả sau.
/// </summary>
public static class KhinhCongJumpArc
{
    /// <summary>Thời gian bay hiển thị (s) = thời gian lướt của host.</summary>
    public static double VisualSeconds(double hostSeconds) => hostSeconds <= 0 ? 0 : hostSeconds;

    /// <summary>Độ cao đỉnh (m): map gốc luôn 1280/4 = 320 wc3 = 5m, không phụ thuộc cự li.</summary>
    public static float Peak(float maxPeak, float distance) => maxPeak <= 0 ? 0 : maxPeak;

    /// <summary>Hệ số độ cao 0..1 tại tiến độ u: 4u(1−u) (đỉnh giữa đường bay).</summary>
    public static float HeightFactor(float u)
    {
        u = Mathf.Clamp(u, 0f, 1f);
        return 4f * u * (1f - u);
    }

    /// <summary>Map gốc không ngả người khi bay.</summary>
    public static float LeanRadians(float u) => 0f;

    /// <summary>Clip "walk" phát ở tốc độ thường suốt đường bay.</summary>
    public static float LegSpeed(float u) => 1f;
}
