using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Đường bay hiển thị của Khinh Công (chỉ phần hình ảnh; vị trí/thời gian gameplay vẫn theo host).
/// Map gốc dùng cung đối xứng 1280×u×(1-u) wc3, đỉnh 5m bất kể cự li, nên cú nhảy ngắn bị vọt lên rồi rơi bụp.
/// Ở đây: đỉnh tăng theo cự li (trần = đỉnh gốc), bật lên nhanh, lơ lửng ở đỉnh, rồi hạ xuống êm chân.
/// </summary>
public static class KhinhCongJumpArc
{
    /// <summary>Thời gian bay hiển thị tối thiểu (s): cú nhảy ngắn vẫn có đủ nhịp bật–lơ lửng–tiếp đất.</summary>
    public const double MinVisualSeconds = 0.42;

    /// <summary>Phần thời gian bay hiển thị được kéo dài thêm so với thời gian lướt của host.</summary>
    public const double VisualStretch = 1.25;

    /// <summary>Tỉ lệ thời gian lúc lên tới đỉnh (&lt; 0.5: lên nhanh, xuống chậm).</summary>
    public const float ApexAt = 0.4f;

    /// <summary>Thời gian bay hiển thị (s) từ thời gian lướt thật của host.</summary>
    public static double VisualSeconds(double hostSeconds) =>
        hostSeconds <= 0 ? 0 : System.Math.Max(MinVisualSeconds, hostSeconds * VisualStretch);

    /// <summary>Độ cao đỉnh theo cự li (m): 1.2m + 0.45×cự li, không quá đỉnh gốc.</summary>
    public static float Peak(float maxPeak, float distance) =>
        maxPeak <= 0 ? 0 : Mathf.Min(maxPeak, 1.2f + 0.45f * Mathf.Max(0, distance));

    /// <summary>Hệ số độ cao 0..1 tại tiến độ u (0..1): lên ease-out, xuống smoothstep (lơ lửng ở đỉnh, chạm đất êm).</summary>
    public static float HeightFactor(float u)
    {
        u = Mathf.Clamp(u, 0f, 1f);
        if (u < ApexAt)
        {
            float s = 1f - u / ApexAt;
            return 1f - s * s * s;
        }
        float t = (u - ApexAt) / (1f - ApexAt);
        return 1f - t * t * (3f - 2f * t);
    }

    /// <summary>Góc ngả người (rad, dương = ngả về trước): lao tới lúc bật, thẳng dần ở đỉnh, hơi ngả sau khi đưa chân tiếp đất.</summary>
    public static float LeanRadians(float u)
    {
        u = Mathf.Clamp(u, 0f, 1f);
        const float launch = 0.38f, apex = 0.14f, landing = -0.12f;
        return u < ApexAt
            ? Mathf.Lerp(launch, apex, u / ApexAt)
            : Mathf.Lerp(apex, landing, Mathf.SmoothStep(0f, 1f, (u - ApexAt) / (1f - ApexAt)));
    }

    /// <summary>Tốc độ clip chân trên không: đạp mạnh lúc bật, gần như dừng ở đỉnh, duỗi dần khi hạ.</summary>
    public static float LegSpeed(float u)
    {
        u = Mathf.Clamp(u, 0f, 1f);
        return u < 0.15f ? 0.9f : u < 0.7f ? 0.12f : 0.45f;
    }
}
