using System;

namespace VLKT.Core;

/// <summary>Hộ thân bằng nội lực (B017, zqd L105952). Giữ nguyên các nhánh kẹp của JASS.</summary>
public static class ManaShieldRules
{
    /// <summary>Trả về sát thương còn lại sau khi nội lực hút bớt; trừ nội lực của victim.</summary>
    public static double Apply(CombatEntity victim, double damage)
    {
        if (damage <= 0 || !victim.IsPlayer) return damage;
        foreach (var b in victim.Buffs.ActiveBuffs)
        {
            var d = b.Def;
            if (d.ManaShieldAbsorbBase <= 0 && d.ManaShieldAbsorbPerLevel <= 0) continue;
            int lv = d.ManaShieldLevelSkillId.Length > 0 ? victim.SkillLevels.GetValueOrDefault(d.ManaShieldLevelSkillId, 0) : 0;
            double ratio = d.ManaShieldRatioBase + d.ManaShieldRatioPerLevel * lv;
            if (ratio <= 0) return damage;
            double absorb = damage * (d.ManaShieldAbsorbBase + d.ManaShieldAbsorbPerLevel * lv);
            double cost = absorb / ratio;
            double mana = victim.CurrentMp;
            double maxMana = victim.GetEffectiveStats().MaxMp;
            if (maxMana <= 0 || mana / maxMana <= 0.3) return damage;
            if (cost > mana) { cost = mana; absorb = mana * ratio; }
            if (cost > maxMana * 0.3) { cost -= maxMana * 0.3; absorb = cost * ratio; }
            if (absorb <= 0) return damage;
            // uO ô 6 của chính người chịu đòn (Vô Ngã Pháp Quyết): nội lực tiêu hao × (1 − qo%).
            if (victim.MatTich.UO(6)) cost *= 1 - victim.MatTich.Qo(6) * 0.01;
            victim.CurrentMp = mana - cost;
            return damage - absorb;
        }
        return damage;
    }
}
