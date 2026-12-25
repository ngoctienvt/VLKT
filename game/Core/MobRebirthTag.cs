namespace VLKT.Core;

/// <summary>Quái hơn người xem bao nhiêu chuyển sinh, theo mốc phạt sát thương của <see cref="GameDifficulty.RebirthGapMult"/>.</summary>
public enum RebirthDanger { Fair, Higher, TooHigh }

/// <summary>Nhãn chuyển sinh trên quái và boss phụ bản.</summary>
public static class MobRebirthTag
{
    /// <summary>Quái của phụ bản: mọi thực thể phụ bản tạo ra, cùng khu mở Quỷ Môn Hồi Lang.</summary>
    public static bool InDungeon(string mobId, double x, double z) => mobId.StartsWith("dg_", System.StringComparison.Ordinal) || QuyMonZone.Contains(x, z);

    public static RebirthDanger DangerOf(int heroCs, int mobCs) => (mobCs - heroCs) switch { <= 0 => RebirthDanger.Fair, 1 => RebirthDanger.Higher, _ => RebirthDanger.TooHigh };

    /// <summary>Chữ trên đầu: boss ghi đầy đủ, quái thường ghi gọn để bãi đông không rối.</summary>
    public static string Overhead(int mobCs, bool boss) => boss ? Full(mobCs) : $"CS{mobCs}";

    public static string Full(int mobCs) => mobCs > 0 ? $"Chuyển Sinh {mobCs}" : "Chưa Chuyển Sinh";

    /// <summary>Lời nhắc khi bị phạt sát thương; rỗng khi không bị.</summary>
    public static string Penalty(int heroCs, int mobCs)
    {
        double mult = GameDifficulty.RebirthGapMult(heroCs, mobCs);
        return mult >= 1 ? "" : $"Hơn bạn {mobCs - heroCs} chuyển sinh: bạn chỉ gây {mult * 100:0}% sát thương";
    }

    /// <summary>Chuyển sinh của quái ở ải này, theo đúng cách phụ bản dựng quái và boss.</summary>
    public static int OfStage(DungeonDefinition def, DungeonStageDef? stage, int dungeonCs)
        => stage == null ? dungeonCs
            : stage.MobUnitId.Length > 0 ? DungeonMobStats.MobTier(def, stage, dungeonCs, stage.MobUnitId)
            : stage.BossChuyenSinh ?? dungeonCs;
}
