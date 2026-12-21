using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

public enum AutoSkillRole
{
    Ignore = 0,
    Toggle = 1,
    FreeBuff = 2,
    CombatBuff = 3,
    ReserveBurst = 4,
    ReserveDefense = 5,
    EmergencyHeal = 6,
    AutoAttack = 7,
    AoE = 8,
    SingleTarget = 9,
    Mobility = 10,
    Summon = 11
}

/// <summary>
/// Tự phân loại vai trò kỹ năng từ dữ liệu SkillDefinition ở cấp hiện tại; preset có thể ghi đè.
/// </summary>
public static class AutoSkillClassifier
{
    public const double ReserveCooldownThreshold = 60.0;

    private static readonly HashSet<StatKey> OffensiveStats = new()
    {
        StatKey.NgoaiCong, StatKey.NoiCong, StatKey.SucManh,
        StatKey.TangStNgoaiPct, StatKey.TangStNoiPct,
        StatKey.BaoKich, StatKey.StBaoKichPct,
        StatKey.TocDanh, StatKey.TocDoXuatChieuPct,
        StatKey.PhaDichPct, StatKey.TiLePhatDongPhuPct
    };

    private static readonly HashSet<StatKey> DefensiveStats = new()
    {
        StatKey.NgoaiPhong, StatKey.NoiPhong, StatKey.GanCot, StatKey.NeTranh,
        StatKey.MaxHp, StatKey.MaxHpPct,
        StatKey.GiamStBaoKichPct, StatKey.TrietTieuNgoaiPct, StatKey.TrietTieuNoiPct,
        StatKey.MienDichPct, StatKey.ControlImmunePct, StatKey.ControlDurationReducePct,
        StatKey.ControlRateReducePct, StatKey.KnockbackResistPct, StatKey.PoisonTakenReducePct,
        StatKey.VoCuPct
    };

    public static AutoSkillRole Classify(SkillDefinition sk, int level, AutoBranchPreset? preset = null)
    {
        if (sk.IsPassive) return AutoSkillRole.Ignore;

        if (preset != null && preset.Roles.TryGetValue(sk.Id, out var overrideRole))
        {
            if (TryParseRole(overrideRole, out var parsed)) return parsed;
        }

        if (sk.ToggleBuff) return AutoSkillRole.Toggle;
        if (HeroBasicAttackRules.IsAutoAttackSkill(sk.Id)) return AutoSkillRole.AutoAttack;

        // Lướt, ẩn thân, dịch chuyển, khinh công
        if (sk.StaminaCost > 0 || HasMobilityEffect(sk))
            return AutoSkillRole.Mobility;

        // Gọi thú / hồi sinh xác
        if (sk.Effects.Any(e => e.Kind is SkillEffectKind.SummonPet or SkillEffectKind.RaiseCorpse or SkillEffectKind.Summon))
            return AutoSkillRole.Summon;

        bool hasDamage = HasDamageEffect(sk);
        bool hasSelfHeal = AutoSurvivalRules.IsSelfHealSkill(sk);
        var selfBuffEffect = FindPrimarySelfOrAllyBuffEffect(sk);

        if (hasSelfHeal && !hasDamage && selfBuffEffect == null)
            return AutoSkillRole.EmergencyHeal;

        double cd = sk.CooldownAtLevel(Math.Max(1, level));

        if (selfBuffEffect != null)
        {
            double dur = BuffDurationAtLevel(selfBuffEffect, Math.Max(1, level));

            // Buff không gây sát thương, không phải múa, giữ liên tục được (thời gian >= hồi chiêu)
            if (!hasDamage && sk.Dance == null && dur >= cd - 1e-6 && dur > 0)
                return AutoSkillRole.FreeBuff;

            // Hồi chiêu >= 60s và thời gian buff < hồi chiêu -> Để dành
            if (cd >= ReserveCooldownThreshold - 1e-6 && dur < cd - 1e-6)
            {
                bool offensive = hasDamage || IsOffensiveBuff(selfBuffEffect);
                bool defensive = !offensive && (hasSelfHeal || IsDefensiveBuff(selfBuffEffect));
                return defensive ? AutoSkillRole.ReserveDefense : AutoSkillRole.ReserveBurst;
            }

            // Hồi chiêu < 60s, không gây sát thương -> Buff trong trận
            if (!hasDamage && sk.Dance == null)
                return AutoSkillRole.CombatBuff;
        }
        else if (hasDamage && cd >= ReserveCooldownThreshold - 1e-6)
        {
            // Chiêu sát thương hồi chiêu >= 60s (vd Như Lai Thần Chưởng không có buff sát thương)
            return AutoSkillRole.ReserveBurst;
        }

        if (hasSelfHeal)
            return AutoSkillRole.EmergencyHeal;

        // Đánh lan / đặt bẫy / vùng rộng
        if (IsAoESkill(sk))
            return AutoSkillRole.AoE;

        return AutoSkillRole.SingleTarget;
    }

    public static bool TryParseRole(string? role, out AutoSkillRole parsed)
    {
        parsed = AutoSkillRole.Ignore;
        if (string.IsNullOrWhiteSpace(role)) return false;
        switch (role.Trim().ToLowerInvariant())
        {
            case "ignore": parsed = AutoSkillRole.Ignore; return true;
            case "toggle": parsed = AutoSkillRole.Toggle; return true;
            case "free_buff": case "freebuff": parsed = AutoSkillRole.FreeBuff; return true;
            case "combat_buff": case "combatbuff": parsed = AutoSkillRole.CombatBuff; return true;
            case "burst": case "reserve_burst": parsed = AutoSkillRole.ReserveBurst; return true;
            case "defense": case "reserve_defense": parsed = AutoSkillRole.ReserveDefense; return true;
            case "heal": case "emergency_heal": parsed = AutoSkillRole.EmergencyHeal; return true;
            case "auto_attack": case "autoattack": parsed = AutoSkillRole.AutoAttack; return true;
            case "aoe": parsed = AutoSkillRole.AoE; return true;
            case "single": case "single_target": parsed = AutoSkillRole.SingleTarget; return true;
            case "mobility": case "dash": parsed = AutoSkillRole.Mobility; return true;
            case "summon": parsed = AutoSkillRole.Summon; return true;
            default: return false;
        }
    }

    public static SkillEffectDef? FindPrimarySelfOrAllyBuffEffect(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.ApplyBuff or SkillEffectKind.Aura
                && e.TargetTeam is TargetTeam.Self or TargetTeam.Ally
                && e.Buff != null)
                return e;
        }
        return null;
    }

    public static string PrimaryBuffId(SkillDefinition sk)
        => FindPrimarySelfOrAllyBuffEffect(sk)?.Buff?.Id ?? "";

    public static string PrimaryDebuffId(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind == SkillEffectKind.ApplyBuff && e.TargetTeam == TargetTeam.Enemy && e.Buff != null)
                return e.Buff.Id;
            if (e.HitBuffs.Count > 0)
                return e.HitBuffs[0].Id;
        }
        return "";
    }

    public static double BuffDurationAtLevel(SkillEffectDef ef, int level)
    {
        if (ef.BuffDurationByLevel is { Count: > 0 })
        {
            int idx = Math.Clamp(level - 1, 0, ef.BuffDurationByLevel.Count - 1);
            return ef.BuffDurationByLevel[idx];
        }
        if (ef.BuffDurationBase > 0 || ef.BuffDurationPerLevel > 0)
            return ef.BuffDurationBase + ef.BuffDurationPerLevel * level;
        return ef.Buff?.Duration ?? 0;
    }

    public static bool HasDamageEffect(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.Damage or SkillEffectKind.AoE or SkillEffectKind.Projectile or SkillEffectKind.Trap)
                return true;
        }
        return false;
    }

    public static bool HasMobilityEffect(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind == SkillEffectKind.Dash || e.SwapWithTarget) return true;
            if (e.Buff is { Stealth: true }) return true;
        }
        return false;
    }

    public static bool IsAoESkill(SkillDefinition sk)
    {
        if (sk.Cast?.Targeting == SkillTargeting.Point) return true;
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.AoE or SkillEffectKind.Trap) return true;
            if (e.Shape is SkillShape.TargetCircle or SkillShape.SelfCircle or SkillShape.Cone && e.Radius >= 2.5)
                return true;
        }
        return false;
    }

    public static double AoERadius(SkillDefinition sk)
    {
        double best = 0;
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.AoE or SkillEffectKind.Trap or SkillEffectKind.Damage or SkillEffectKind.Projectile)
                if (e.Radius > best) best = e.Radius;
        }
        return best > 0 ? best : 3.5;
    }

    public static double EffectiveRange(SkillDefinition sk, AutoSelfState self)
    {
        if (sk.Cast?.Targeting == SkillTargeting.Self) return double.PositiveInfinity;
        if (sk.Cast?.PointRange > 0) return sk.Cast.PointRange;
        if (sk.Range > 0) return sk.Range;
        return self.WeaponRangeMeters;
    }

    public static double EstimateDpsScore(SkillDefinition sk, int level)
    {
        double scale = 0;
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.Damage or SkillEffectKind.AoE or SkillEffectKind.Projectile)
                scale += Math.Max(0.1, e.ScaleAt(level)) * Math.Max(1, e.Hits) * Math.Max(1, e.Waves);
        }
        double cd = Math.Max(0.5, sk.CooldownAtLevel(level));
        return scale / cd;
    }

    private static bool IsOffensiveBuff(SkillEffectDef ef)
    {
        if (ef.Buff != null)
        {
            if (ef.Buff.FastChannelSeconds > 0 || ef.Buff.TagDamageBonus != null || ef.Buff.ExtraZoneCap > 0)
                return true;
            foreach (var m in ef.Buff.Modifiers)
                if (OffensiveStats.Contains(m.Stat)) return true;
        }
        foreach (var pm in ef.BuffMods)
            if (OffensiveStats.Contains(pm.Stat)) return true;
        foreach (var pm in ef.BuffOwnStatMods)
            if (OffensiveStats.Contains(pm.Stat)) return true;
        return false;
    }

    private static bool IsDefensiveBuff(SkillEffectDef ef)
    {
        if (ef.DamageNegateBase > 0 || ef.DamageHalveBase > 0 || ef.BuffTickHealPctBase > 0 || ef.BuffCleanseChanceBase > 0)
            return true;
        if (ef.Buff != null)
        {
            if (ef.Buff.DamageNegateChancePct > 0 || ef.Buff.DamageHalveChancePct > 0
                || ef.Buff.TickHealPctMaxHp > 0 || ef.Buff.FullHealOnTick
                || ef.Buff.CleanseControls != ControlStatus.None || ef.Buff.ImmuneControls != ControlStatus.None)
                return true;
            foreach (var m in ef.Buff.Modifiers)
                if (DefensiveStats.Contains(m.Stat)) return true;
        }
        foreach (var pm in ef.BuffMods)
            if (DefensiveStats.Contains(pm.Stat)) return true;
        return false;
    }
}
