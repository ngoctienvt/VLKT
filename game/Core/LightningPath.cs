using System;
using System.Numerics;

namespace VLKT.Core;

/// <summary>
/// Dãy số ngẫu nhiên tất định theo (seed, kênh), chuyển từ Eteru-ThreeJS-VFX (combat/math.js stream + core/rng.js lcg, Apache-2.0).
/// Mỗi kênh độc lập nên rút thêm số ở kênh này không làm đổi hình ở kênh khác; cùng seed luôn cho cùng hình.
/// </summary>
public sealed class VfxStream
{
    private uint _s;

    public VfxStream(uint seed, int channel)
    {
        unchecked
        {
            uint x = seed ^ ((uint)(channel + 1) * 0x9e3779b1u);
            x = (x ^ (x >> 16)) * 0x7feb352d;
            x = (x ^ (x >> 15)) * 0x846ca68b;
            _s = x ^ (x >> 16);
        }
    }

    /// <summary>Số trong [0, 1) (LCG hằng số Numerical Recipes).</summary>
    public float Next()
    {
        unchecked { _s = _s * 1664525u + 1013904223u; }
        return (float)(_s / 4294967296.0);
    }
}

/// <summary>Hàm làm mượt dùng chung cho nhịp hiệu ứng (như Eteru: sat = kẹp 0..1, smooth = smoothstep bậc 3).</summary>
public static class VfxEase
{
    public static float Sat(float x) => Math.Clamp(x, 0f, 1f);

    public static float Smooth(float x)
    {
        float u = Sat(x);
        return u * u * (3 - 2 * u);
    }
}

/// <summary>
/// Đường tâm tia sét theo cách của Eteru (combat/lightning.js trace): chia đôi đoạn thẳng nhiều tầng, độ lệch giảm 0.655 lần mỗi tầng.
/// Khúc cong lớn lấy từ kênh "shape" cố định; răng cưa nhỏ đổi theo nhịp chớp (tick) và trộn mượt giữa hai nhịp (morph),
/// nên tia nhấp nháy mà vẫn giữ dáng.
/// </summary>
public static class LightningPath
{
    /// <summary>Hệ số giảm biên độ mỗi tầng chia đôi.</summary>
    public const float OctaveFalloff = 0.655f;
    /// <summary>Tỉ lệ biên độ đổi theo nhịp chớp ở tầng thô nhất; tăng 0.23 mỗi tầng (tới 1).</summary>
    public const float FirstFlickerShare = 0.18f;
    public const float FlickerShareStep = 0.23f;

    /// <summary>
    /// Điền <paramref name="path"/> (độ dài 2^k + 1) từ <paramref name="from"/> tới <paramref name="to"/>.
    /// side/normal: hai trục vuông góc với hướng tia, độ lệch nằm trong mặt phẳng này.
    /// </summary>
    public static void Trace(Vector3[] path, Vector3 from, Vector3 to, float amount, Vector3 side, Vector3 normal,
        uint seed, int key, int tick, float morph)
    {
        int n = path.Length - 1;
        if (n < 1) throw new ArgumentException("path needs at least two points", nameof(path));
        if ((n & (n - 1)) != 0) throw new ArgumentException("path length must be 2^k + 1", nameof(path));
        path[0] = from;
        path[n] = to;
        var shape = new VfxStream(seed, key);
        var a = new VfxStream(seed, key + 1000 + tick);
        var b = new VfxStream(seed, key + 1001 + tick);
        float change = FirstFlickerShare;
        for (int step = n / 2; step >= 1; step /= 2)
        {
            for (int i = step; i < n; i += 2 * step)
            {
                float x = shape.Next() - 0.5f, y = shape.Next() - 0.5f;
                float dx = (a.Next() * (1 - morph) + b.Next() * morph - 0.5f) * change + x * (1 - change * 0.53f);
                float dy = (a.Next() * (1 - morph) + b.Next() * morph - 0.5f) * change + y * (1 - change * 0.53f);
                path[i] = Vector3.Lerp(path[i - step], path[i + step], 0.5f) + side * (dx * amount) + normal * (dy * amount);
            }
            change = Math.Min(1f, change + FlickerShareStep);
            amount *= OctaveFalloff;
        }
    }

    /// <summary>Hai trục vuông góc với hướng from→to (giống Eteru: tránh trục đứng khi tia gần thẳng đứng).</summary>
    public static (Vector3 Side, Vector3 Normal) Frame(Vector3 from, Vector3 to)
    {
        var forward = Vector3.Normalize(to - from);
        var refAxis = Math.Abs(forward.Y) > 0.94f ? Vector3.UnitX : Vector3.UnitY;
        var side = Vector3.Normalize(Vector3.Cross(forward, refAxis));
        var normal = Vector3.Normalize(Vector3.Cross(side, forward));
        return (side, normal);
    }

    /// <summary>
    /// Độ lệch ngang tối đa có thể của một điểm so với dây cung: tổng biên độ các tầng.
    /// Mỗi trục một tầng lệch ≤ 0.5·(1 + 0.47·change)·amount ≤ 0.735·amount; hai trục nên nhân √2.
    /// </summary>
    public static float MaxDeviation(float amount, int segments)
    {
        float total = 0, amp = amount;
        for (int step = segments / 2; step >= 1; step /= 2) { total += amp * 0.735f * MathF.Sqrt(2); amp *= OctaveFalloff; }
        return total;
    }
}
