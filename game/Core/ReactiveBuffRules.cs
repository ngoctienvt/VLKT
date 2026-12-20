using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Bật ReactiveBuff của các kỹ năng đã học khi bị đánh thường hoặc khi thi triển kỹ năng chỉ định.</summary>
public static class ReactiveBuffRules
{
    public static void OnAttacked(CombatEntity victim, Random? rng = null) => Fire(victim, r => r.OnAttacked, rng);

    /// <summary>Gọi khi victim sắp nhận sát thương (trước khi hóa giải / trừ máu), vd. Tục Mệnh Quyết F21o.</summary>
    public static void OnDamaged(CombatEntity victim) => Fire(victim, r => r.OnDamaged);

    public static void OnCast(CombatEntity caster, string castSkillId) => Fire(caster, r => r.OnCastSkillIds.Contains(castSkillId));

    private static void Fire(CombatEntity e, System.Func<ReactiveBuffDef, bool> match, Random? rng = null)
    {
        if (!e.IsAlive || e.SkillCatalog == null) return;
        foreach (var (id, lv) in e.SkillLevels.ToList())
        {
            if (lv <= 0 || !e.SkillCatalog.TryGetValue(id, out var sk) || sk.ReactiveBuff is not { } r0 || !match(r0)) continue;
            var r = MatTichSkillMods.Apply(sk, e, () => (rng ?? Random.Shared).NextDouble() * 100).ReactiveBuff!;
            if (!r.Enabled) continue;
            string cdKey = r.CooldownKey.Length > 0 ? r.CooldownKey : id;
            if (e.Buffs.ActiveBuffs.Any(b => b.Def.Id == r.Buff.Id)) continue;
            if (r.RequireBuffId.Length > 0 && !e.Buffs.ActiveBuffs.Any(b => b.Def.Id == r.RequireBuffId)) continue;
            if (r.YeuQuyetSlot > 0 && (!e.MatTich.W9(r.YeuQuyetSlot) || (rng ?? Random.Shared).NextDouble() * 100 > e.MatTich.Qd(r.YeuQuyetSlot))) continue;
            if (e.SkillCooldowns.GetValueOrDefault(cdKey, 0) > 0) continue;
            if (r.HpPctAtMost > 0)
            {
                double max = e.GetEffectiveStats().MaxHp;
                if (max <= 0 || e.CurrentHp / max * 100.0 > r.HpPctAtMost) continue;
            }
            var def = r.Buff.CloneDefinition();
            if (r.DurationBase != 0 || r.DurationPerLevel != 0) def.Duration = r.DurationBase + r.DurationPerLevel * lv;
            double cd = r.CooldownBase + r.CooldownPerLevel * lv;
            if (cd > 0) e.SkillCooldowns[cdKey] = cd;
            foreach (var m in r.BuffMods) def.Modifiers.Add(new StatModifier(def.Id, m.Stat, m.At(lv)));
            if (r.OwnStatPctMods.Count > 0)
            {
                var st = e.GetEffectiveStats();
                foreach (var m in r.OwnStatPctMods)
                    def.Modifiers.Add(new StatModifier(def.Id, m.Stat, Math.Floor(m.Pct * StatOf(st, m.Stat))));
            }
            e.Buffs.Apply(def, e.Id);
            if (r.HealPctMaxHp > 0)
            {
                double max = e.GetEffectiveStats().MaxHp;
                e.CurrentHp = Math.Min(max, e.CurrentHp + r.HealPctMaxHp * max);
            }
        }
    }

    private static double StatOf(CombatStats s, StatKey k) => k switch
    {
        StatKey.NgoaiPhong => s.NgoaiPhong, StatKey.NoiPhong => s.NoiPhong,
        StatKey.NgoaiCong => s.NgoaiCong, StatKey.NoiKich => s.NoiKich,
        StatKey.MaxHp => s.MaxHp, StatKey.MaxMp => s.MaxMp, _ => 0
    };
}
