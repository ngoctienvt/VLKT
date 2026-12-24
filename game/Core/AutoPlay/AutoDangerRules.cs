using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

/// <summary>Vùng sắp nổ trên mặt đất. Tròn: SizeX là bán kính. Chữ nhật: SizeX, SizeZ là bề rộng và bề sâu.</summary>
public readonly record struct DangerZone(bool Circle, double X, double Z, double SizeX, double SizeZ, double Until)
{
    /// <summary>Khoảng cách tới mép vùng; âm = đang ở trong.</summary>
    public double EdgeDistance(double x, double z)
    {
        if (Circle) return double.Hypot(x - X, z - Z) - SizeX;
        double dx = Math.Abs(x - X) - SizeX / 2, dz = Math.Abs(z - Z) - SizeZ / 2;
        return dx <= 0 && dz <= 0 ? Math.Max(dx, dz) : double.Hypot(Math.Max(dx, 0), Math.Max(dz, 0));
    }
}

/// <summary>Né vùng báo trước khi treo máy: ra khỏi vùng theo đường thẳng ngắn nhất, không chạy sang vùng khác, không quay lại khi chưa nổ.</summary>
public static class AutoDangerRules
{
    /// <summary>Vùng trúng cả khi chỉ chạm mép người.</summary>
    public const double BodyMargin = 0.5;
    /// <summary>Ra khỏi mép thêm chừng này mét mới dừng.</summary>
    public const double ExitMargin = 1.0;
    public const double InterruptBelowHpPct = 50.0;
    private const int Directions = 24;
    private const double Step = 0.25, MaxRun = 60.0;

    public static AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayState state)
    {
        state.Dangers.RemoveAll(d => d.Until <= snap.NowSeconds);
        var self = snap.Self;
        if (state.Dangers.Count == 0 || !self.CanMove) return null;
        double left = double.PositiveInfinity;
        foreach (var d in state.Dangers)
            if (d.EdgeDistance(self.X, self.Z) < BodyMargin) left = Math.Min(left, d.Until - snap.NowSeconds);
        if (double.IsInfinity(left)) return null;
        if (self.IsChanneling && self.HpPct >= InterruptBelowHpPct) return null;
        if (Exit(snap, state) is not { } to) return null;
        // Không kịp ra thì đứng lại đánh tiếp còn hơn vừa trúng đòn vừa mất lượt.
        return to.Distance > left * Math.Max(0.1, self.MoveSpeed) ? null : AutoIntent.Move(to.X, to.Z, "Né vùng nguy hiểm");
    }

    /// <summary>Lệnh sắp gửi có đưa mình vào vùng sắp nổ không; nếu có thì đứng chờ.</summary>
    public static AutoIntent Guard(AutoIntent intent, AutoPlaySnapshot snap, AutoPlayState state)
    {
        if (state.Dangers.Count == 0) return intent;
        bool walks = intent.Kind == AutoIntentKind.Move || (intent.Kind == AutoIntentKind.AttackTarget
            && double.Hypot(intent.TargetX - snap.Self.X, intent.TargetZ - snap.Self.Z) > snap.Self.WeaponRangeMeters + BodyMargin);
        if (!walks || Inside(state, snap.Self.X, snap.Self.Z, BodyMargin)) return intent;
        double dist = double.Hypot(intent.TargetX - snap.Self.X, intent.TargetZ - snap.Self.Z);
        for (double at = Math.Min(Step, dist); ; at = Math.Min(at + Step, dist))
        {
            double k = dist <= 0 ? 0 : at / dist;
            if (Inside(state, snap.Self.X + (intent.TargetX - snap.Self.X) * k, snap.Self.Z + (intent.TargetZ - snap.Self.Z) * k, BodyMargin))
                return AutoIntent.None("Chờ vùng nguy hiểm tan");
            if (at >= dist) return intent;
        }
    }

    private static bool Inside(AutoPlayState state, double x, double z, double margin)
    {
        foreach (var d in state.Dangers)
            if (d.EdgeDistance(x, z) < margin - 1e-9) return true;
        return false;
    }

    private static (double X, double Z, double Distance)? Exit(AutoPlaySnapshot snap, AutoPlayState state)
    {
        var self = snap.Self;
        var angles = new List<double>();
        foreach (var d in state.Dangers)
            if (d.Circle && d.EdgeDistance(self.X, self.Z) < BodyMargin && double.Hypot(self.X - d.X, self.Z - d.Z) > 0.01)
                angles.Add(Math.Atan2(self.Z - d.Z, self.X - d.X));   // thẳng ra ngoài từ tâm là gần nhất
        for (int i = 0; i < Directions; i++) angles.Add(i * 2 * Math.PI / Directions);

        (double X, double Z, double Distance)? best = null;
        foreach (double a in angles)
        {
            double cos = Math.Cos(a), sin = Math.Sin(a);
            for (double r = Step; r <= MaxRun && r < (best?.Distance ?? double.PositiveInfinity) - 1e-9; r += Step)
            {
                double x = self.X + cos * r, z = self.Z + sin * r;
                if (Inside(state, x, z, ExitMargin)) continue;
                if (snap.Pathing == null || (snap.Pathing.IsWalkable(x, z) && snap.Pathing.HasClearance(self.X, self.Z, x, z))) best = (x, z, r);
                break;
            }
        }
        return best;
    }
}
