namespace VLKT.Core;

/// <summary>Lực chiến tách theo nguồn (JASS VsF): đúng các chỗ map gốc cộng, cấp độ và chỉ số nhân vật không tính.</summary>
public readonly record struct CombatPower(long Gear, long MatTich, long KimXa, long Companion, long ChuyenSinh)
{
    public long Total => Gear + MatTich + KimXa + Companion + ChuyenSinh;
}

/// <summary>
/// Công thức lực chiến của map gốc. Bản gốc cộng dồn từng lần (VsF) rồi dựng lại y hệt khi nạp nhân vật
/// (zoY trang bị, z_m mật tịch, zza Kim Xà, zEc đồng hành, z1G chuyển sinh), nên ở đây tính thẳng từ trạng thái.
/// </summary>
public static class CombatPowerCalculator
{
    /// <summary>VsF: mỗi 1.300 lực chiến lên một bậc xưng hiệu, từ 80.600 trở lên là bậc cuối.</summary>
    public const int PowerPerRank = 1300, RankCount = 63;
    private const long TopRankPower = 80600;

    public const int CaoCapManual = 3000, ManualLevel = 30, SocketedYeuQuyet = 300;
    public const int KimXaTier = 600, KimXaEnhance = 100, Rebirth = 2000;

    public static CombatPower Of(ProgressionState p, Inventory inv, IReadOnlyDictionary<string, ItemDefinition> items) => new(
        inv.Equipped.Values.Sum(i => (long)(items.GetValueOrDefault(i.ItemId)?.Rank?.Power(i.EnhanceLevel) ?? 0)),
        ManualPower(p),
        p.KimXa.Where(k => k.Tier > 0).Sum(k => (long)KimXaTier * k.Tier + KimXaEnhance * k.Enhance),
        p.CompanionTraining.Power,
        (long)Rebirth * p.ChuyenSinh);

    /// <summary>z_H: (bậc − 1) × 3.000 + cấp × 30 + 300 mỗi yếu quyết đang khảm.</summary>
    public static long ManualPower(ProgressionState p) => p.MatTichTier <= 0 ? 0
        : (p.MatTichTier - 1L) * CaoCapManual + (long)p.MatTichLevel * ManualLevel + (long)p.YeuQuyetSlots.Count(i => i > 0) * SocketedYeuQuyet;

    /// <summary>Kq: bậc xưng hiệu 1..63, cũng là số thứ tự hình xunghieutex.</summary>
    public static int RankOf(long power) => power >= TopRankPower ? RankCount : (int)(Math.Max(0, power) / PowerPerRank) + 1;

    public static string RankIcon(int rank) => $"icons/xunghieu/xunghieutex{Math.Clamp(rank, 1, RankCount)}.png";
}
