using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>Một lượt gom: các điểm chạy qua để quái phát hiện, điểm đứng đợi quái tụ và chiêu sẽ tung.</summary>
public sealed record AutoPullPlan(SkillDefinition Skill, IReadOnlyList<(string MobId, double X, double Z)> Touches,
    double RallyX, double RallyZ, IReadOnlyList<string> MobIds, int ExpectedHits, double Seconds);

/// <summary>Vùng được phép gom: quanh điểm neo hoặc quanh người dẫn đường.</summary>
public readonly record struct AutoPullArea(double X, double Z, double Radius)
{
    public bool Contains(double x, double z) => double.Hypot(x - X, z - Z) <= Radius + 1e-9;
}

/// <summary>
/// Tìm lượt gom lợi nhất bằng cách mô phỏng nhanh: chạy thử từng đường, xem quái nào đuổi theo, đứng ở đâu khi tụ,
/// rồi đếm số con chiêu thật sự trúng ở đó.
/// </summary>
public static class AutoPullPlanner
{
    /// <summary>Quái phát hiện ở 14 m; đi qua trong 12 m cho chắc.</summary>
    public const double TouchMargin = 2.0;
    /// <summary>Điểm tụ nằm trong phần này của tầm kéo, tính từ chỗ đứng gốc từng con.</summary>
    public const double RallyLeashFraction = 0.8;
    public const double MaxSeconds = 8.0;
    private const double Step = 0.25;
    private const int MaxSeeds = 5, MaxTouches = 4;
    private static readonly double[] RallyDistances = { 4.0, 8.0 };

    public static bool RallyWithinLeash(AutoEntityInfo mob, double x, double z) =>
        double.Hypot(x - (mob.HomeX ?? mob.X), z - (mob.HomeZ ?? mob.Z)) <= mob.LeashRange * RallyLeashFraction + 1e-9;

    /// <summary>
    /// <paramref name="isPrey"/>: loại được phép gom. Con khác nằm trong tầm phát hiện dọc đường làm hỏng lượt gom.
    /// </summary>
    public static AutoPullPlan? Plan(IReadOnlyList<(SkillDefinition Skill, double Cooldown)> skills, AutoPlaySnapshot snap,
        AutoEntityInfo target, AutoPullArea area, int size, int threshold, Func<AutoEntityInfo, bool> isPrey)
    {
        var self = snap.Self;
        if (self.MoveSpeed <= 0 || skills.Count == 0) return null;
        // Chỉ xét quái có thể dính vào trong thời gian gom; con đang đánh người khác hoặc đang về chỗ thì bỏ qua.
        var mobs = snap.NearbyEnemies.Where(m => m.IsAlive && m.MoveSpeed > 0 && !m.ReturningHome
            && (m.TargetEntityId.Length == 0 || m.TargetEntityId == self.Id)
            && double.Hypot(m.X - self.X, m.Z - self.Z) <= MaxSeconds * self.MoveSpeed).ToList();
        var prey = mobs.Where(m => isPrey(m) && !m.IsBoss && !m.IsElite && area.Contains(m.X, m.Z)).ToList();
        if (prey.Count < 2) return null;
        // Đứng đánh bình thường cũng đã có chừng này con nhào tới thì gom chừng đó không nguy hiểm hơn.
        int natural = mobs.Count(m => m.TargetEntityId == self.Id || double.Hypot(m.X - self.X, m.Z - self.Z) <= m.AcquireRange
            || double.Hypot(m.X - target.X, m.Z - target.Z) <= m.AcquireRange - TouchMargin);
        int cap = Math.Max(size, natural);

        int now = 0;
        foreach (var (sk, _) in skills) now = Math.Max(now, AoeHitPredictor.Predict(sk, self, snap.NearbyEnemies, target).Hits);

        var preyIds = prey.Select(m => m.Id).ToHashSet();
        var isPreyAt = mobs.Select(m => preyIds.Contains(m.Id)).ToArray();
        // Số con tối đa một lượt có thể kéo: đường nào có đủ chừng đó mà vẫn không hơn thì khỏi mô phỏng.
        int ceiling = Math.Min(cap, prey.Count);
        if (ceiling < threshold || ceiling <= now) return null;
        AutoPullPlan? best = null;
        double bestScore = 0;
        foreach (var chain in Chains(self, prey))
        {
            var (tx, tz) = chain.Count > 0 ? (chain[^1].X, chain[^1].Z) : (self.X, self.Z);
            foreach (var (rx, rz) in Rallies(tx, tz, self))
            {
                if (!area.Contains(rx, rz)) continue;
                double travel = Length(self, chain, rx, rz) / self.MoveSpeed;
                if (travel > MaxSeconds || ceiling / (travel + 1.0) <= bestScore + 1e-9) continue;
                if (!Walkable(snap.Pathing, self, chain, rx, rz)) continue;
                if (Simulate(self, mobs, isPreyAt, chain, rx, rz, cap) is not { } end) continue;
                int caught = end.Spots.Count;
                if (caught < threshold || caught <= now || caught / (end.Seconds + 1.0) <= bestScore + 1e-9) continue;
                foreach (var (sk, cooldown) in skills)
                {
                    if (cooldown > end.Seconds) continue;
                    var spots = end.Spots;
                    var focus = spots.MinBy(s => double.Hypot(s.X - rx, s.Z - rz));
                    int hits = AoeHitPredictor.Predict(sk, rx, rz, spots, focus, AutoSkillClassifier.EffectiveRange(sk, self)).Hits;
                    if (hits < threshold || hits <= now) continue;
                    double score = hits / (end.Seconds + 1.0);   // cộng 1 s ra chiêu để lượt gần như tức thì không thắng tuyệt đối
                    if (score <= bestScore + 1e-9) continue;
                    bestScore = score;
                    best = new(sk, chain, rx, rz, end.MobIds, hits, end.Seconds);
                }
            }
        }
        return best;
    }

    /// <summary>Các chuỗi điểm chạm: bắt đầu từ vài con gần nhất, rồi nối dần sang con gần tiếp theo.</summary>
    private static IEnumerable<List<(string MobId, double X, double Z)>> Chains(AutoSelfState self, List<AutoEntityInfo> prey)
    {
        yield return new();
        foreach (var seed in prey.OrderBy(m => double.Hypot(m.X - self.X, m.Z - self.Z)).Take(MaxSeeds))
        {
            var chain = new List<(string, double, double)>();
            var left = new List<AutoEntityInfo>(prey);
            double x = self.X, z = self.Z;
            var next = seed;
            while (next != null && chain.Count < MaxTouches)
            {
                left.Remove(next);
                double pass = Math.Max(1.0, next.AcquireRange - TouchMargin), d = double.Hypot(next.X - x, next.Z - z);
                if (next.TargetEntityId != self.Id && d > pass)
                {
                    x += (next.X - x) * (d - pass) / d;
                    z += (next.Z - z) * (d - pass) / d;
                    chain.Add((next.Id, x, z));
                    yield return new(chain);
                }
                left.RemoveAll(m => double.Hypot(m.X - x, m.Z - z) <= m.AcquireRange - TouchMargin);
                next = left.MinBy(m => double.Hypot(m.X - x, m.Z - z));
            }
        }
    }

    private static IEnumerable<(double X, double Z)> Rallies(double x, double z, AutoSelfState self)
    {
        yield return (x, z);
        if (double.Hypot(x - self.X, z - self.Z) > 1) yield return (self.X, self.Z);
        foreach (double r in RallyDistances)
            for (int k = 0; k < 8; k++)
                yield return (x + r * Math.Cos(k * Math.PI / 4), z + r * Math.Sin(k * Math.PI / 4));
    }

    private static bool Walkable(PathingMap? map, AutoSelfState self, List<(string MobId, double X, double Z)> chain, double rx, double rz)
    {
        if (map == null) return true;
        double x = self.X, z = self.Z;
        foreach (var (_, tx, tz) in chain)
        {
            if (!map.HasClearance(x, z, tx, tz)) return false;
            (x, z) = (tx, tz);
        }
        return map.IsWalkable(rx, rz) && map.HasClearance(x, z, rx, rz);
    }

    private static double Length(AutoSelfState self, List<(string MobId, double X, double Z)> chain, double rx, double rz)
    {
        double x = self.X, z = self.Z, sum = 0;
        foreach (var (_, tx, tz) in chain)
        {
            sum += double.Hypot(tx - x, tz - z);
            (x, z) = (tx, tz);
        }
        return sum + double.Hypot(rx - x, rz - z);
    }

    private sealed record Outcome(double Seconds, List<(double X, double Z)> Spots, List<string> MobIds);

    private static Outcome? Simulate(AutoSelfState self, List<AutoEntityInfo> mobs, bool[] isPrey,
        List<(string MobId, double X, double Z)> chain, double rx, double rz, int cap)
    {
        var pos = new (double X, double Z)[mobs.Count];
        var awake = new bool[mobs.Count];
        for (int i = 0; i < mobs.Count; i++) (pos[i], awake[i]) = ((mobs[i].X, mobs[i].Z), mobs[i].TargetEntityId == self.Id);
        double hx = self.X, hz = self.Z;
        int leg = 0;
        for (double t = Step; t <= MaxSeconds + 1e-9; t += Step)
        {
            double budget = self.MoveSpeed * Step;
            while (budget > 1e-9 && leg <= chain.Count)
            {
                var (gx, gz) = leg < chain.Count ? (chain[leg].X, chain[leg].Z) : (rx, rz);
                double d = double.Hypot(gx - hx, gz - hz);
                if (d <= budget) { (hx, hz) = (gx, gz); budget -= d; leg++; continue; }
                hx += (gx - hx) * budget / d;
                hz += (gz - hz) * budget / d;
                budget = 0;
            }
            bool settled = leg > chain.Count;
            int count = 0;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                double d = double.Hypot(pos[i].X - hx, pos[i].Z - hz);
                if (!awake[i])
                {
                    if (d > m.AcquireRange) continue;
                    // Tinh Anh, boss hay quái khác loại bị kéo theo thì lượt gom này không đáng.
                    if (!isPrey[i] || !RallyWithinLeash(m, rx, rz)) return null;
                    awake[i] = true;
                }
                if (++count > cap) return null;
                double go = Math.Min(m.MoveSpeed * Step, d - m.AttackReach);
                if (go <= 1e-6) continue;
                // Chạy nhanh hơn quái quá nhiều thì nó bỏ cuộc giữa đường.
                if (d > m.AcquireRange * 1.4) return null;
                pos[i] = (pos[i].X + (hx - pos[i].X) * go / d, pos[i].Z + (hz - pos[i].Z) * go / d);
                if (double.Hypot(pos[i].X - (m.HomeX ?? m.X), pos[i].Z - (m.HomeZ ?? m.Z)) > m.LeashRange * 0.9) return null;
                if (d - go - m.AttackReach > 0.05) settled = false;
            }
            if (!settled) continue;
            var spots = new List<(double, double)>();
            var ids = new List<string>();
            for (int i = 0; i < mobs.Count; i++) if (awake[i]) { spots.Add(pos[i]); ids.Add(mobs[i].Id); }
            return spots.Count == 0 ? null : new(t, spots, ids);
        }
        return null;
    }
}
