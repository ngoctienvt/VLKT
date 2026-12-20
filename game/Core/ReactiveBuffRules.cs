using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Bật ReactiveBuff của các kỹ năng đã học khi bị đánh thường hoặc khi thi triển kỹ năng chỉ định.</summary>
public static class ReactiveBuffRules
{
    public static void OnAttacked(CombatEntity victim) => Fire(victim, r => r.OnAttacked);

    public static void OnCast(CombatEntity caster, string castSkillId) => Fire(caster, r => r.OnCastSkillIds.Contains(castSkillId));

    private static void Fire(CombatEntity e, System.Func<ReactiveBuffDef, bool> match)
    {
        if (!e.IsAlive || e.SkillCatalog == null) return;
        foreach (var (id, lv) in e.SkillLevels.ToList())
        {
            if (lv <= 0 || !e.SkillCatalog.TryGetValue(id, out var sk) || sk.ReactiveBuff is not { } r || !match(r)) continue;
            if (e.Buffs.ActiveBuffs.Any(b => b.Def.Id == r.Buff.Id)) continue;
            var def = r.Buff.CloneDefinition();
            foreach (var m in r.BuffMods) def.Modifiers.Add(new StatModifier(def.Id, m.Stat, m.At(lv)));
            e.Buffs.Apply(def, e.Id);
        }
    }
}
