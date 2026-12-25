using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

/// <summary>Số quái dự kiến trúng và điểm cần ngắm để trúng nhiều nhất.</summary>
public readonly record struct AoePrediction(int Hits, double AimX, double AimZ)
{
    /// <summary>Điểm ngắm lệch khỏi mục tiêu: phải gửi lệnh không kèm mục tiêu, vì host luôn ngắm vào mục tiêu nếu có.</summary>
    public bool FreeAim { get; init; }
}

/// <summary>
/// Dự đoán chiêu diện rộng trúng mấy con, theo đúng hình vùng trúng của combat (<see cref="SkillHitShapeResolver"/>):
/// chiêu quanh thân đếm quanh nhân vật, chiêu đặt điểm tìm tâm tốt nhất, chiêu thẳng / hình quạt tìm hướng tốt nhất.
/// </summary>
public static class AoeHitPredictor
{
    private const double Edge = 1e-6;

    /// <summary>Hiệu ứng gây sát thương theo vùng lên kẻ địch. Vùng nổ chậm gắn vào buff của mục tiêu không tính là đánh lan ngay.</summary>
    public static bool IsArea(SkillEffectDef e) => e.Enabled && !e.InterruptOnly && e.TargetTeam == TargetTeam.Enemy
        && e.BoundToTargetBuff.Length == 0
        && e.Shape != SkillShape.Single
        && (e.Kind is SkillEffectKind.Damage or SkillEffectKind.AoE or SkillEffectKind.Projectile or SkillEffectKind.Trap);

    public static bool HasArea(SkillDefinition sk)
    {
        for (int i = 0; i < sk.Effects.Count; i++)
            if (IsArea(sk.Effects[i]) && !sk.IsProcOnlyEffect(i)) return true;
        return false;
    }

    /// <summary>Thời gian từ lúc bấm tới lúc đòn đầu tiên chạm (s).</summary>
    public static double HitDelay(SkillDefinition sk)
    {
        double first = double.PositiveInfinity;
        for (int i = 0; i < sk.Effects.Count; i++)
            if (IsArea(sk.Effects[i]) && !sk.IsProcOnlyEffect(i)) first = Math.Min(first, sk.Effects[i].Delay);
        if (double.IsInfinity(first)) return 0;
        double gate = sk.Cast is { Gated: true } c ? c.GateSeconds > 0 ? c.GateSeconds : c.ChannelSeconds : 0;
        return first + gate;
    }

    /// <summary>Chỗ con quái sẽ đứng sau <paramref name="seconds"/> giây: đang đuổi mình thì chạy tới rồi dừng ở tầm đánh.</summary>
    public static (double X, double Z) Future(AutoEntityInfo mob, AutoSelfState self, double seconds)
    {
        if (seconds <= 0 || mob.MoveSpeed <= 0 || mob.TargetEntityId != self.Id || mob.HasControlDebuff()) return (mob.X, mob.Z);
        double d = double.Hypot(mob.X - self.X, mob.Z - self.Z);
        double step = Math.Min(mob.MoveSpeed * seconds, d - mob.AttackReach);
        if (step <= 0) return (mob.X, mob.Z);
        return (mob.X + (self.X - mob.X) * step / d, mob.Z + (self.Z - mob.Z) * step / d);
    }

    public static AoePrediction Predict(SkillDefinition sk, AutoSelfState self, IReadOnlyList<AutoEntityInfo> mobs, AutoEntityInfo target)
    {
        double delay = HitDelay(sk);
        var spots = new List<(double X, double Z)>(mobs.Count);
        bool seen = false;
        for (int i = 0; i < mobs.Count; i++)
        {
            if (!mobs[i].IsAlive) continue;
            spots.Add(Future(mobs[i], self, delay));
            seen |= mobs[i].Id == target.Id;
        }
        var focus = Future(target, self, delay);
        if (!seen && target.IsAlive) spots.Add(focus);
        return Predict(sk, self.X, self.Z, spots, focus, AutoSkillClassifier.EffectiveRange(sk, self));
    }

    /// <summary>Bản thuần hình học, dùng chung cho lúc ra chiêu và lúc mô phỏng đường gom quái.</summary>
    public static AoePrediction Predict(SkillDefinition sk, double ox, double oz, IReadOnlyList<(double X, double Z)> spots,
        (double X, double Z) focus, double range)
    {
        string aim = sk.Cast?.Targeting ?? SkillTargeting.Unit;
        // Quanh người có thể có cả trăm con trong tầm nhìn; con nào ngắm kiểu gì cũng không với tới thì bỏ ngay.
        double farthest = Math.Max(double.Hypot(focus.X - ox, focus.Z - oz), aim == SkillTargeting.Point && double.IsFinite(range) ? range : 0) + Reach(sk) + Spill(sk) + 1;
        if (aim != SkillTargeting.Point || double.IsFinite(range))
        {
            var close = new List<(double X, double Z)>(spots.Count);
            foreach (var s in spots)
                if (double.Hypot(s.X - ox, s.Z - oz) <= farthest) close.Add(s);
            spots = close;
        }
        if (aim == SkillTargeting.Self)
            return new(Count(sk, ox, oz, ox, oz, spots), ox, oz);

        var best = new AoePrediction(Count(sk, ox, oz, focus.X, focus.Z, spots), focus.X, focus.Z);
        // Chiêu phải trỏ vào một con, hoặc có phần đánh riêng mục tiêu: không ngắm chệch được.
        if (aim is not (SkillTargeting.Point or SkillTargeting.Facing) || NeedsTarget(sk) || best.Hits == spots.Count) return best;

        double reach = Reach(sk);
        double maxAim = aim == SkillTargeting.Point ? range : double.PositiveInfinity;
        var near = new List<(double X, double Z)>(spots.Count);
        foreach (var s in spots)
            if (double.Hypot(s.X - ox, s.Z - oz) <= (double.IsFinite(maxAim) ? maxAim + reach : reach + Edge)) near.Add(s);
        double bestOff = 0;
        void Try(double ax, double az)
        {
            if (double.Hypot(ax - ox, az - oz) > maxAim) return;
            double off = double.Hypot(ax - focus.X, az - focus.Z);
            if (best.FreeAim && best.Hits == spots.Count && off >= bestOff) return;   // đã trúng hết, chỉ còn hơn nhau ở độ lệch
            int n = Count(sk, ox, oz, ax, az, spots);
            if (n < best.Hits || n == best.Hits && (!best.FreeAim || off >= bestOff)) return;
            best = new(n, ax, az) { FreeAim = true };
            bestOff = off;
        }

        double radius = aim == SkillTargeting.Point ? CircleRadius(sk) : 0;
        for (int i = 0; i < near.Count; i++)
        {
            Try(near[i].X, near[i].Z);
            for (int j = i + 1; j < near.Count; j++)
            {
                double mx = (near[i].X + near[j].X) / 2, mz = (near[i].Z + near[j].Z) / 2;
                if (radius <= 0)
                {
                    // Hướng chia đôi góc giữa hai con.
                    double ui = double.Hypot(near[i].X - ox, near[i].Z - oz), uj = double.Hypot(near[j].X - ox, near[j].Z - oz);
                    if (ui < Edge || uj < Edge) continue;
                    double bx = (near[i].X - ox) / ui + (near[j].X - ox) / uj, bz = (near[i].Z - oz) / ui + (near[j].Z - oz) / uj;
                    if (double.Hypot(bx, bz) > 1e-3) Try(ox + bx * 5, oz + bz * 5);
                    continue;
                }
                double half = double.Hypot(near[j].X - near[i].X, near[j].Z - near[i].Z) / 2;
                if (half < Edge || half > radius) continue;
                Try(mx, mz);
                // Hai tâm có cả hai con nằm đúng trên vòng tròn.
                double h = Math.Sqrt(radius * radius - half * half) * 0.999;
                double nx = -(near[j].Z - near[i].Z) / (2 * half), nz = (near[j].X - near[i].X) / (2 * half);
                Try(mx + nx * h, mz + nz * h);
                Try(mx - nx * h, mz - nz * h);
            }
        }
        return best;
    }

    private static bool NeedsTarget(SkillDefinition sk)
    {
        if (sk.TargetRequirements.Count > 0) return true;
        foreach (var e in sk.Effects)
            if (e.StopWhenTargetDies || e.Shape == SkillShape.Single && e.TargetTeam == TargetTeam.Enemy && e.Kind != SkillEffectKind.Trap) return true;
        return false;
    }

    private static double CircleRadius(SkillDefinition sk)
    {
        double r = 0;
        foreach (var e in sk.Effects)
            if (IsArea(e) && e.Shape == SkillShape.TargetCircle) r = Math.Max(r, e.Radius + e.RingReach);
        return r;
    }

    /// <summary>Tầm xa nhất vùng trúng có thể với tới tính từ nhân vật (chiêu theo hướng) hoặc từ tâm (chiêu đặt điểm).</summary>
    private static double Reach(SkillDefinition sk)
    {
        double r = 0;
        foreach (var e in sk.Effects)
            if (IsArea(e))
                r = Math.Max(r, e.Shape switch
                {
                    SkillShape.TargetCircle => e.Radius + e.RingReach + e.CenterForward + e.MissileStartOffset + Math.Max(1, e.Waves) * e.WaveAdvance,
                    SkillShape.SelfCircle => e.Radius,
                    _ => e.Length + e.LineWidth / 2,
                });
        return r;
    }

    /// <summary>Phần vùng trúng lan ra ngoài <see cref="Reach"/>: vụ nổ khi chạm, các nhánh bay song song.</summary>
    private static double Spill(SkillDefinition sk)
    {
        double r = 0;
        foreach (var e in sk.Effects)
        {
            if (!IsArea(e)) continue;
            double s = Math.Max(e.BurstRadius, Math.Abs(e.WaveLateralStep) * Math.Max(1, e.Waves)) + e.MissileStartOffset + e.TravelSpeed * e.MissileInterval;
            foreach (double off in e.LateralOffsets) s = Math.Max(s, Math.Abs(off));
            double child = 0;
            foreach (var c in e.OnHit) child = Math.Max(child, c.Radius);
            foreach (var c in e.OnEnd) child = Math.Max(child, c.Radius);
            r = Math.Max(r, s + child);
        }
        return r;
    }

    /// <summary>Số con trúng ít nhất một hiệu ứng vùng khi ngắm vào (ax, az).</summary>
    public static int Count(SkillDefinition sk, double ox, double oz, double ax, double az, IReadOnlyList<(double X, double Z)> spots)
    {
        double dx = ax - ox, dz = az - oz, d = double.Hypot(dx, dz);
        if (d > 1e-6) { dx /= d; dz /= d; } else (dx, dz) = (1, 0);
        Span<bool> struck = spots.Count <= 64 ? stackalloc bool[spots.Count] : new bool[spots.Count];
        struck.Clear();
        for (int i = 0; i < sk.Effects.Count; i++)
        {
            var e = sk.Effects[i];
            if (!IsArea(e) || sk.IsProcOnlyEffect(i)) continue;
            if (e.StopOnFirstHit || e.BurstRadius > 0) { MarkFirstContact(e, ox, oz, dx, dz, ax, az, spots, struck); continue; }
            for (int k = 0; k < spots.Count; k++)
                if (!struck[k]) struck[k] = Hits(e, ox, oz, dx, dz, ax, az, spots[k].X, spots[k].Z);
        }
        int n = 0;
        foreach (bool b in struck) if (b) n++;
        return n;
    }

    /// <summary>Đạn nổ ở con đầu tiên gặp trên đường: chỉ con đó và những con trong bán kính nổ quanh nó bị trúng.</summary>
    private static void MarkFirstContact(SkillEffectDef e, double ox, double oz, double dx, double dz, double ax, double az,
        IReadOnlyList<(double X, double Z)> spots, Span<bool> struck)
    {
        if (e.OnHitAtMissileCenter && e.SampleMissileDisc && e.TravelSpeed * e.MissileInterval > 0)
        {
            MarkDiscExplosion(e, ox, oz, dx, dz, spots, struck);
            return;
        }
        int first = -1;
        double nearest = double.PositiveInfinity;
        for (int k = 0; k < spots.Count; k++)
        {
            if (!Hits(e, ox, oz, dx, dz, ax, az, spots[k].X, spots[k].Z)) continue;
            double along = (spots[k].X - ox) * dx + (spots[k].Z - oz) * dz;
            // Đạn quét bằng đĩa tròn: con lệch bên bị chạm muộn hơn con nằm giữa đường.
            double side = (spots[k].X - ox) * -dz + (spots[k].Z - oz) * dx;
            if (e.BurstRadius > 0) along -= Math.Sqrt(Math.Max(0, e.LineWidth * e.LineWidth / 4 - side * side));
            // Hai con bị chạm trong cùng một bước bay thì host lấy con đứng trước trong danh sách.
            if (e.TravelSpeed > 0) along = Math.Ceiling(Math.Max(along, 0) / (e.TravelSpeed * e.MissileInterval));
            if (along < nearest) (first, nearest) = (k, along);
        }
        if (first < 0) return;
        struck[first] = true;
        double blast = e.BurstRadius;
        foreach (var child in e.OnHit)
            if (child.Shape == SkillShape.TargetCircle && child.Kind is (SkillEffectKind.AoE or SkillEffectKind.Damage)) blast = Math.Max(blast, child.Radius);
        // Vụ nổ khi đạn dừng nằm ở đầu đạn, tính theo bước bay, chứ không ở chân con bị chạm.
        double step = e.TravelSpeed * e.MissileInterval;
        double gap = Math.Max(0, (spots[first].X - ox) * dx + (spots[first].Z - oz) * dz - e.LineWidth / 2 - e.MissileStartOffset);
        double head = e.MissileStartOffset + (step > 0 ? (Math.Floor(gap / step) + 1) * step : gap);
        foreach (var child in e.OnEnd)
            if (child.Shape == SkillShape.TargetCircle && child.TargetTeam == TargetTeam.Enemy && child.Kind is (SkillEffectKind.AoE or SkillEffectKind.Damage))
                for (int k = 0; k < spots.Count; k++)
                    if (double.Hypot(spots[k].X - ox - dx * head, spots[k].Z - oz - dz * head) <= child.Radius) struck[k] = true;
        if (blast <= 0) return;
        for (int k = 0; k < spots.Count; k++)
            if (double.Hypot(spots[k].X - spots[first].X, spots[k].Z - spots[first].Z) <= blast) struck[k] = true;
    }

    // Find the first discrete disc that touches an enemy, including off-axis contacts.
    private static void MarkDiscExplosion(SkillEffectDef e, double ox, double oz, double dx, double dz,
        IReadOnlyList<(double X, double Z)> spots, Span<bool> struck)
    {
        double step = e.TravelSpeed * e.MissileInterval;
        double radius = e.LineWidth / 2, head = double.PositiveInfinity;
        foreach (var (x, z) in spots)
        {
            double side = (z - oz) * dx - (x - ox) * dz;
            if (Math.Abs(side) > radius) continue;
            double along = (x - ox) * dx + (z - oz) * dz;
            double half = Math.Sqrt(radius * radius - side * side);
            double tick = Math.Max(1, Math.Ceiling((along - half - e.MissileStartOffset) / step));
            double contact = Math.Min(e.Length, e.MissileStartOffset + tick * step);
            if (Math.Abs(contact - along) <= half) head = Math.Min(head, contact);
        }
        if (!double.IsFinite(head)) return;
        foreach (var child in e.OnHit)
            if (child.Shape == SkillShape.TargetCircle && child.TargetTeam == TargetTeam.Enemy)
                for (int k = 0; k < spots.Count; k++)
                    if (double.Hypot(spots[k].X - ox - head * dx, spots[k].Z - oz - head * dz) <= child.Radius)
                        struck[k] = true;
    }

    private static bool Hits(SkillEffectDef e, double ox, double oz, double dx, double dz, double ax, double az, double px, double pz)
    {
        if (e.SpreadEven)
        {
            int n = Math.Max(1, e.Waves);
            for (int k = 1; k <= n; k++)
            {
                double a = (k * 360.0 / n + e.SpreadOffsetDeg) * Math.PI / 180;
                if (SkillHitShapeResolver.Inside(e, ax, az, Math.Cos(a), -Math.Sin(a), ax, az, px, pz)) return true;
            }
            return false;
        }
        if (e.CenterForward > 0) (ax, az) = (ox + dx * e.CenterForward, oz + dz * e.CenterForward);
        if (e.RingCentres.Count > 0)
        {
            foreach (var (hx, hz) in e.CentresAround(ax, az))
                if (SkillHitShapeResolver.Inside(e, ox, oz, dx, dz, hx, hz, px, pz)) return true;
            return false;
        }
        if (e.WaveAdvance > 0)
        {
            for (int w = 0; w < Math.Max(1, e.Waves); w++)
            {
                var (cx, cz) = SkillHitShapeResolver.WaveCenter(e, w, ox, oz, dx, dz);
                if (SkillHitShapeResolver.Inside(e, ox, oz, dx, dz, cx, cz, px, pz)) return true;
            }
            return false;
        }
        if (e.WaveLateralStep != 0)
        {
            int waves = Math.Max(1, e.Waves);
            for (int w = 0; w < waves; w++)
            {
                double off = (w - (waves - 1) * 0.5) * e.WaveLateralStep;
                if (SkillHitShapeResolver.Inside(e, ox, oz, dx, dz, ax - dz * off, az + dx * off, px, pz)) return true;
            }
            return false;
        }
        if (e.BranchAnglesDeg.Count == 0) return Lateral(e, ox, oz, dx, dz, ax, az, px, pz);
        foreach (double deg in e.BranchAnglesDeg)
        {
            double a = deg * Math.PI / 180;
            double bx = e.AbsoluteBranchAngles ? Math.Cos(a) : dx * Math.Cos(a) + dz * Math.Sin(a);
            double bz = e.AbsoluteBranchAngles ? -Math.Sin(a) : dz * Math.Cos(a) - dx * Math.Sin(a);
            if (Lateral(e, ox, oz, bx, bz, ax, az, px, pz)) return true;
        }
        return false;
    }

    private static bool Lateral(SkillEffectDef e, double ox, double oz, double dx, double dz, double ax, double az, double px, double pz)
    {
        // Đạn quét bằng đĩa tròn nên với thêm nửa bề rộng ở hai đầu đường bay.
        if (e.SampleMissileDisc && e.Shape == SkillShape.Line && e.LateralOffsets.Count == 0)
        {
            // Nhịp quét đầu tiên đã ở phía trước một bước bay.
            double start = Math.Min(e.Length, e.MissileStartOffset + e.TravelSpeed * e.MissileInterval);
            return SkillHitShapeResolver.DistanceToSegment(px, pz, ox + dx * start, oz + dz * start,
                ox + dx * e.Length, oz + dz * e.Length) <= e.LineWidth / 2;
        }
        if (e.LateralOffsets.Count == 0) return SkillHitShapeResolver.Inside(e, ox, oz, dx, dz, ax, az, px, pz);
        foreach (double off in e.LateralOffsets)
            if (SkillHitShapeResolver.Inside(e, ox - dz * off, oz + dx * off, dx, dz, ax, az, px, pz)) return true;
        return false;
    }

    /// <summary>
    /// Lệnh ra chiêu ngắm vào chỗ trúng nhiều nhất. Chỉ ngắm chệch khỏi mục tiêu khi trúng thêm được ít nhất một con.
    /// </summary>
    public static AutoIntent Cast(SkillDefinition sk, AutoPlaySnapshot snap, AutoEntityInfo target, string reason)
    {
        if (HasArea(sk) && sk.Cast?.Targeting is (SkillTargeting.Point or SkillTargeting.Facing))
        {
            var aim = Predict(sk, snap.Self, snap.NearbyEnemies, target);
            if (aim.FreeAim)
            {
                // Bắn ra sau lưng: quay mặt về phía đối diện chỗ cần trúng.
                var (ax, az) = RearShotRules.IsRearShot(sk) ? RearShotRules.Opposite(snap.Self.X, snap.Self.Z, aim.AimX, aim.AimZ) : (aim.AimX, aim.AimZ);
                return AutoIntent.CastSkill(sk.Id, "", ax, az, reason);
            }
        }
        return AutoIntent.CastSkill(sk.Id, target.Id, target.X, target.Z, reason);
    }

    /// <summary>Số con trúng nhiều nhất trong các chiêu của các đường chuỗi; không chiêu nào có vùng thì đếm quanh mục tiêu.</summary>
    public static int BestHits(IEnumerable<SkillDefinition> skills, AutoPlaySnapshot snap, AutoEntityInfo target, double fallbackRadius)
    {
        int best = -1;
        foreach (var sk in skills)
            if (HasArea(sk)) best = Math.Max(best, Predict(sk, snap.Self, snap.NearbyEnemies, target).Hits);
        return best >= 0 ? best : AutoRotationRules.CountEnemiesNear(snap.NearbyEnemies, target.X, target.Z, fallbackRadius);
    }
}
