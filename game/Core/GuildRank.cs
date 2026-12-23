namespace VLKT.Core;

/// <summary>
/// Cấp bang hội (z_e, nn1fg): tính thẳng từ điểm cống hiến bang (cL[6] = <see cref="ProgressionState.HiepNghia"/>).
/// Map gốc không có bước lập hay gia nhập bang: đủ 1.000 cống hiến là có bang hội cấp 1.
/// </summary>
public static class GuildRank
{
    public const int MaxLevel = 10;

    // cH[0..10]
    private static readonly int[] Required = { 0, 1_000, 4_000, 8_000, 16_000, 26_000, 40_000, 64_000, 90_000, 130_000, 180_000 };

    // Tooltip của huy hiệu ZStx theo cấp.
    private static readonly string[] Names =
        { "", "Kết Nghĩa", "Huề Thủ", "Kim Lan", "Tề Tâm", "Đồng Hưởng", "Phó Hỏa", "Quần Hùng", "Hợp Mưu", "Chí Khí", "Đồng Cừu" };

    /// <summary>Trần cống hiến (Vsg kẹp ở cH[10]).</summary>
    public static int MaxContribution => Required[MaxLevel];

    public static int RequiredFor(int level) => Required[Math.Clamp(level, 0, MaxLevel)];

    public static int LevelOf(int contribution)
    {
        int level = MaxLevel;
        while (level > 0 && contribution < Required[level]) level--;
        return level;
    }

    public static string NameOf(int level) => Names[Math.Clamp(level, 0, MaxLevel)];

    /// <summary>nn1fg: từ cấp 3, Phá địch và Vô cụ cùng tăng 2% + 3% × (cấp − 2).</summary>
    public static double BonusPct(int level) => level < 3 ? 0 : .02 + .03 * (level - 2);

    internal static IEnumerable<StatModifier> Modifiers(int level)
    {
        double bonus = BonusPct(level);
        if (bonus <= 0) yield break;
        yield return new StatModifier("bang_hoi", StatKey.PhaDichPct, bonus);
        yield return new StatModifier("bang_hoi", StatKey.VoCuPct, bonus);
    }
}
