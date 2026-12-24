using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

public enum AutoPullStage { None, Gather, Fight }

/// <summary>Trạng thái của lượt gom đang chạy.</summary>
public sealed class AutoPullState
{
    public AutoPullSizer Sizer { get; } = new();
    public AutoPullStage Stage { get; internal set; }
    public AutoPullPlan? Plan { get; internal set; }
    internal int Leg, BestHits, Used;
    internal double StartedAt, GainedAt, ReleasedAt, NextPlanAt, Gap, LowestHp = 100;
    internal bool Drank, ZonePlaced;
    internal string UnitType = "";
    internal readonly List<string> Mobs = new();

    /// <summary>Số con đang gom, để hiện lên bảng trạng thái.</summary>
    public int Gathering => Stage == AutoPullStage.Gather ? Plan!.ExpectedHits : 0;

    /// <summary>Số con trúng trung bình mỗi lượt gom, để ước lượng thời gian quét quái.</summary>
    public double AverageHits { get; private set; } = 1.0;
    internal void NoteHits(int hits) => AverageHits = AverageHits <= 1 ? Math.Max(1, hits) : (AverageHits * 3 + hits) / 4;

    public void NotePotion() { if (Stage != AutoPullStage.None) Drank = true; }

    public void Cancel()
    {
        Stage = AutoPullStage.None;
        Plan = null;
        Mobs.Clear();
    }

    public void Reset()
    {
        Cancel();
        Sizer.Clear();
        AverageHits = 1;
        NextPlanAt = 0;
    }
}

/// <summary>
/// Gom quái cho chiêu diện rộng: chạy qua cho quái đuổi theo, đứng đợi chúng tụ vào đúng hình chiêu, rồi trả quyền cho
/// phần ra chiêu. Không đánh lẻ trong lúc gom.
/// </summary>
public static class AutoPullRules
{
    public const double StartHpPct = 70.0;
    public const double AbortHpPct = 50.0;
    public const double AbortLossPct3s = 20.0;
    public const double NoGainSeconds = 1.0;
    public const double FightTimeoutSeconds = 15.0;
    public const double ReplanSeconds = 1.0;
    public const double FailedCooldownSeconds = 5.0;
    private const double LeashAlarm = 0.9;

    public static bool Enabled(AutoPlayConfig config) => config.Tier == AutoPlayTier.Afk && config.AutoPullAoe
        && (AutoTaskRules.Active(config) != AutoTaskKind.Follow || config.FollowPull);

    /// <summary>Bật hoặc tắt gom quái cho việc đang làm; tắt thì bỏ ngay lượt gom dở.</summary>
    public static void Switch(AutoPlayConfig config, AutoPullState pull, bool on)
    {
        config.AutoPullAoe = on;
        if (on && AutoTaskRules.Active(config) == AutoTaskKind.Follow) config.FollowPull = true;
        if (!on) pull.Cancel();
    }

    /// <summary>Chiêu diện rộng có thể dùng để kết thúc một lượt gom, kèm thời gian hồi còn lại.</summary>
    public static List<(SkillDefinition Skill, double Cooldown)> PullSkills(AutoPlaySnapshot snap, AutoPlayConfig config,
        AutoBranchPreset? preset, AutoEntityInfo target)
    {
        var list = new List<(SkillDefinition, double)>();
        foreach (var sk in snap.BranchSkills)
        {
            int lv = snap.Self.SkillLevels.GetValueOrDefault(sk.Id, 0);
            if (lv <= 0 || !AoeHitPredictor.HasArea(sk) || preset?.Spread.Contains(sk.Id) == true) continue;
            if (config.Combo.Count > 0 && !config.Combo.Contains(sk.Id)) continue;
            if (AutoSkillClassifier.Classify(sk, lv, preset) != AutoSkillRole.AoE) continue;
            // Chiêu nối chuỗi còn chờ chiêu mở đầu, chưa chắc ra được đúng lúc quái tụ.
            if (sk.RequiresComboFrom.Count > 0) continue;
            if (AutoCastGate.Check(sk, snap, config, target, false, out _, out _, AutoPullPlanner.MaxSeconds) != CastGateResult.Ready) continue;
            list.Add((sk, snap.Self.SkillCooldowns.GetValueOrDefault(sk.Id, 0)));
        }
        return list;
    }

    public static AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config, AutoBranchPreset? preset, AutoPlayState state, AutoEntityInfo target)
    {
        var pull = state.Pull;
        if (!Enabled(config) || target.IsBoss) { pull.Cancel(); return null; }
        if (pull.Stage != AutoPullStage.None) pull.LowestHp = Math.Min(pull.LowestHp, snap.Self.HpPct);
        if (pull.Stage == AutoPullStage.Fight && !FightOver(snap, pull)) return null;
        if (pull.Stage == AutoPullStage.None) TryStart(snap, config, preset, state, target);
        return pull.Stage == AutoPullStage.Gather ? Gather(snap, config, preset, state) : null;
    }

    private static bool FightOver(AutoPlaySnapshot snap, AutoPullState pull)
    {
        bool left = false;
        foreach (var m in snap.NearbyEnemies)
            if (m.IsAlive && m.TargetEntityId == snap.Self.Id && pull.Mobs.Contains(m.Id)) { left = true; break; }
        if (left && snap.NowSeconds - pull.ReleasedAt < FightTimeoutSeconds) return false;
        pull.Sizer.Report(pull.UnitType, pull.Used, pull.LowestHp, pull.Drank);
        pull.Cancel();
        return true;
    }

    private static void TryStart(AutoPlaySnapshot snap, AutoPlayConfig config, AutoBranchPreset? preset, AutoPlayState state, AutoEntityInfo target)
    {
        var self = snap.Self;
        var pull = state.Pull;
        if (self.HpPct < StartHpPct || !self.CanMove || snap.NowSeconds < pull.NextPlanAt) return;
        pull.NextPlanAt = snap.NowSeconds + ReplanSeconds;
        AutoPullArea area;
        if (state.Filter.Leader is { } lead)
        {
            if (lead.HpPct < AbortHpPct) return;   // không kéo thêm quái vào người dẫn đang yếu
            area = new(lead.X, lead.Z, AutoLeaderFilter.ChaseLimitMeters);
        }
        else area = new(state.HasAnchor ? state.AnchorX : self.X, state.HasAnchor ? state.AnchorZ : self.Z, config.AnchorRadiusMeters);

        var skills = PullSkills(snap, config, preset, target);
        if (skills.Count == 0) return;
        int size = pull.Sizer.Size(target.UnitTypeId, config.AoeSkillThreshold, config.PullMaxMobs,
            AutoSurvivalRules.HasUsablePotion(snap.BagItems, self, wantHp: true));
        var plan = AutoPullPlanner.Plan(skills, snap, target, area, size, Math.Min(config.AoeSkillThreshold, size), m =>
            (m.Level <= self.Level + config.MaxLevelDiffAbove || state.Filter.IsObjective(m)) && !state.IsBlacklisted(m.Id, snap.NowSeconds)
            && (!state.Filter.IsTask || state.Filter.Engage(m, self.Id) == AutoEngage.Attack));
        if (plan == null) return;
        pull.Cancel();
        pull.Stage = AutoPullStage.Gather;
        pull.Plan = plan;
        (pull.Leg, pull.BestHits, pull.Used, pull.Gap) = (0, 0, size, 0);
        (pull.StartedAt, pull.GainedAt, pull.LowestHp) = (snap.NowSeconds, snap.NowSeconds, self.HpPct);
        (pull.Drank, pull.ZonePlaced, pull.UnitType) = (false, false, target.UnitTypeId);
        pull.Mobs.AddRange(plan.MobIds);
        for (int i = 0; i <= plan.Touches.Count; i++) state.BlacklistUntil.Remove("pull:" + i);
        state.Log.Add(snap.NowSeconds, "Gom quái", $"{plan.MobIds.Count} con cho {plan.Skill.Name}, khoảng {plan.Seconds:F0} giây");
    }

    private static AutoIntent? Gather(AutoPlaySnapshot snap, AutoPlayConfig config, AutoBranchPreset? preset, AutoPlayState state)
    {
        var self = snap.Self;
        var pull = state.Pull;
        var plan = pull.Plan!;
        int hits = 0;
        if (self.HpPct < AbortHpPct) return Release("máu dưới 50%", false);
        if (state.RecentHpLossPct3s(self.HpPct) > AbortLossPct3s) return Release("mất máu nhanh", false);
        if (!self.CanMove) return Release("bị khống chế", false);
        if (snap.NowSeconds - pull.StartedAt > plan.Seconds * 1.5 + 2.0) return Release("quá giờ", false);

        var mobs = snap.NearbyEnemies.Where(m => m.IsAlive && pull.Mobs.Contains(m.Id)).ToList();
        if (mobs.Count == 0) return Release("quái đã chết", false);
        var focus = mobs.MinBy(m => double.Hypot(m.X - self.X, m.Z - self.Z))!;
        // Chỉ đếm con đã đuổi theo: con còn đứng yên chưa thuộc về đám.
        var followers = mobs.Where(m => m.TargetEntityId == self.Id).ToList();
        hits = followers.Count == 0 ? 0 : AoeHitPredictor.Predict(plan.Skill, self, followers, followers.MinBy(m => double.Hypot(m.X - self.X, m.Z - self.Z))!).Hits;
        if (hits > pull.BestHits) (pull.BestHits, pull.GainedAt) = (hits, snap.NowSeconds);
        // Còn con đang chạy lại gần thì đám chưa tụ xong.
        double gap = followers.Sum(m => Math.Max(0, double.Hypot(m.X - self.X, m.Z - self.Z) - m.AttackReach));
        if (gap < pull.Gap - 0.1) pull.GainedAt = snap.NowSeconds;
        pull.Gap = gap;
        bool ready = self.SkillCooldowns.GetValueOrDefault(plan.Skill.Id, 0) <= 1e-9;
        if (ready && hits >= Math.Min(plan.ExpectedHits, mobs.Count)) return Release($"đủ {hits} con", true);

        foreach (var m in followers)
        {
            double hx = m.HomeX ?? m.X, hz = m.HomeZ ?? m.Z;
            if (double.Hypot(m.X - hx, m.Z - hz) <= m.LeashRange * LeashAlarm) continue;
            return AutoMovementRules.BuildMoveStep(snap, state, "pull:home", hx, hz, 2.0, "Kéo quái lại gần chỗ gốc") ?? Release("kẹt đường", false);
        }

        // Con cần chạm đã đuổi theo rồi thì khỏi chạy tới nơi.
        while (pull.Leg < plan.Touches.Count && (double.Hypot(plan.Touches[pull.Leg].X - self.X, plan.Touches[pull.Leg].Z - self.Z) <= 1.0
            || followers.Exists(m => m.Id == plan.Touches[pull.Leg].MobId)
            || !mobs.Exists(m => m.Id == plan.Touches[pull.Leg].MobId))) pull.Leg++;
        bool last = pull.Leg >= plan.Touches.Count;
        var (gx, gz) = last ? (plan.RallyX, plan.RallyZ) : (plan.Touches[pull.Leg].X, plan.Touches[pull.Leg].Z);

        if (last && preset?.KeepMobsInZone == true && !pull.ZonePlaced && PlaceZone(snap, config, preset, focus, gx, gz) is { } zone)
        {
            pull.ZonePlaced = true;
            return zone;
        }
        string why = $"Gom quái cho {plan.Skill.Name} ({followers.Count}/{mobs.Count})";
        if (double.Hypot(gx - self.X, gz - self.Z) > 1.0)
        {
            pull.GainedAt = snap.NowSeconds;
            return AutoMovementRules.BuildMoveStep(snap, state, "pull:" + pull.Leg, gx, gz, 1.0, why) ?? Release("kẹt đường", false);
        }
        state.WasMovingTowardTarget = false;
        if (ready && snap.NowSeconds - pull.GainedAt >= NoGainSeconds) return Release($"không thêm được con nào ({hits})", hits > 0);
        return AutoIntent.None(why);

        AutoIntent? Release(string cause, bool good)
        {
            pull.Stage = AutoPullStage.Fight;
            pull.ReleasedAt = snap.NowSeconds;
            if (good) pull.NoteHits(hits);
            if (!good) pull.NextPlanAt = snap.NowSeconds + FailedCooldownSeconds;
            state.WasMovingTowardTarget = false;
            state.Log.Add(snap.NowSeconds, "Gom quái", cause, good ? "Đánh" : "Dừng gom");
            return null;
        }
    }

    /// <summary>Nhánh đánh bằng trận, bẫy: đặt sẵn ở điểm tụ rồi mới dẫn quái vào.</summary>
    private static AutoIntent? PlaceZone(AutoPlaySnapshot snap, AutoPlayConfig config, AutoBranchPreset preset, AutoEntityInfo target, double x, double z)
    {
        double d = double.Hypot(x - snap.Self.X, z - snap.Self.Z);
        foreach (var sk in snap.BranchSkills)
        {
            if (!preset.ZoneSkills.Contains(sk.Id) || sk.Cast?.Targeting is not (SkillTargeting.Point or SkillTargeting.Self)) continue;
            bool onSelf = sk.Cast.Targeting == SkillTargeting.Self;
            if (d > (onSelf ? 1.0 : AutoSkillClassifier.EffectiveRange(sk, snap.Self))) continue;
            if (AutoCastGate.Check(sk, snap, config, target, false, out _, out _) == CastGateResult.Ready)
                return AutoIntent.CastSkill(sk.Id, "", x, z, $"Đặt {sk.Name} ở điểm tụ");
        }
        return null;
    }
}
