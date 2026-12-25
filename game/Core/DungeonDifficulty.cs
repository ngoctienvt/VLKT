using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Độ khó (bậc chuyển sinh) người đăng ký tự chọn cho phụ bản, từ bậc của mình trở xuống. Luật riêng của bản remake;
/// không chọn thì vẫn theo người thấp nhất trong đội như map gốc (<see cref="DungeonRewards.PartyCs"/>).
/// </summary>
public static class DungeonDifficulty
{
    /// <summary>Không chọn: theo người thấp nhất trong đội.</summary>
    public const int Auto = -1;

    /// <summary>Khu mở không có bậc chung; Yêu Tháp đã định bậc theo từng tầng và tiến độ leo.</summary>
    public static bool CanChoose(DungeonDefinition def) => !def.OpenZone && !def.ResumesProgress;

    /// <summary>Bậc cao nhất chọn được. Test Nhanh mở tới ải đòi chuyển sinh cao nhất.</summary>
    public static int Highest(DungeonDefinition def, int ownCs, bool testMode)
    {
        int own = Math.Max(ownCs, def.ReqChuyenSinh);
        return testMode ? Math.Max(own, HighestStageCs(def)) : own;
    }

    public static int HighestStageCs(DungeonDefinition def)
        => def.Stages.Select(st => Math.Max(st.MinChuyenSinh, st.MemberMinChuyenSinh)).DefaultIfEmpty(0).Max();

    /// <summary>Các bậc chọn được, cao xuống thấp.</summary>
    public static IEnumerable<int> Choices(DungeonDefinition def, int ownCs, bool testMode)
    {
        if (!CanChoose(def)) yield break;
        for (int cs = Highest(def, ownCs, testMode); cs >= def.ReqChuyenSinh; cs--) yield return cs;
    }

    /// <summary>Đưa lựa chọn máy khách gửi lên về khoảng cho phép; <see cref="Auto"/> nếu không chọn hoặc không chọn được.</summary>
    public static int Resolve(DungeonDefinition def, int chosenCs, int ownCs, bool testMode)
        => chosenCs < 0 || !CanChoose(def) ? Auto : Math.Clamp(chosenCs, def.ReqChuyenSinh, Highest(def, ownCs, testMode));
}
