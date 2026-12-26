using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Một giai đoạn hoặc cơ chế của trận: khi nào, chuyện gì xảy ra, nên làm gì.</summary>
public sealed record BossNote(string When, string What, string Do = "");

/// <summary>Thông tin học boss, dựng từ dữ liệu đang chạy nên máy khách cũng tính được mà không cần host gửi thêm.</summary>
public sealed record BossGuide(string UnitId, CombatStats Stats, double AttackRange, IReadOnlyList<BossMove> Moves, IReadOnlyList<BossNote> Phases, IReadOnlyList<BossNote> Mechanics)
{
    /// <summary>Boss chỉ về chỗ khi rời điểm xuất hiện quá xa (MobAiController.OnDamagedBy, z84).</summary>
    public const double LeashMeters = 4000.0 / 64;

    /// <summary>Công kích dùng để tính chiêu: nội công nếu boss đánh nội, ngược lại ngoại công.</summary>
    public double Attack => Math.Max(Stats.NgoaiCong, Stats.NoiKich);

    /// <summary>Sát thương mỗi lần trúng, chưa trừ phòng thủ của người chơi.</summary>
    public double HitDamage(BossMove move, bool enraged) => Attack * move.HitScale * (enraged && move.RageScales ? BossRageRules.SkillMult : 1);

    /// <summary>null khi unit không có trong danh mục. chuyenSinh là bậc của con boss đang đứng đó (snapshot).</summary>
    public static BossGuide? For(ContentDatabase db, string unitId, int chuyenSinh, ElementType element)
    {
        if (db.Sandbox?.Units.GetValueOrDefault(unitId) is not { } cat) return null;
        return new BossGuide(unitId, DungeonMobStats.BuildBoss(cat, chuyenSinh, element), cat.AttackRange,
            BossMoveText.Of(MobSkillCatalog.For(unitId)), CommonPhases, BossMechanicNotes.For(db, unitId));
    }

    private static string Pct(double v) => $"{Math.Round(v * 100)}%";

    public static readonly IReadOnlyList<BossNote> CommonPhases = new[]
    {
        new BossNote($"Trên {Pct(BossRageRules.HpThreshold)} sinh lực", "Boss đánh bình thường. Hồi chiêu xong thì ưu tiên Tức thì, rồi Theo hướng, rồi Nhắm vị trí.",
            "Học nhịp chiêu ở giai đoạn này. Sau chiêu Nhắm vị trí khoảng 2 giây thường có chiêu Theo hướng."),
        new BossNote($"Từ {Pct(BossRageRules.HpThreshold)} sinh lực: Cuồng Bạo",
            $"Chiêu mạnh gấp {Wiki.WikiContext.Num(BossRageRules.SkillMult)} lần, chạy và đánh nhanh hơn 50%. Quái đứng trong {Math.Round(BossRageRules.AuraRadius)} m cũng nhanh hơn 50%.",
            "Dọn quái nhỏ và hồi đầy sinh lực trước khi đẩy boss xuống mốc này."),
        new BossNote("Khi boss hạ một người chơi", $"Boss hồi {Pct(BossRageRules.KillHealPct)} sinh lực, lên lại trên {Pct(BossRageRules.HpThreshold)} thì hết Cuồng Bạo. Boss thế giới không được hồi.", "Đừng để ai gục ở cuối trận."),
        new BossNote($"Khi kéo boss đi quá {Math.Round(LeashMeters)} m", "Boss có thể quay về chỗ cũ và hồi đầy sinh lực. Boss thế giới giữ nguyên máu đã mất.", "Đánh gần chỗ boss xuất hiện."),
    };
}
