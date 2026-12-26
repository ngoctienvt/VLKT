using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Giai đoạn 4 (Mức 3 - Treo máy): Chọn mục tiêu hợp lệ trong bán kính điểm neo.
/// </summary>
public static class AutoTargetPicker
{
    public static AutoEntityInfo? Pick(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        AutoPlayState state)
    {
        if (config.Tier != AutoPlayTier.Afk)
            return snap.SelectedTarget is { IsAlive: true } s ? s : null;

        var self = snap.Self;
        double anchorX = state.HasAnchor ? state.AnchorX : self.X;
        double anchorZ = state.HasAnchor ? state.AnchorZ : self.Z;
        double maxR = config.AnchorRadiusMeters;
        double maxR2 = maxR * maxR;

        bool isAoeBranch = HasAoeCapability(snap, preset);
        AutoEntityInfo? best = null;
        double bestScore = double.NegativeInfinity;

        for (int i = 0; i < snap.NearbyEnemies.Count; i++)
        {
            var mob = snap.NearbyEnemies[i];
            if (!mob.IsAlive) continue;
            if (state.IsBlacklisted(mob.Id, snap.NowSeconds)) continue;
            var filter = state.Filter;
            bool onMe = mob.TargetEntityId == self.Id;
            if (filter.IsTask && !filter.Allows(mob, self.Id)) continue;
            if (config.AvoidElites && (mob.IsBoss || mob.IsElite) && !filter.IsObjective(mob)) continue;
            if (filter.IsTask && mob.ReturningHome) continue;

            // Bỏ qua quái đang đánh người chơi khác trong co-op. Khi theo đồng đội thì ngược lại: đó là con cần đánh.
            // Boss / Tinh Anh nhiệm vụ cũng đánh chung được vì cả nhóm đều được tính.
            if (!string.IsNullOrEmpty(mob.TargetEntityId) && !onMe && filter.Leader == null
                && !(filter.IsObjective(mob) && (mob.IsBoss || mob.IsElite)))
                continue;

            // Không bao giờ chọn quái nằm ngoài bán kính điểm neo
            double adx = mob.X - anchorX, adz = mob.Z - anchorZ;
            // (việc đang làm có thể bị quái ngoài vùng đuổi theo: vẫn đánh trả)
            // (theo đồng đội thì bộ lọc đã giới hạn theo người dẫn)
            if (adx * adx + adz * adz > maxR2 + 1e-6 && filter.Leader == null && !(filter.IsTask && onMe)) continue;

            double distToSelf = double.Hypot(mob.X - self.X, mob.Z - self.Z);
            double score = -distToSelf * 2.0;

            // Quái đang đánh mình luôn được ưu tiên tuyệt đối
            if (onMe)
                score += 10000.0;
            if (filter.Leader is { } lead)
            {
                if (mob.TargetEntityId == lead.Id) score += 5000.0;
                if (mob.Id == lead.TargetId) score += 2000.0;
            }
            else if (filter.PreferElites && filter.IsObjective(mob) && mob.IsElite)
                score += 20000.0;
            // Đứng sau mọi quái thường, kể cả khi Tinh Anh đang đánh mình.
            if (filter.NormalFirst && (mob.IsElite || mob.IsBoss))
                score -= 20000.0;

            // Cộng điểm cụm quái cho phái đánh lan
            if (isAoeBranch)
            {
                int cluster = AutoRotationRules.CountEnemiesNear(snap.NearbyEnemies, mob.X, mob.Z, 4.5);
                score += cluster * 4.0;
            }

            // Trừ điểm quái cao hơn nhân vật quá N cấp
            int lvDiff = mob.Level - self.Level;
            if (lvDiff > config.MaxLevelDiffAbove)
                score -= (lvDiff - config.MaxLevelDiffAbove) * 15.0;

            // Ưu tiên nhẹ mục tiêu đang chọn để tránh đổi qua lại liên tục
            if (snap.SelectedTarget != null && mob.Id == snap.SelectedTarget.Id)
                score += 3.0;

            if (score > bestScore)
            {
                bestScore = score;
                best = mob;
            }
        }

        return best;
    }

    private static bool HasAoeCapability(AutoPlaySnapshot snap, AutoBranchPreset? preset)
    {
        if (preset is { ZoneSkills.Count: > 0 }) return true;
        for (int i = 0; i < snap.BranchSkills.Count; i++)
        {
            var sk = snap.BranchSkills[i];
            int lv = snap.Self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0) continue;
            if (AutoSkillClassifier.Classify(sk, lv, preset) == AutoSkillRole.AoE) return true;
        }
        return false;
    }
}
