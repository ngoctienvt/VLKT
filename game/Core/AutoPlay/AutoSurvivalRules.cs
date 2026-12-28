using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Tầng 1: Sinh tồn — uống thuốc máu/nội lực và chiêu cứu nguy khi máu thấp.
/// </summary>
public static class AutoSurvivalRules
{
    public const int KhiLieuThuatTome = 5;

    public static AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config)
    {
        var self = snap.Self;
        if (!self.IsAlive) return null;

        // 1. Thuốc sinh lực
        if (self.MissingHp > 1e-6 && self.HpPct < config.HpPotionThresholdPct)
        {
            bool hpChanReady = snap.Potions.HpCooldownRemaining <= 1e-9;
            bool coveredByPending = snap.Potions.HpPendingHealTotal >= self.MissingHp - 1e-6;
            if (hpChanReady && !coveredByPending)
            {
                var pot = PickPotion(snap.BagItems, self, wantHp: true, self.MissingHp, config.PotionMode);
                if (pot != null)
                {
                    return AutoIntent.UsePotion(pot.InstanceId, pot.ItemId,
                        $"Sinh lực {self.HpPct:F0}% < {config.HpPotionThresholdPct:F0}%");
                }
            }
        }

        // 2. Cứu nguy khi máu dưới ngưỡng nguy hiểm và thuốc đang hồi chiêu (hoặc hết thuốc)
        if (config.Tier != AutoPlayTier.Off && self.MissingHp > 1e-6 && self.HpPct < config.EmergencyHpThresholdPct)
        {
            bool hpPotionOnCd = snap.Potions.HpCooldownRemaining > 1e-9;
            bool noUsableHpPotion = PickPotion(snap.BagItems, self, wantHp: true, self.MissingHp, config.PotionMode) == null;
            if (hpPotionOnCd || noUsableHpPotion)
            {
                var rescue = TryEmergencyRescue(snap, config);
                if (rescue != null) return rescue;
            }
        }

        // 3. Thuốc nội lực
        if (self.MissingMp > 1e-6 && self.MpPct < config.MpPotionThresholdPct)
        {
            bool mpChanReady = snap.Potions.MpCooldownRemaining <= 1e-9;
            bool coveredByPending = snap.Potions.MpPendingManaTotal >= self.MissingMp - 1e-6;
            if (mpChanReady && !coveredByPending)
            {
                var pot = PickPotion(snap.BagItems, self, wantHp: false, self.MissingMp, config.PotionMode);
                if (pot != null)
                {
                    return AutoIntent.UsePotion(pot.InstanceId, pot.ItemId,
                        $"Nội lực {self.MpPct:F0}% < {config.MpPotionThresholdPct:F0}%");
                }
            }
        }

        return null;
    }

    public static bool HasUsablePotion(IReadOnlyList<AutoBagItem> bag, AutoSelfState self, bool wantHp)
        => PickPotion(bag, self, wantHp, missingAmount: 1, PotionPickMode.Strongest) != null;

    public static AutoBagItem? PickPotion(
        IReadOnlyList<AutoBagItem> bag,
        AutoSelfState self,
        bool wantHp,
        double missingAmount,
        PotionPickMode mode)
    {
        var usable = new List<(AutoBagItem Item, PotionRule Rule)>();
        for (int i = 0; i < bag.Count; i++)
        {
            var b = bag[i];
            if (b.Quantity <= 0 || b.Potion is not { } rule) continue;
            if (rule.Hp != wantHp) continue;
            if (!PotionSlotRules.CanUse(self.Level, self.ChuyenSinh, rule)) continue;
            usable.Add((b, rule));
        }
        if (usable.Count == 0) return null;

        if (mode == PotionPickMode.Strongest)
        {
            return usable
                .OrderByDescending(x => x.Rule.Amount)
                .ThenByDescending(x => x.Rule.Level)
                .ThenByDescending(x => x.Rule.Line)
                .First().Item;
        }

        // Tiết kiệm: chọn loại nhỏ nhất có Amount × 10 × (1 + hiệu lực thuốc) ≥ phần thiếu.
        // Nếu không loại nào đủ, chọn loại mạnh nhất hiện có.
        double potencyMult = 1.0 + Math.Max(0, self.HieuLucThuocPct);
        var sufficient = usable
            .Where(x => x.Rule.Amount * 10.0 * potencyMult >= missingAmount - 1e-6)
            .OrderBy(x => x.Rule.Amount)
            .ThenBy(x => x.Rule.Level)
            .FirstOrDefault();

        if (sufficient.Item != null) return sufficient.Item;

        return usable
            .OrderByDescending(x => x.Rule.Amount)
            .ThenByDescending(x => x.Rule.Level)
            .First().Item;
    }

    private static AutoIntent? TryEmergencyRescue(AutoPlaySnapshot snap, AutoPlayConfig config)
    {
        var self = snap.Self;
        if (!self.CanCast || self.IsChanneling) return null;

        // Ưu tiên chiêu hồi máu lên bản thân
        foreach (var sk in snap.BranchSkills)
        {
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            if (!IsSelfHealSkill(sk)) continue;
            if (!CanCastSimple(sk, snap)) continue;
            return AutoIntent.CastSkill(sk.Id, self.Id, self.X, self.Z,
                $"Cứu nguy ({sk.Name}): máu {self.HpPct:F0}%");
        }

        // Phím V: Khí Liệu Thuật (cuốn 5)
        if (self.JianghuEquipped == KhiLieuThuatTome && self.JianghuEquippedLevel > 0)
        {
            double cd = self.SkillCooldowns.GetValueOrDefault(JianghuTomeRules.CooldownKey(KhiLieuThuatTome), 0);
            if (cd <= 1e-9)
                return AutoIntent.PressTomeV($"Cứu nguy (Khí Liệu Thuật): máu {self.HpPct:F0}%");
        }

        return null;
    }

    public static bool IsSelfHealSkill(SkillDefinition sk)
    {
        if (sk.IsPassive) return false;
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var ef = sk.Effects[i];
            if (ef.Kind == SkillEffectKind.Heal && ef.TargetTeam is TargetTeam.Self or TargetTeam.Ally)
                return true;
        }
        return false;
    }

    private static bool CanCastSimple(SkillDefinition sk, AutoPlaySnapshot snap)
    {
        var self = snap.Self;
        int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
        if (lv <= 0) return false;
        if (self.SkillCooldowns.GetValueOrDefault(sk.Id, 0) > 1e-9) return false;
        if (self.CurrentMp < sk.ManaAtLevel(lv) - 1e-6) return false;
        if (sk.NoKhiCost > 0 && self.NoKhi < sk.NoKhiCost) return false;
        if (sk.ItemCost is { } ic && snap.CountBagItem(ic.ItemId) < ic.CountFor(null)) return false;
        if (NgoaiHinhRules.BlocksSkill(sk, self.IsMounted)) return false;
        if (sk.Cast?.RequiresMount == true && !self.IsMounted) return false;
        if (!string.IsNullOrEmpty(sk.RequiresPet) && !self.ActivePetKinds.Contains(sk.RequiresPet)) return false;
        if (sk.CastBlockedWhileDancing && self.IsDancing) return false;
        return true;
    }
}
