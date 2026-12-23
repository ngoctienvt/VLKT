using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Đi theo chủ cho đồng hành và thú triệu hồi. Người theo giữ một khoảng cách phía sau (theo hướng nó đang đứng so với chủ,
/// không theo hướng mặt chủ nên chủ quay người thì nó không chạy vòng), cập nhật mục tiêu mỗi nhịp thay vì đi từng đoạn rồi dừng.
/// Chỉ bắt đầu đi khi bị bỏ xa thêm <see cref="StartSlack"/>, đã đi thì bám sát tới khi chủ dừng: không bật tắt đi/đứng liên tục.
/// </summary>
public sealed class FollowMover
{
    /// <summary>Đang đứng thì chủ phải cách thêm chừng này mét mới đi theo.</summary>
    public const double StartSlack = 0.9;
    /// <summary>Tụt lại phía sau thì chạy nhanh hơn, mỗi mét tụt lại thêm phần này, tối đa <see cref="MaxCatchUp"/>.</summary>
    public const double CatchUpPerMeter = 0.08, MaxCatchUp = 0.3;
    /// <summary>Đang dở động tác đánh thì đứng yên đánh cho xong, trừ khi tụt lại quá chừng này mét.</summary>
    public const double BreakActionGap = 3.0;
    /// <summary>Không nhích được trong khoảng này mới chuyển sang đứng.</summary>
    private const double IdleGrace = 0.1;
    private const double RepathSeconds = 0.25, MinGap = 0.002;
    /// <summary>Phải tới sát điểm rẽ mới rẽ (như nhân vật chính): rẽ sớm thì cắt vào góc nhà rồi kẹt luôn ở đó.</summary>
    private const double WaypointReach = LocalMovePredictor.WaypointReach;
    /// <summary>Muốn đi mà bị chặn quá lâu: nơi gọi nên đưa người theo về cạnh chủ.</summary>
    public const double StuckSeconds = 1.5;
    private const double SqueezeRadius = 0.3;
    private const int SearchNodes = 3000;

    private readonly Queue<(double x, double z)> _path = new();
    private double _repath, _idle;

    public bool Following { get; private set; }
    public bool IsStuck => Following && _idle >= StuckSeconds;

    public void Reset()
    {
        Following = false;
        _path.Clear();
        _repath = _idle = 0;
    }

    /// <summary>
    /// Tốc độ (m/s) của người theo: của riêng nó, nhưng không thấp hơn tốc độ hiện tại của chủ (kể cả khi chủ cưỡi thú).
    /// Người theo đang bị làm chậm thì vẫn chậm đi theo đúng tỉ lệ đó.
    /// </summary>
    public static double SpeedMps(CombatEntity follower, CombatEntity owner)
    {
        double own = follower.GetEffectiveStats().EffectiveMoveSpeed;
        double slow = Math.Min(1, own / follower.BaseStats.EffectiveMoveSpeed);
        return Math.Max(own, owner.GetEffectiveStats().EffectiveMoveSpeed * slow) / 64.0;
    }

    /// <summary>Một nhịp đi theo; đặt vị trí, hướng mặt và hoạt ảnh đi/đứng của <paramref name="self"/>.</summary>
    public void Update(CombatEntity self, CombatEntity owner, double distance, double speedMps, double dt, PathingMap? pathing)
    {
        double away = double.Hypot(self.X - owner.X, self.Z - owner.Z);
        double gap = away - distance;
        if (self.ActionLockTimer > 0)
        {
            if (gap < BreakActionGap) return;
            self.ActionLockTimer = 0;
        }
        if (!Following && gap > StartSlack) { Following = true; _idle = _repath = 0; }
        if (!Following) { self.AnimState = "Stand"; return; }

        bool moved = false;
        if (gap > MinGap)
        {
            double goalX = owner.X + (self.X - owner.X) / away * distance, goalZ = owner.Z + (self.Z - owner.Z) / away * distance;
            double budget = speedMps * (1 + Math.Min(MaxCatchUp, gap * CatchUpPerMeter)) * dt;
            if (pathing != null) RefreshPath(self, goalX, goalZ, dt, pathing);
            moved = Advance(self, goalX, goalZ, budget, pathing);
        }
        _idle = moved ? 0 : _idle + dt;
        if (moved) self.AnimState = "Walk";
        else if (_idle >= IdleGrace)
        {
            self.AnimState = "Stand";
            // Đã tới nơi thì nghỉ hẳn; còn bị chặn thì vẫn tiếp tục tìm đường.
            if (gap <= MinGap) Reset();
        }
    }

    private void RefreshPath(CombatEntity self, double goalX, double goalZ, double dt, PathingMap pathing)
    {
        _repath -= dt;
        if (_repath > 0) return;
        _repath = RepathSeconds;
        _path.Clear();
        if (pathing.HasClearance(self.X, self.Z, goalX, goalZ)) return;
        var (x, z) = pathing.SnapToWalkable(goalX, goalZ, 8);
        foreach (var p in Pathfinder.FindPath(pathing, self.X, self.Z, x, z, maxExpandedNodes: SearchNodes)) _path.Enqueue(p);
    }

    /// <summary>Bị sượt mép tường thì lách với thân hẹp hơn; tâm vẫn phải nằm ngoài vùng chặn nên không đi xuyên nhà.</summary>
    private static bool Resolve(PathingMap pathing, CombatEntity self, double step, ref double nx, ref double nz)
    {
        if (pathing.TryResolveStep(self.X, self.Z, nx, nz, PathingMap.DefaultActorRadius, out double x, out double z)
            && double.Hypot(x - self.X, z - self.Z) >= step * 0.5) { (nx, nz) = (x, z); return true; }
        return pathing.TryResolveStep(self.X, self.Z, nx, nz, PathingMap.DefaultActorRadius * SqueezeRadius, out nx, out nz);
    }

    private bool Advance(CombatEntity self, double goalX, double goalZ, double budget, PathingMap? pathing)
    {
        double left = budget, travelled = 0;
        while (left > 1e-6)
        {
            while (_path.Count > 0 && double.Hypot(_path.Peek().x - self.X, _path.Peek().z - self.Z) < WaypointReach) _path.Dequeue();
            var (tx, tz) = _path.Count > 0 ? _path.Peek() : (goalX, goalZ);
            double dx = tx - self.X, dz = tz - self.Z, d = double.Hypot(dx, dz);
            if (d < 1e-4) break;
            double step = Math.Min(d, left);
            double nx = self.X + dx / d * step, nz = self.Z + dz / d * step;
            if (pathing != null && !Resolve(pathing, self, step, ref nx, ref nz)) break;
            double actual = double.Hypot(nx - self.X, nz - self.Z);
            if (actual < 1e-5) break;
            self.FaceTowards(tx, tz);
            (self.X, self.Z) = (nx, nz);
            travelled += actual;
            left -= step;
            if (actual < step * 0.95 || _path.Count == 0) break;
        }
        return travelled >= Math.Min(budget, 0.01) * 0.25;
    }
}
