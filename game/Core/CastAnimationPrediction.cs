namespace VLKT.Core;

/// <summary>
/// Máy khách đoán trước động tác ra chiêu của chính mình để diễn ngay khi bấm, không chờ host.
/// Chỉ đoán khi chắc host sẽ nhận (đã học, không bị động, hết hồi, đủ nội lực / Cổ / vật phẩm, có mục tiêu khi cần);
/// host vẫn quyết định thật, đoán sai thì máy khách huỷ động tác khi hết hạn chờ.
/// Động tác giống host: clip gốc của chiêu (nếu có) hoặc "Spell" (xem CombatWorld.TryCast).
/// </summary>
public static class CastAnimationPrediction
{
    /// <summary>Quá thời gian này mà host chưa xác nhận thì coi như host từ chối chiêu.</summary>
    public const double ConfirmTimeoutSeconds = 0.8;

    public static string? PredictAnimState(SkillDefinition skill, CombatEntity caster, bool hasUnitTarget)
    {
        if (!caster.IsAlive || skill.IsPassive) return null;
        int lv = caster.SkillLevels.GetValueOrDefault(skill.Id, 0);
        if (lv <= 0) return null;
        var spec = skill.Cast;
        if (spec?.Targeting == SkillTargeting.Unit && !hasUnitTarget) return null;
        if (!caster.FreeCasting)
        {
            if (caster.SkillCooldowns.GetValueOrDefault(skill.Id, 0) > 0) return null;
            if (caster.CurrentMp < skill.ManaAtLevel(lv)) return null;
            if (skill.NoKhiCost > 0 && caster.NoKhi < skill.NoKhiCost) return null;
            // Thiếu Cổ / vật phẩm thì host từ chối (CombatWorld.TryCast): không diễn động tác.
            if (skill.CoCost is { } cc && caster.CoMau != null && caster.CoMau.Count(cc.Kind) < cc.CountAt(lv)) return null;
            if (skill.ItemCost is { } ic && caster.Inventory != null && caster.Inventory.CountOf(ic.ItemId) < ic.CountFor(null)) return null;
        }
        if (spec != null && spec.Anim != "")
            return SkillCastSpec.ClipState(spec.Anim, spec.AnimSpeedFor(caster.GetEffectiveStats().TocDoXuatChieuPct));
        return "Spell";
    }

    /// <summary>Hai trạng thái là cùng một động tác (bỏ qua tốc độ clip, vì máy khách có thể tính tốc độ lệch chút ít).</summary>
    public static bool SameAction(string a, string b)
    {
        static string Name(string s) { int i = s.IndexOf('*'); return i < 0 ? s : s[..i]; }
        return Name(a) == Name(b);
    }
}
