using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Giai đoạn 6: Hỗ trợ đồng đội trong co-op (hồi máu, buff cả đội, giải khống chế, hồi sinh).
/// Bản thân dưới ngưỡng nguy hiểm vẫn luôn được ưu tiên ở tầng Sinh tồn trước.
/// </summary>
public static class AutoPartySupportRules
{
    public static AutoIntent? Decide(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        out string warningKey,
        out string warningMsg)
    {
        warningKey = "";
        warningMsg = "";
        var self = snap.Self;
        if (!self.IsAlive || !self.CanCast || self.IsChanneling) return null;
        if (snap.NearbyAllies.Count == 0) return null;

        // 1. Hồi máu cho đồng đội: chọn người có % máu thấp nhất trong tầm, dưới ngưỡng (mặc định 60%)
        foreach (var sk in snap.BranchSkills)
        {
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            if (!IsAllyHealSkill(sk)) continue;
            int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;

            double range = AutoSkillClassifier.EffectiveRange(sk, self);
            AutoEntityInfo? lowest = null;
            double lowestPct = config.AllyHealThresholdPct;

            for (int i = 0; i < snap.NearbyAllies.Count; i++)
            {
                var ally = snap.NearbyAllies[i];
                if (!ally.IsAlive || ally.HpPct >= lowestPct) continue;
                if (double.IsFinite(range) && double.Hypot(ally.X - self.X, ally.Z - self.Z) > range + 0.05) continue;
                lowestPct = ally.HpPct;
                lowest = ally;
            }

            if (lowest != null && AutoCastGate.Check(sk, snap, config, lowest, checkRange: true, out var wk, out var wm) == CastGateResult.Ready)
                return AutoIntent.CastSkill(sk.Id, lowest.Id, lowest.X, lowest.Z, $"Hồi máu đồng đội {lowest.Name} ({lowest.HpPct:F0}%)");
            if (lowest != null && warningKey.Length == 0)
            {
                AutoCastGate.Check(sk, snap, config, lowest, checkRange: true, out var wk2, out var wm2);
                if (wk2.Length > 0) { warningKey = wk2; warningMsg = wm2; }
            }
        }

        // 2. Giải hiệu ứng xấu khi có đồng đội bị khống chế
        foreach (var sk in snap.BranchSkills)
        {
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            if (!IsAllyCleanseSkill(sk)) continue;
            int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;

            double range = AutoSkillClassifier.EffectiveRange(sk, self);
            var controlled = snap.NearbyAllies.FirstOrDefault(a =>
                a.IsAlive && a.HasControlDebuff()
                && (!double.IsFinite(range) || double.Hypot(a.X - self.X, a.Z - self.Z) <= range + 0.05));

            if (controlled != null && AutoCastGate.Check(sk, snap, config, controlled, checkRange: true, out _, out _) == CastGateResult.Ready)
                return AutoIntent.CastSkill(sk.Id, controlled.Id, controlled.X, controlled.Z, $"Giải khống chế cho {controlled.Name}");
        }

        // 3. Buff cả đội: dùng lại khi đa số đồng đội trong tầm thiếu buff
        foreach (var sk in snap.BranchSkills)
        {
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            if (!IsPartyBuffSkill(sk)) continue;
            int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;
            var role = AutoSkillClassifier.Classify(sk, lv, preset);
            if (role is AutoSkillRole.ReserveBurst or AutoSkillRole.ReserveDefense) continue;

            string buffId = AutoSkillClassifier.PrimaryBuffId(sk);
            if (string.IsNullOrEmpty(buffId)) continue;

            double radius = AutoSkillClassifier.AoERadius(sk);
            double range = Math.Max(radius, AutoSkillClassifier.EffectiveRange(sk, self));
            int inRange = 0, missing = 0;
            for (int i = 0; i < snap.NearbyAllies.Count; i++)
            {
                var ally = snap.NearbyAllies[i];
                if (!ally.IsAlive) continue;
                if (double.IsFinite(range) && double.Hypot(ally.X - self.X, ally.Z - self.Z) > range + 0.05) continue;
                inRange++;
                if (!ally.HasBuff(buffId)) missing++;
            }

            if (inRange > 0 && missing * 2 >= inRange)
            {
                if (AutoCastGate.Check(sk, snap, config, null, checkRange: false, out _, out _) == CastGateResult.Ready)
                    return AutoIntent.CastSkill(sk.Id, self.Id, self.X, self.Z, $"Buff đội {sk.Name} ({missing}/{inRange} thiếu)");
            }
        }

        // 4. Hồi sinh đồng đội (Đại Từ Đại Bi Chú): chỉ khi có CostItemId trong túi và quanh đó không còn quái sống
        foreach (var sk in snap.BranchSkills)
        {
            if (sk.IsPassive || config.IsSkillDisabled(sk.Id)) continue;
            var rev = sk.Effects.Select(e => e.ReviveAlly).FirstOrDefault(r => r != null);
            if (rev == null) continue;
            int lv = self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;
            if (rev.CostItemId.Length > 0 && snap.CountBagItem(rev.CostItemId) < 1) continue;

            // Chỉ hồi sinh khi quanh khu vực (8m) không còn quái sống đang đánh
            bool danger = AutoRotationRules.CountEnemiesNear(snap.NearbyEnemies, self.X, self.Z, 8.0) > 0;
            if (danger) continue;

            double range = Math.Max(rev.Radius, AutoSkillClassifier.EffectiveRange(sk, self));
            var deadAlly = snap.NearbyAllies.FirstOrDefault(a =>
                !a.IsAlive && (!double.IsFinite(range) || double.Hypot(a.X - self.X, a.Z - self.Z) <= range + 0.05));

            if (deadAlly != null && AutoCastGate.Check(sk, snap, config, deadAlly, checkRange: false, out _, out _) == CastGateResult.Ready)
                return AutoIntent.CastSkill(sk.Id, deadAlly.Id, deadAlly.X, deadAlly.Z, $"Hồi sinh {deadAlly.Name} ({sk.Name})");
        }

        return null;
    }

    public static bool IsAllyHealSkill(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind == SkillEffectKind.Heal && e.TargetTeam == TargetTeam.Ally) return true;
        }
        return false;
    }

    public static bool IsAllyCleanseSkill(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.TargetTeam != TargetTeam.Ally) continue;
            if (e.CleansesPoison) return true;
            if (e.Buff is { CleanseControls: not ControlStatus.None }) return true;
            if (e.BuffCleanseChanceBase > 0) return true;
        }
        return false;
    }

    public static bool IsPartyBuffSkill(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (e.Kind is SkillEffectKind.ApplyBuff or SkillEffectKind.Aura
                && e.TargetTeam == TargetTeam.Ally
                && e.Buff != null)
                return true;
        }
        return false;
    }
}
