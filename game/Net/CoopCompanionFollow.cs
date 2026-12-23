using System;
using VLKT.Core;

namespace VLKT.Net;

// Đồng hành: đi theo chủ và phụ đánh mục tiêu chủ đang đánh.
public partial class CoopNetworkManager
{
    private const double CompanionMinSpeed = 5.5, CompanionDistance = 2.6, CompanionTeleportRange = 18.0;
    private const double CompanionAttackRange = 6.0;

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
            away = CompanionDistance;
        }
        s.CompanionFollow.Update(friend, s.Entity, CompanionDistance,
            Math.Max(CompanionMinSpeed, FollowMover.SpeedMps(friend, s.Entity)), delta, Pathing);
        // Đang bị bỏ xa thì lo chạy theo, không dừng lại đánh.
        if (away - CompanionDistance < FollowMover.BreakActionGap) CompanionAssist(s, friend);
    }

    private void CompanionAssist(PlayerSession s, CombatEntity friend)
    {
        if (string.IsNullOrEmpty(s.AutoAttackTargetMobId) || !Mobs.TryGetValue(s.AutoAttackTargetMobId, out var mt)
            || mt.entity is not { IsAlive: true, Invulnerable: false } mob) return;
        if (friend.AttackCooldownTimer > 0 || double.Hypot(mob.X - friend.X, mob.Z - friend.Z) >= CompanionAttackRange) return;
        friend.AttackCooldownTimer = 1.2;
        friend.FaceTowards(mob.X, mob.Z);
        friend.TriggerAction("Attack", 0.55);
        double dmg = Math.Max(15, s.Entity.GetEffectiveStats().NgoaiCong * 0.45);
        double hpBefore = mob.CurrentHp;
        mob.CurrentHp = Math.Max(0, hpBefore - dmg);
        Combat?.Sink.Report(s.Entity, mob, hpBefore - mob.CurrentHp, new DamageTag(DamageOrigin.Companion));
        EmitCombatVfx("companion", (float)mob.X, (float)mob.Z, (float)dmg, false);
        BroadcastHeroHit(friend, mob, HeroStrike.Slash, false);
        if (!mob.IsAlive) HandleMobKilled(s, mob);
    }
}
