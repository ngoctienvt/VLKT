namespace VLKT.Core;

/// <summary>Nhiệm vụ lặp lại nào nhận được ngay lúc này; Sổ Nhiệm Vụ chỉ làm sáng những mục đó.</summary>
public static class RepeatableQuestAvailability
{
    public static bool CanTake(string key, CombatEntity hero, ProgressionState p)
    {
        var st = p.Repeatable;
        return key switch
        {
            "da_tau" => st.DaTauSelector == 0,
            "su_mon" => !string.IsNullOrEmpty(hero.SectId) && !st.SuMonActive,
            "bang_hoi" => p.GuildLevel >= GuildQuestRules.MinGuildLevel && (st.GuildItemSel == 0 || st.GuildMobSel == 0 || st.GuildDungeon == 0),
            // Hiệp Khách Hành tự ghi nhận việc làm, không phải nhận: sáng khi có rương chờ lấy.
            "hkh" => HiepKhachHanhRules.Reached(p.HiepKhach.Points) > p.HiepKhach.Claimed,
            _ => false,
        };
    }
}
