using System;
using VLKT.Core;

namespace VLKT.Net;

// Đồng hành: chỉ đi theo chủ. Map gốc (zoW) ra lệnh đi mỗi giây, đồng hành không đánh và không bị đánh.
public partial class CoopNetworkManager
{
    private const double CompanionMinSpeed = 5.5, CompanionDistance = 150.0 / 64, CompanionTeleportRange = 800.0 / 64;

    private void TickCompanion(PlayerSession s, double delta)
    {
        if (s.Companion is not { } friend) return;
        friend.Tick(delta);
        double away = double.Hypot(s.Entity.X - friend.X, s.Entity.Z - friend.Z);
        if (away > CompanionTeleportRange || s.CompanionFollow.IsStuck)
        {
            // Kẹt sau tường hoặc chủ vừa dịch chuyển: tới cạnh chủ
            (friend.X, friend.Z) = ResolveWalkablePos(s.Entity.X - 1.8, s.Entity.Z - 1.8);
            s.CompanionFollow.Reset();
        }
        s.CompanionFollow.Update(friend, s.Entity, CompanionDistance,
            Math.Max(CompanionMinSpeed, FollowMover.SpeedMps(friend, s.Entity)), delta, Pathing);
    }
}
