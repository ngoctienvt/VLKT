using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Luật tiềm năng riêng của một phái (map gốc: các nhánh B2[lk]==mã trong hàm cộng Sức mạnh / Gân cốt / Nội công / Thân pháp).
/// Mỗi Step điểm của Potential cộng PerPoint vào Stat, áp mọi lúc, không phụ thuộc kỹ năng đã học.
/// </summary>
public sealed class PotentialRule
{
    public StatKey Potential { get; set; }
    public StatKey Stat { get; set; }
    public double PerPoint { get; set; }
    /// <summary>Số điểm tiềm năng cho mỗi lần cộng (vd. 20 thân pháp → +1% tốc độ xuất chiêu); 1 = mỗi điểm.</summary>
    public int Step { get; set; } = 1;

    public double ValueFor(double potentialPoints)
        => PerPoint * (Step <= 1 ? potentialPoints : Math.Floor(potentialPoints / Step));
}

/// <summary>Bảng luật tiềm năng theo phái (và theo nhánh khi nhánh có mã B2 riêng), nạp từ sects.json lúc tải nội dung.</summary>
public static class SectPotentialRules
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<PotentialRule>> BySect = new();

    private static string BranchKey(string sectId, string branchId) => $"{sectId}:{branchId}";

    public static void Register(string sectId, IReadOnlyList<PotentialRule> rules) => BySect[sectId] = rules;

    public static void Register(string sectId, string branchId, IReadOnlyList<PotentialRule> rules)
    {
        if (!string.IsNullOrEmpty(branchId))
            BySect[BranchKey(sectId, branchId)] = rules;
    }

    public static IReadOnlyList<PotentialRule> For(string sectId, string? branchId = null)
    {
        if (string.IsNullOrEmpty(sectId)) return Array.Empty<PotentialRule>();
        if (!string.IsNullOrEmpty(branchId) && BySect.TryGetValue(BranchKey(sectId, branchId), out var br))
            return br;
        return BySect.TryGetValue(sectId, out var r) ? r : Array.Empty<PotentialRule>();
    }
}
