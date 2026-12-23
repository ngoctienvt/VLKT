namespace VLKT.Core;

/// <summary>Nguồn gốc của một lần mất máu, để bảng đo sát thương xếp dòng.</summary>
public enum DamageOrigin { Skill, BasicAttack, JianghuTome, Pet, Companion, Reflect, Mechanic }

/// <summary>Quan hệ ngũ hành của đòn: có lợi (hệ số &gt; 1), bất lợi (&lt; 1), trung tính (= 1), hoặc đòn không xét hệ.</summary>
public enum ElementRelation { None, Neutral, Advantage, Disadvantage }

/// <summary>
/// Nhãn của một lần gây sát thương. PetUnit: mã loại thú ra đòn (rỗng nếu chính nhân vật đánh).
/// Name: tên hiển thị khi SkillId không phải mã kỹ năng (độc chỉ biết mã buff).
/// ElementMult null: đòn không xét ngũ hành (độc sát, Quang, trừ % sinh lực, phản đòn, Hiệp Khách).
/// </summary>
public readonly record struct DamageTag(DamageOrigin Origin, string SkillId = "", string PetUnit = "", string Name = "",
    bool IsDot = false, bool IsHpLoss = false, double? ElementMult = null)
{
    /// <summary>Nhãn suy từ mã nguồn khi nơi gây sát thương không ghi rõ.</summary>
    public static DamageTag FromSource(string skillId) =>
        skillId == "reflect" ? new(DamageOrigin.Reflect) : new(DamageOrigin.Skill, skillId);

    /// <summary>Hệ số ngũ hành để hiển thị; null khi công thức không nhân hệ số này (DamageCalculator trả 1 cho độc và Quang).</summary>
    public static double? ElementOf(DamageResult result, DamageKind kind, bool quang = false) =>
        quang || kind == DamageKind.Poison ? null : result.ElementMultiplier;

    public static ElementRelation RelationOf(double? mult) => mult switch
    {
        null => ElementRelation.None,
        > 1 + 1e-9 => ElementRelation.Advantage,
        < 1 - 1e-9 => ElementRelation.Disadvantage,
        _ => ElementRelation.Neutral,
    };
}

/// <summary>Một lần nạn nhân thật sự mất máu. Credited: người được tính công (chủ của thú), null nếu do cơ chế.</summary>
public sealed record DamageReport(CombatEntity? Credited, CombatEntity Victim, double HpLost, DamageTag Tag);
