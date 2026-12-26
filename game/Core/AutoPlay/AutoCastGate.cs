using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

public enum CastGateResult
{
    Ready = 0,
    NotLearned,
    Disabled,
    OnCooldown,
    NotEnoughMana,
    NotEnoughNoKhi,
    NotEnoughItem,
    NotEnoughCo,
    NotMounted,
    MountBlocksSkill,
    MissingPet,
    BlockedWhileDancing,
    BlockedByBuff,
    BusyChannelingOrLocked,
    ComboWindowClosed,
    NotEnoughStamina,
    OutOfRange,
    CannotCast,
    TargetRequirementFailed,
    TrapLimitReached
}

/// <summary>
/// Kiểm tra toàn bộ điều kiện trước khi cho phép Auto tung một kỹ năng.
/// </summary>
public static class AutoCastGate
{
    public static CastGateResult Check(
        SkillDefinition sk,
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoEntityInfo? target,
        bool checkRange,
        out string warningKey,
        out string warningMessage,
        double cooldownAllowance = 1e-9)
    {
        warningKey = "";
        warningMessage = "";
        var self = snap.Self;

        if (sk.IsPassive || !self.IsAlive) return CastGateResult.NotLearned;
        if (!self.CanCast) return CastGateResult.CannotCast;

        int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
        if (lv <= 0) return CastGateResult.NotLearned;

        if (config.IsSkillDisabled(sk.Id)) return CastGateResult.Disabled;

        if (self.IsChanneling || self.ActionLockRemaining > 0.05)
            return CastGateResult.BusyChannelingOrLocked;

        if (self.SkillCooldowns.GetValueOrDefault(sk.Id, 0) > cooldownAllowance)
            return CastGateResult.OnCooldown;

        if (sk.StaminaCost > 0 && self.Stamina < sk.StaminaCost)
            return CastGateResult.NotEnoughStamina;

        // Kiểm tra nội lực (giữ phần dự phòng cho chiêu cứu nguy nếu chiêu này không phải cứu nguy)
        double manaCost = sk.ManaAtLevel(lv);
        double reserveMana = AutoSurvivalRules.IsSelfHealSkill(sk) ? 0 : EmergencyManaReserve(snap, config);
        if (self.CurrentMp < manaCost + reserveMana - 1e-6)
            return CastGateResult.NotEnoughMana;

        if (sk.NoKhiCost > 0 && self.NoKhi < sk.NoKhiCost)
            return CastGateResult.NotEnoughNoKhi;

        if (sk.ItemCost is { } ic)
        {
            int need = target is { IsBoss: true } && ic.BossTargetCount > 0 ? ic.BossTargetCount : ic.Count;
            if (snap.CountBagItem(ic.ItemId) < need)
            {
                warningKey = "missing_item_" + ic.ItemId;
                warningMessage = string.IsNullOrEmpty(ic.Message)
                    ? $"Auto: thiếu vật phẩm cho {sk.Name}."
                    : $"Auto: {ic.Message}";
                return CastGateResult.NotEnoughItem;
            }
        }

        if (sk.CoCost is { } cc)
        {
            int need = cc.CountAt(lv);
            if (self.CoMauCounts.GetValueOrDefault(cc.Kind, 0) < need)
            {
                warningKey = "missing_co_" + cc.Kind;
                warningMessage = $"Auto: thiếu Cổ ({cc.Kind}) cho {sk.Name}.";
                return CastGateResult.NotEnoughCo;
            }
        }

        if (NgoaiHinhRules.BlocksSkill(sk, self.IsMounted))
        {
            warningKey = "mount_blocks_skill";
            warningMessage = "Auto: đang cưỡi ngựa nên không dùng được chiêu, hãy xuống ngựa.";
            return CastGateResult.MountBlocksSkill;
        }

        if (sk.Cast?.RequiresMount == true && !self.IsMounted)
        {
            warningKey = "missing_mount";
            warningMessage = $"Auto: cần cưỡi ngựa để dùng {sk.Name}.";
            return CastGateResult.NotMounted;
        }

        if (!string.IsNullOrEmpty(sk.RequiresPet) && !self.ActivePetKinds.Contains(sk.RequiresPet))
        {
            warningKey = "missing_pet_" + sk.RequiresPet;
            warningMessage = $"Auto: cần triệu hồi thú ({sk.RequiresPet}) để dùng {sk.Name}.";
            return CastGateResult.MissingPet;
        }

        if ((sk.CastBlockedWhileDancing || sk.Dance != null) && self.IsDancing)
            return CastGateResult.BlockedWhileDancing;

        // Kiểm tra giới hạn số bẫy tối đa cùng lúc (Đường Môn Ám Khí: Trap.MaxActive)
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            if (sk.Effects[i].Kind == SkillEffectKind.Trap && sk.Effects[i].Trap is { MaxActive: > 0 } trap)
            {
                if (self.ActiveTrapCounts.GetValueOrDefault(sk.Id, 0) >= trap.MaxActive)
                    return CastGateResult.TrapLimitReached;
            }
        }

        if (sk.Cast?.BlockedByCasterBuffs is { Count: > 0 } blocked)
        {
            for (int i = 0; i < blocked.Count; i++)
                if (self.HasBuff(blocked[i])) return CastGateResult.BlockedByBuff;
        }

        if (sk.RequiresComboFrom is { Count: > 0 })
        {
            bool open = false;
            for (int i = 0; i < sk.RequiresComboFrom.Count; i++)
            {
                if (self.ComboWindows.TryGetValue(sk.RequiresComboFrom[i], out var w)
                    && snap.CombatTimeSeconds >= w.From - 1e-9
                    && snap.CombatTimeSeconds <= w.Until + 1e-9)
                {
                    open = true;
                    break;
                }
            }
            if (!open) return CastGateResult.ComboWindowClosed;
        }

        if (target != null && sk.TargetRequirements.Count > 0)
        {
            for (int i = 0; i < sk.TargetRequirements.Count; i++)
            {
                var req = sk.TargetRequirements[i];
                if (req.ChuyenSinhAboveCasterBlocks > 0 && target.ChuyenSinh - self.ChuyenSinh >= req.ChuyenSinhAboveCasterBlocks)
                    return CastGateResult.TargetRequirementFailed;
                if (req.ElementIs is { } must && target.Element != must)
                    return CastGateResult.TargetRequirementFailed;
                if (req.ElementNot is { } not && target.Element == not)
                    return CastGateResult.TargetRequirementFailed;
                if (req.LacksBuffId.Length > 0 && target.HasBuff(req.LacksBuffId))
                    return CastGateResult.TargetRequirementFailed;
            }
        }

        if (checkRange && target != null)
        {
            double range = AutoSkillClassifier.EffectiveRange(sk, self);
            if (double.IsFinite(range))
            {
                double dist = double.Hypot(target.X - self.X, target.Z - self.Z);
                if (dist > range + 0.05) return CastGateResult.OutOfRange;
            }
        }

        return CastGateResult.Ready;
    }

    public static double EmergencyManaReserve(AutoPlaySnapshot snap, AutoPlayConfig config)
    {
        double cheapest = double.PositiveInfinity;
        for (int i = 0; i < snap.BranchSkills.Count; i++)
        {
            var sk = snap.BranchSkills[i];
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            if (!AutoSurvivalRules.IsSelfHealSkill(sk)) continue;
            int lv = snap.Self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;
            double m = sk.ManaAtLevel(lv);
            if (m < cheapest) cheapest = m;
        }
        return double.IsFinite(cheapest) ? cheapest : 0;
    }
}
