using System;

namespace VLKT.Core;

/// <summary>
/// Chiêu quay đầu bắn ra sau lưng (map gốc zEq/uZ03i): quay 180° lúc ra chiêu, bắn theo hướng đó rồi quay lại hướng cũ.
/// </summary>
public static class RearShotRules
{
    /// <summary>Đủ xa để độ trễ vị trí giữa client và host không làm lệch hướng mặt.</summary>
    private const double AimDistance = 100;

    public static bool IsRearShot(SkillDefinition skill) => skill.Cast is { RearTurnSeconds: > 0 };

    /// <summary>Điểm nằm phía đối diện (tx, tz) qua người thi triển: quay mặt về đó thì tên bay về (tx, tz).</summary>
    public static (double X, double Z) Opposite(double x, double z, double tx, double tz)
    {
        double dx = x - tx, dz = z - tz, d = double.Hypot(dx, dz);
        return d < 1e-6 ? (x, z) : (x + dx / d * AimDistance, z + dz / d * AimDistance);
    }

    /// <summary>Điểm phía trước mặt, dùng khi người chơi bấm chiêu: giữ nguyên hướng đang đứng.</summary>
    public static (double X, double Z) Ahead(double x, double z, double facingDeg)
    {
        double r = facingDeg * Math.PI / 180;
        return (x + Math.Cos(r) * AimDistance, z - Math.Sin(r) * AimDistance);
    }
}
