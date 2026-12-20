using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Bật ReactiveBuff của các kỹ năng đã học khi bị đánh thường hoặc khi thi triển kỹ năng chỉ định.</summary>
public static class ReactiveBuffRules
{
    public static void OnAttacked(CombatEntity victim) => Fire(victim, r => r.OnAttacked);

    /// <summary>Gọi khi victim sắp nhận sát thương (trước khi hóa giải / trừ máu), vd. Tục Mệnh Quyết F21o.</summary>
    public static void OnDamaged(CombatEntity victim) => Fire(victim, r => r.OnDamaged);

    public static void OnCast(CombatEntity caster, string castSkillId) => Fire(caster, r => r.OnCastSkillIds.Contains(castSkillId));

    private static void Fire(CombatEntity e, System.Func<ReactiveBuffDef, bool> match)
    {
        if (!e.IsAlive || e.SkillCatalog == null) return;
        foreach (var (id, lv) in e.SkillLevels.ToList())
        {
            if (lv <= 0 || !e.SkillCatalog.TryGetValue(id, out var sk) || sk.ReactiveBuff is not { } r || !match(r)) continue;
            if (e.Buffs.ActiveBuffs.Any(b => b.Def.Id == r.Buff.Id)) continue;
            if (e.SkillCooldowns.GetValueOrDefault(id, 0) > 0) continue;
            if (r.HpPctAtMost > 0)
            {
                double max = e.GetEffectiveStats().MaxHp;
                if (max <= 0 || e.CurrentHp / max * 100.0 > r.HpPctAtMost) continue;
            }
            var def = r.Buff.CloneDefinition();
            if (r.DurationBase != 0 || r.DurationPerLevel != 0) def.Duration = r.DurationBase + r.DurationPerLevel * lv;
            double cd = r.CooldownBase + r.CooldownPerLevel * lv;
            if (cd > 0) e.SkillCooldowns[id] = cd;
            foreach (var m in r.BuffMods) def.Modifiers.Add(new StatModifier(def.Id, m.Stat, m.At(lv)));
            e.Buffs.Apply(def, e.Id);
        }
    }
}
