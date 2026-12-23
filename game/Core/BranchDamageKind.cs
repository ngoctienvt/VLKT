namespace VLKT.Core;

/// <summary>
/// Loại sát thương của nhánh lấy từ chính bộ chiêu nhánh đó học, vì nhãn trong sects.json là nhãn viết tay
/// và ghi ngược ở vài nhánh (Tịnh Y, Vũ Tiên ghi nội công trong khi mọi chiêu JASS đều tính bằng z8U, tức ngoại công).
/// </summary>
public static class BranchDamageKind
{
    internal static void Apply(ContentDatabase db)
    {
        foreach (var branch in db.Sects.Values.SelectMany(s => s.Branches))
            branch.PrimaryDamageKind = Of(db, branch);
    }

    /// <summary>Nhánh ghi độc giữ nhãn độc nếu thật sự có chiêu gây độc. Chưa có chiêu gây sát thương thì giữ nhãn cũ.</summary>
    public static DamageKind Of(ContentDatabase db, SectBranchDef branch)
    {
        // Hệ số 1 là giá trị mặc định của hiệu ứng không gây sát thương.
        var effects = branch.SkillIds.Select(id => db.Skills.GetValueOrDefault(id)).OfType<SkillDefinition>()
            .Where(k => !k.IsPassive).SelectMany(k => k.Effects).Where(e => e.StatScale > 1).ToList();
        if (branch.PrimaryDamageKind == DamageKind.Poison && effects.Any(e => e.DamageKind == DamageKind.Poison)) return DamageKind.Poison;
        return effects.Where(e => e.DamageKind != DamageKind.Poison).GroupBy(e => e.DamageKind)
            .OrderByDescending(g => g.Sum(e => e.StatScale)).FirstOrDefault()?.Key ?? branch.PrimaryDamageKind;
    }
}
