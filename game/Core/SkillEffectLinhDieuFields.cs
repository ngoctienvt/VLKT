namespace VLKT.Core;

/// <summary>Trường của SkillEffectDef cho chiêu Thúy Yên Linh Nữ dựa theo Linh Điêu (VWH, hệ số theo ngũ hành).</summary>
public sealed partial class SkillEffectDef
{
    /// <summary>Ngũ hành sát thương lấy theo Linh Điêu của người thi triển (VWH: Vô hệ khi chưa có ngũ hành).</summary>
    public bool ElementFromLinhDieu { get; set; }
    /// <summary>Linh Điêu mang ngũ hành này thì sát thương nhân LinhDieuBonusMult (vd. Tử Kim ×1.5, Thanh Mộc ×1.3).</summary>
    public ElementType? LinhDieuBonusElement { get; set; }
    public double LinhDieuBonusMult { get; set; } = 1;
    /// <summary>Hệ số phụ hiệu chỉ nhân vào đợt cuối (xmn7: proc chỉ tung khi De4 == 1).</summary>
    public bool ProcFinalWaveOnly { get; set; }
}
