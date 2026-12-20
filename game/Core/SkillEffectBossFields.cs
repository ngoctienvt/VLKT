using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Trường của SkillEffectDef cho các hàm boss phase 5 (dịch chuyển theo đòn, vùng nổ lặp tại chỗ).</summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Mỗi đợt người thi triển dịch ngay tới tâm đòn trước khi quét (map gốc SetUnitX/Y(boss, x, y) rồi
    /// GroupEnumUnitsInRange tại đó, vd. zge, zlB, zlF).</summary>
    public bool CasterTeleportsToCenter { get; set; }
    /// <summary>&gt;= 0: sau đợt cuối chừng này giây, đưa người thi triển về vị trí lúc thi triển (zge: SetUnitX/Y(DqC, DqA)).
    /// Âm = không đưa về.</summary>
    public double CasterReturnAfterSeconds { get; set; } = -1;
    /// <summary>&gt; 0: sau mỗi đợt, tâm các đợt sau chuyển tới vị trí một anh hùng địch trong bán kính này quanh tâm vừa đánh
    /// (zlB/zlF: GroupEnumUnitsInRange 800 + IsUnitType HERO); không có ai thì giữ tâm cũ.</summary>
    public double ChaseHeroRadius { get; set; }
    /// <summary>Số lần đánh thêm tại đúng tâm đã chốt của mỗi đợt (vùng tồn tại nhiều nhịp, vd. zHU zH3: 6 nhịp mỗi 1s → 5).</summary>
    public int RepeatTicks { get; set; }
    public double RepeatInterval { get; set; }
}
