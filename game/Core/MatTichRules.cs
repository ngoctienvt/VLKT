namespace VLKT.Core;

/// <summary>Nhận và đột phá Mật Tịch môn phái (JASS z_2, z_i). Lên từng cấp (z_g) chỉ bằng Tu Chân Yếu Quyết hoặc Nhân Sâm Quả.</summary>
public static class MatTichRules
{
    public const int MaxLevel = 100;
    public const int TuChanItem = 193;
    public const int BreakthroughItem = 241;
    public const int BreakthroughGold = 500;
    public const int BreakthroughSuMon = 60000;
    public const int BreakthroughRebirth = 3;

    /// <summary>z_2: chỉ mốc 50 nhiệm vụ Sư Môn gọi tới. False nếu đã có mật tịch.</summary>
    public static bool Grant(ProgressionState p)
    {
        p.Repeatable.HasMatTich = true;
        if (p.MatTichTier > 0) return false;
        p.MatTichTier = 1;
        p.MatTichLevel = 1;
        return true;
    }

    /// <summary>Bản lưu cũ đã nhận mốc 50 nhưng chưa được trao mật tịch thì trao bù.</summary>
    public static void RestoreMissing(ProgressionState p)
    {
        if (p.Repeatable.HasMatTich && p.MatTichTier <= 0) Grant(p);
    }

    /// <summary>Điều kiện đột phá Cao Cấp còn thiếu, rỗng khi đã đủ.</summary>
    public static string MissingForBreakthrough(ProgressionState p, Inventory inv, string scrollId)
    {
        if (p.MatTichTier >= 2) return "Bạn đã sở hữu Mật Tịch Cao Cấp rồi!";
        if (p.MatTichTier < 1 || p.MatTichLevel < MaxLevel) return $"Yêu cầu Mật Tịch Sơ Cấp đạt cấp {MaxLevel}!";
        if (p.ChuyenSinh < BreakthroughRebirth) return $"Yêu cầu chuyển sinh {BreakthroughRebirth}!";
        if (inv.Gold < BreakthroughGold || p.SuMonPoints < BreakthroughSuMon)
            return $"Yêu cầu {BreakthroughGold} vàng và {BreakthroughSuMon:N0} điểm sư môn!";
        return inv.CountOf(scrollId) < 1 ? "Cần mang theo Thiên Tàng Quyển trong hành trang!" : "";
    }

    /// <summary>z_i: tốn 500 vàng và 1 Thiên Tàng Quyển; điểm sư môn chỉ xét, không trừ.</summary>
    public static bool Breakthrough(ProgressionState p, Inventory inv, string scrollId, out string message)
    {
        message = MissingForBreakthrough(p, inv, scrollId);
        if (message.Length > 0) return false;
        if (!inv.TryConsume(scrollId, 1)) { message = "Cần mang theo Thiên Tàng Quyển trong hành trang!"; return false; }
        inv.Gold -= BreakthroughGold;
        p.MatTichTier = 2;
        p.MatTichLevel = 1;
        message = "Nâng cấp Mật Tịch Cao Cấp thành công!";
        return true;
    }
}
