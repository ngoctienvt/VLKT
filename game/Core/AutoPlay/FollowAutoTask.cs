using System;
using System.Collections.Generic;

namespace VLKT.Core.AutoPlay;

/// <summary>Người dẫn đường do host báo. <paramref name="Busy"/> khác rỗng = đang trên thuyền, đang bay...: chưa thể tới gần.</summary>
public sealed record FollowLeader(string Id, string Name, double X, double Z)
{
    public string TargetId { get; init; } = "";
    public double HpPct { get; init; } = 100.0;
    public bool Alive { get; init; } = true;
    public string Busy { get; init; } = "";
    public bool InDungeon { get; init; }
    /// <summary>Nơi người dẫn sắp được đưa tới (đang niệm xe / Hồi Thành Phù).</summary>
    public (double X, double Z)? Destination { get; init; }
}

/// <summary>Leader null = người dẫn không còn trong phòng.</summary>
public sealed record FollowWorld(FollowLeader? Leader, bool SelfInDungeon);

public static class FollowRules
{
    /// <summary>Theo người này có tạo thành vòng (hai hay nhiều người theo lẫn nhau) không.</summary>
    public static bool WouldLoop(string self, string leader, Func<string, string> followingOf)
    {
        var seen = new HashSet<string>();
        for (string at = leader; at.Length > 0 && seen.Add(at); at = followingOf(at))
            if (at == self) return true;
        return false;
    }
}

/// <summary>Chạy theo một đồng đội và đánh cùng. Thứ tự mục tiêu nằm ở <see cref="AutoTargetPicker"/> và <see cref="AutoTargetFilter"/>.</summary>
public sealed class FollowAutoTask : IAutoTask
{
    public const string GoAction = "party_go", SetAction = "follow_set";
    /// <summary>Đứng cách người dẫn chừng này; chỉ chạy khi xa hơn <see cref="RunBeyond"/> và chạy tới khi còn <see cref="StopWithin"/>.</summary>
    public const double KeepDistance = 4.5, StopWithin = 6.0, RunBeyond = 8.0;
    public const double BreakFightBeyond = 20.0, TravelBeyond = 60.0;
    /// <summary>ReplySeconds: chờ host trả lời chừng này mới xin lại, không gửi dồn.</summary>
    public const double LostSeconds = 60.0, TravelCastSeconds = 4.5, ReplySeconds = 10.0, GoFailSeconds = 4.0;

    /// <summary>Phần Godot cập nhật trước mỗi nhịp.</summary>
    public FollowWorld World { get; set; } = new(null, false);
    public string Status { get; private set; } = "";
    public bool Travelling => _now < _travelUntil;
    /// <summary>Số lần phải nhờ Xa Phu để đuổi kịp.</summary>
    public int Trips { get; private set; }

    private double _now, _travelUntil = -1, _nextGoAt, _lostSince = -1, _lastX = double.NaN, _lastZ;
    private bool _running, _breakOff;

    public void Reset()
    {
        Status = "";
        Trips = 0;
        (_travelUntil, _nextGoAt, _lostSince, _lastX) = (-1, 0, -1, double.NaN);
        (_running, _breakOff) = (false, false);
    }

    private bool CanReach(FollowLeader lead) => lead.Alive && lead.Busy.Length == 0 && lead.InDungeon == World.SelfInDungeon;

    public void Prepare(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        _now = snap.NowSeconds;
        var self = snap.Self;
        if (World.Leader is { } lead && CanReach(lead))
        {
            state.Filter = new AutoTargetFilter { Leader = new(lead.Id, lead.X, lead.Z, lead.TargetId, config.FollowMode) { HpPct = lead.HpPct } };
            state.SetAnchor(lead.X, lead.Z);
            return;
        }
        // Chưa tới gần được: đứng yên tại chỗ, chỉ đánh trả.
        state.Filter = new AutoTargetFilter { RetaliateOnly = true };
        state.SetAnchor(self.X, self.Z);
    }

    public AutoIntent WhenDead(AutoPlaySnapshot snap)
    {
        _now = snap.NowSeconds;
        _travelUntil = -1;
        Status = "Trọng thương, chờ hồi sinh";
        return AutoIntent.None(Status);
    }

    public AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        var self = snap.Self;
        bool moved = !double.IsNaN(_lastX) && double.Hypot(self.X - _lastX, self.Z - _lastZ) > 0.05;
        (_lastX, _lastZ) = (self.X, self.Z);
        if (World.Leader is not { } lead)
        {
            if (_lostSince < 0) _lostSince = _now;
            if (_now - _lostSince >= LostSeconds) return AutoIntent.Stop("Auto dừng: người dẫn đã rời phòng.");
            Status = "Mất kết nối với người dẫn, đang chờ";
            return null;
        }
        _lostSince = -1;
        if (!CanReach(lead))
        {
            (_running, _breakOff, _travelUntil) = (false, false, -1);
            Status = !lead.Alive ? $"{lead.Name} đang trọng thương, đứng chờ"
                : lead.Busy.Length > 0 ? $"{lead.Name} {lead.Busy}, đứng chờ"
                : lead.InDungeon ? $"{lead.Name} đang trong phụ bản, đứng chờ" : $"{lead.Name} đã rời phụ bản, đứng chờ";
            return null;
        }

        double dist = double.Hypot(lead.X - self.X, lead.Z - self.Z);
        // Người dẫn đang niệm xe đi xa: lên xe theo ngay để tới cùng lúc.
        if (lead.Destination is { } to && double.Hypot(to.X - self.X, to.Z - self.Z) > TravelBeyond)
        {
            Status = $"Lên xe theo {lead.Name}";
            return Travelling || _now < _nextGoAt ? AutoIntent.None(Status) : Go(lead);
        }
        if (dist <= TravelBeyond) { if (dist <= RunBeyond) _breakOff = false; }
        else
        {
            _breakOff = true;
            Status = $"Đang tới chỗ {lead.Name} ({dist:F0} m)";
            // Đang niệm xe, hoặc host đang đưa chân chạy đường dài: đừng gửi lệnh khác chen vào.
            if (Travelling || (moved && Trips > 0) || _now < _nextGoAt) return AutoIntent.None(Status);
            return Go(lead);
        }
        if (dist > BreakFightBeyond) _breakOff = true;
        if (!_breakOff)
        {
            Status = $"Theo {lead.Name}";
            return null;
        }
        return Run(snap, state, lead, dist);
    }

    /// <summary>Không có gì để đánh: chỉ chạy khi đã xa hơn 8 m, để không giật tới lui.</summary>
    public AutoIntent? Idle(AutoPlaySnapshot snap, AutoPlayConfig config, AutoPlayState state)
    {
        if (World.Leader is not { } lead || !CanReach(lead)) return null;
        double dist = double.Hypot(lead.X - snap.Self.X, lead.Z - snap.Self.Z);
        if (dist > RunBeyond) _running = true;
        else if (dist <= StopWithin) _running = false;
        if (_running) return Run(snap, state, lead, dist);
        state.WasMovingTowardTarget = false;   // đứng yên ở đây là chủ ý, lần chạy sau đừng tính thành bị kẹt
        return null;
    }

    private AutoIntent Run(AutoPlaySnapshot snap, AutoPlayState state, FollowLeader lead, double dist)
    {
        Status = $"Chạy theo {lead.Name} ({dist:F0} m)";
        if (!snap.Self.CanMove || Travelling)
        {
            state.WasMovingTowardTarget = false;
            return AutoIntent.None(Status);
        }
        var (x, z, range) = Spot(snap, lead);
        if (AutoMovementRules.BuildMoveStep(snap, state, "follow", x, z, range, Status) is { } step) return step;
        // Góc của mình không tới được: chạy thẳng tới người dẫn.
        if (AutoMovementRules.BuildMoveStep(snap, state, "follow:direct", lead.X, lead.Z, StopWithin, Status) is { } direct) return direct;
        // Bị tường chặn: nhờ host tìm đường xa hơn hoặc đi xe.
        return _now < _nextGoAt ? AutoIntent.None(Status) : Go(lead);
    }

    private AutoIntent Go(FollowLeader lead)
    {
        _nextGoAt = _now + ReplySeconds;
        return AutoIntent.UiAction(GoAction, lead.Id, 0, $"Tới chỗ {lead.Name}");
    }

    public void OnGoResult(bool ok, double now)
    {
        if (!ok) { _nextGoAt = now + GoFailSeconds; return; }
        Trips++;
        _travelUntil = now + TravelCastSeconds;
        _nextGoAt = _travelUntil;
    }

    /// <summary>Chỗ đứng cạnh người dẫn: mỗi người theo một góc riêng để không chồng lên nhau, tránh chỗ có tường.</summary>
    internal static (double X, double Z, double Range) Spot(AutoPlaySnapshot snap, FollowLeader lead)
    {
        double angle = AngleOf(snap.Self.Id);
        for (int i = 0; i < 6; i++)
        {
            double a = angle + i * Math.PI / 3;
            double x = lead.X + Math.Cos(a) * KeepDistance, z = lead.Z + Math.Sin(a) * KeepDistance;
            if (snap.Pathing == null || (snap.Pathing.IsWalkable(x, z) && snap.Pathing.HasClearance(lead.X, lead.Z, x, z))) return (x, z, 1.4);
        }
        return (lead.X, lead.Z, StopWithin);
    }

    /// <summary>Mã nhân vật cố định → góc cố định (không dùng GetHashCode vì mỗi lần chạy một khác).</summary>
    public static double AngleOf(string id)
    {
        uint h = 2166136261;
        foreach (char c in id) h = (h ^ c) * 16777619;
        return h % 12 * Math.PI / 6;
    }
}
