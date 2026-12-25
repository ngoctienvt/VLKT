using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Trường của SkillEffectDef cho cổ thuật Ngũ Độc Cổ Sư (map gốc: mỗi cổ gắn một ability đánh dấu như PJpR Độc Cổ,
/// OKnP Thi Cổ, KvUW Tàm Cổ; vòng lặp của cổ dừng khi ability đó bị gỡ hoặc bị thi triển đè).
/// </summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Gỡ các buff này khỏi người nhận trước khi gắn buff (cổ phòng ngự loại trừ nhau: Hương/Yêu/Huyễn Cổ).</summary>
    public List<string> RemoveTargetBuffIds { get; set; } = new();

    /// <summary>
    /// Đòn trễ / các đợt chỉ chạy khi mục tiêu còn buff dấu này, và buff đó do chính lần thi triển này gắn
    /// (thi triển đè lên mục tiêu thì vòng lặp cũ dừng, như VcK của Độc Cổ).
    /// </summary>
    public string BoundToTargetBuff { get; set; } = "";
    /// <summary>
    /// Cùng BoundToTargetBuff: thay vì bỏ đòn khi dấu mất (hết hạn, bị giải, mục tiêu chết), nổ ngay tại vị trí mục tiêu
    /// (Tàm Cổ nX34: nổ khi hết giờ, khi KvUW bị gỡ hoặc khi mục tiêu chết). Tâm đòn bám theo mục tiêu.
    /// </summary>
    public bool BoundDetonate { get; set; }

    /// <summary>HitBuffs mang DealtDamageReflectFlat = (Base + PerLevel × cấp) × Nội công × hệ số tag (Thi Cổ zoX: (18+2L) × GetHeroInt × zVS).</summary>
    public double HitBuffDealtReflectNoiCongBase { get; set; }
    public double HitBuffDealtReflectNoiCongPerLevel { get; set; }
    /// <summary>Mục tiêu cao hơn người thi triển đúng chừng này cấp chuyển sinh thì giá trị trên giảm một nửa (rD2av: qi − qg == 1 → .5).</summary>
    public int HitBuffHalfAtChuyenSinhDiff { get; set; }

    /// <summary>Gắn thêm theo trạng thái mục tiêu lúc trúng: chọn mục đầu tiên mà mục tiêu có đủ RequireTargetBuffs (Tàm Cổ zBV).</summary>
    public List<ConditionalHitBuffDef> ConditionalHitBuffs { get; set; } = new();

    /// <summary>Số lần triệt tiêu khống chế của Buff theo cấp (Yêu Cổ: 13 + 2L).</summary>
    public int BuffControlChargesBase { get; set; }
    public int BuffControlChargesPerLevel { get; set; }

    /// <summary>Sát thương cơ sở và ApplyBuff tính thời gian / chỉ số / phụ hiệu theo cấp của kỹ năng này thay vì cấp chiêu đang thi triển (0 nếu chưa học).</summary>
    public string LevelFromSkillId { get; set; } = "";
}

public sealed class ConditionalHitBuffDef
{
    public List<string> RequireTargetBuffs { get; set; } = new();
    /// <summary>Buff gắn lên mục tiêu.</summary>
    public BuffDefinition? TargetBuff { get; set; }
    /// <summary>Buff gắn lên chính người thi triển (Tàm Cổ + Thi Cổ: z8m(STX, Bu, −.25) trên người thi triển).</summary>
    public BuffDefinition? CasterBuff { get; set; }
}
