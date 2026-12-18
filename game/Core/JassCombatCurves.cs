using System;

namespace VLKT.Core;

/// <summary>
/// Công thức lõi chiến đấu chép nguyên từ JASS map gốc (war3map.readable.j). Mọi tỉ lệ ở thang 0–100 như map.
/// Hàm thuần, không lăn ngẫu nhiên, để test và để UI hiện % giống bảng chọn mục tiêu (zbV).
/// </summary>
public static class JassCombatCurves
{
    /// <summary>Số điểm mỗi tiềm năng anh hùng có sẵn khi tạo (z8t/z8k/z8Y/z8Z(hero, 10, true) lúc khởi tạo).</summary>
    public const int StartingPotential = 10;

    /// <summary>Tốc chạy gốc của mọi anh hùng môn phái (unit H000..H00I umvs = 280; JASS SaveReal(cO, hero, oh, $118)).</summary>
    public const double HeroBaseMoveSpeed = 280;

    /// <summary>Trần tốc đánh Bf (z8X).</summary>
    public const double MaxAttackSpeed = 400;

    /// <summary>Hiệu né D = ED×(1+Oc) − E6×(1+Od) (zqc).</summary>
    public static double DodgeDelta(CombatStats attacker, CombatStats defender)
        => defender.NeTranh * (1 + defender.NeTranhPct) - attacker.ChinhXac * (1 + attacker.ChinhXacPct);

    /// <summary>Hiệu bạo C = ES×(1+On) − E8×(1+Bj) (zql).</summary>
    public static double CritDelta(CombatStats attacker, CombatStats defender)
        => attacker.BaoKich * (1 + attacker.BaoKichPct) - defender.PhongThuBaoKich * (1 + defender.PhongThuBaoKichPct);

    /// <summary>Đường cong không kẹp, dùng cho phần % hiển thị (zbV).</summary>
    public static double DodgeCurve(double d) => d * 0.1 / (d * 0.1 + 500) * 100;

    public static double CritCurve(double c) => c * 0.05 / (c * 0.05 + 30) * 100;

    /// <summary>
    /// Tỉ lệ né (0–100) của zqc sau khi kẹp. Lưu ý JASS: vượt 40 + Dtc thì về 40 (không phải 40 + Dtc).
    /// </summary>
    public static double DodgeChancePct(double delta, double capBonus)
    {
        if (delta <= 0) return 5;
        double v = DodgeCurve(delta);
        if (v > 40 + capBonus) return 40;
        return v < 5 ? 5 : v;
    }

    /// <summary>Tỉ lệ bạo (0–100) của zql sau khi kẹp; cùng quirk trần như né.</summary>
    public static double CritChancePct(double delta, double capBonus)
    {
        if (delta <= 0) return 5;
        double v = CritCurve(delta);
        if (v > 40 + capBonus) return 40;
        return v < 5 ? 5 : v;
    }

    /// <summary>Tỉ lệ bạo khi đánh mục tiêu không có phòng thủ bạo kích (hiển thị cửa sổ nhân vật).</summary>
    public static double SelfCritPct(CombatStats s) => CritChancePct(s.BaoKich * (1 + s.BaoKichPct), s.CritCapBonus);

    /// <summary>Tỉ lệ né trước đối phương không có chính xác.</summary>
    public static double SelfDodgePct(CombatStats s) => DodgeChancePct(s.NeTranh * (1 + s.NeTranhPct), s.DodgeCapBonus);

    /// <summary>Hệ số bạo zqF: E7 − EV, kẹp 1,3–4.</summary>
    public static double CritMultiplier(double critDamage, double critDamageReduce)
        => Math.Clamp(critDamage - critDamageReduce, 1.3, 4.0);

    /// <summary>Bf mà Thân pháp cho (z8Z): R2I(400 × 0,06TP / (0,06TP + 50)).</summary>
    public static double AttackSpeedFromThanPhap(double thanPhap)
        => thanPhap <= 0 ? 0 : Math.Truncate(thanPhap * 0.06 / (thanPhap * 0.06 + 50) * MaxAttackSpeed);

    /// <summary>Hồi chiêu đánh thường của anh hùng (z8X): R2I(500 − Bf) × 0,005 giây, Bf ≤ 400.</summary>
    public static double HeroAttackCooldown(double bf)
        => Math.Truncate(500 - Math.Min(bf, MaxAttackSpeed)) * 0.005;
}
