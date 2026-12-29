using System;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Treo máy tự lên/xuống ngựa cho các phái đánh bộ (lên ngựa là khoá chiêu): tới gần quái thì xuống để đánh,
/// đang đi đường hoặc còn xa thì lên cho nhanh.
/// </summary>
public static class AutoMountRules
{
    /// <summary>Quái đang đánh trong tầm này (mét) thì xuống ngựa.</summary>
    public const double DismountRange = 12;
    /// <summary>Không còn quái trong tầm này và đích xa hơn thế thì mới lên ngựa.</summary>
    public const double RemountRange = 25;
    /// <summary>Giữa hai lần bấm chờ chừng này giây để trạng thái kịp về (máy khách).</summary>
    public const double ToggleGapSeconds = 2;

    /// <summary>Lệnh lên/xuống ngựa cho nhịp này, null nếu không cần.</summary>
    public static AutoIntent? Decide(AutoPlaySnapshot snap, AutoPlayState state, AutoEntityInfo? target, bool travelling)
    {
        var me = snap.Self;
        bool moving = !double.IsNaN(state.RideCheckX) && double.Hypot(me.X - state.RideCheckX, me.Z - state.RideCheckZ) > 0.3;
        (state.RideCheckX, state.RideCheckZ) = (me.X, me.Z);
        if (!NgoaiHinhRules.FightsOnFoot(me.SectId) || snap.NowSeconds < state.NextRideToggleSeconds) return null;

        double Distance(double x, double z) => double.Hypot(x - me.X, z - me.Z);
        bool Engaged(double range) => (target != null && Distance(target.X, target.Z) <= range)
            || snap.NearbyEnemies.Any(m => m.IsAlive && m.TargetEntityId == me.Id && Distance(m.X, m.Z) <= range);

        // Đang chạy đường dài (kể cả bị quái đuổi theo) thì cứ cưỡi, tới nơi mới xuống.
        bool running = travelling && moving;
        bool far = target != null ? Distance(target.X, target.Z) > RemountRange
            : state.HasAnchor && Distance(state.AnchorX, state.AnchorZ) > RemountRange;
        bool toggle = me.IsMounted
            ? !running && Engaged(DismountRange)
            : me.CanRide && (running || (!travelling && far && !Engaged(RemountRange)));
        if (!toggle) return null;

        state.NextRideToggleSeconds = snap.NowSeconds + ToggleGapSeconds;
        return AutoIntent.UiAction("ngoai_hinh", "ride", 0, me.IsMounted ? "Xuống ngựa để đánh" : "Lên ngựa đi đường");
    }
}
