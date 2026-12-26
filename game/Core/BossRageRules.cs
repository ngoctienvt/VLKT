using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Cuồng Bạo của boss theo map gốc ('M2Ar' BOSS_CUONG_BAO, khóa DsP):
/// - Boss (UNIT_TYPE_TAUREN) bị sát thương khi máu ≤ 50% thì gầm (RoarCaster) và nhận ability Cuồng Bạo.
/// - Ability là Endurance Aura: đồng minh trong 900wc3 (14,0625 m) +50% tốc chạy, +50% tốc đánh.
/// - Kỹ năng boss (z0X/z0K/z0C) nhân OV = 1,5 khi đang Cuồng Bạo.
/// - Mất khi boss bị kéo về chỗ (z84) hoặc khi giết người chơi xong máu hồi lên trên 50%.
/// - Quái (không phải người chơi) giết người chơi thì hồi thêm 15% máu tối đa.
/// </summary>
public static class BossRageRules
{
    public const string AuraBuffId = "boss_cuong_bao";
    public const double HpThreshold = 0.5;
    public const double AuraRadius = 900.0 / 64.0;
    public const double SkillMult = 1.5;
    public const double KillHealPct = 0.15;

    /// <summary>Boss vừa nhận sát thương: bật Cuồng Bạo nếu máu ≤ 50%. Trả về true khi vừa bật.</summary>
    public static bool OnBossDamaged(CombatEntity boss)
    {
        if (!boss.IsBoss || !boss.IsAlive || boss.Enraged) return false;
        if (boss.CurrentHp / (boss.GetEffectiveStats().MaxHp + 1) > HpThreshold) return false;
        boss.Enraged = true;
        return true;
    }

    /// <summary>Kỹ năng boss nhân 1,5 khi Cuồng Bạo (map gốc kH7x: OV).</summary>
    public static double SkillDamageMult(CombatEntity caster) => caster.Enraged ? SkillMult : 1.0;

    /// <summary>Boss về chỗ và hồi đầy máu (z84): mất Cuồng Bạo.</summary>
    public static void OnLeashReset(CombatEntity boss) => boss.Enraged = false;

    /// <summary>Quái giết người chơi: hồi 15% máu tối đa; boss lên trên 50% thì mất Cuồng Bạo.</summary>
    public static void OnKilledHero(CombatEntity killer)
    {
        if (killer.IsPlayer || !killer.IsAlive || killer.KeepsWounds) return;
        double max = killer.GetEffectiveStats().MaxHp;
        double ratio = Math.Min(1.0, killer.CurrentHp / max + KillHealPct);
        killer.CurrentHp = max * ratio;
        if (killer.Enraged && ratio > HpThreshold) killer.Enraged = false;
    }

    /// <summary>Hào quang: cập nhật buff cho quái đồng minh trong bán kính của các boss đang Cuồng Bạo.</summary>
    public static void ApplyAura(IEnumerable<CombatEntity> entities)
        => ApplyAura(entities as IReadOnlyList<CombatEntity> ?? new List<CombatEntity>(entities));

    public static void ApplyAura(IReadOnlyList<CombatEntity> list)
    {
        List<CombatEntity>? bosses = null;
        foreach (var b in list)
            if (b.Enraged && b.IsAlive) (bosses ??= new()).Add(b);
        foreach (var e in list)
        {
            if (e.IsPlayer || !e.IsAlive) continue;
            bool inAura = false;
            if (bosses != null)
                foreach (var b in bosses)
                    if (b.Team == e.Team && double.Hypot(b.X - e.X, b.Z - e.Z) <= AuraRadius) { inAura = true; break; }
            bool has = false;
            var buffs = e.Buffs.ActiveBuffs;
            for (int i = 0; i < buffs.Count && !has; i++) has = buffs[i].Def.Id == AuraBuffId;
            if (!inAura && !has) continue;
            if (inAura && !has) e.Buffs.Apply(Aura, e.Id);
            else if (!inAura && has) e.Buffs.Remove(AuraBuffId);
        }
    }

    public static readonly BuffDefinition Aura = new()
    {
        Id = AuraBuffId, Name = "Cuồng Bạo", Dispellable = false, Duration = 1e9,
        Modifiers = new List<StatModifier>
        {
            new(AuraBuffId, StatKey.TocChayPct, 0.5),
            new(AuraBuffId, StatKey.TocDanhPct, 0.5)
        }
    };
}
