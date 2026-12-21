using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5 lô 5: đạn phóng từ chỗ boss đứng lúc thi triển (z2F, z2o), nhát chém đánh ngã z2P, z2f/z2H/z2z/zF6/zg0.</summary>
public sealed class BossPhase5Batch5Tests
{
    private const double W = 1d / 64;

    private static SkillEffectDef Missile(bool fromOrigin) => new()
    {
        Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Internal,
        Delay = .3, Length = 8, TravelSpeed = 100, LineWidth = 2, SampleMissileDisc = true,
        LaunchFromCastOrigin = fromOrigin, LiveFacingVolley = true, LockCastDirection = true, BranchAnglesDeg = new() { 0 }
    };

    [Theory]
    [InlineData(true, 0d)]
    [InlineData(false, 30d)]
    public void LaunchFromCastOriginKeepsCastPosition(bool fromOrigin, double expectedZ)
    {
        var skill = CombatTestKit.Skill("origin", Missile(fromOrigin));
        var (world, boss, dummies) = CombatTestKit.Setup(skill);
        var launches = new List<double>();
        world.OnMissileLaunch += l => launches.Add(l.Z);
        Assert.True(world.TryCast(boss, skill, null, 10, 0, out _, out _));
        boss.Z = 30;
        CombatTestKit.Run(world, boss, dummies, .5);
        Assert.Equal(expectedZ, Assert.Single(launches), 6);
    }

    [Fact]
    public void Phase5BatchFiveSlotsMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var z2f = Assert.Single(MobSkillCatalog.For("n06W")!.Instant!.Effects);
        Assert.Equal(30, z2f.Waves);
        Assert.Equal(600, z2f.VolleyRotationsDeg[0]);
        Assert.Equal(20, z2f.VolleyRotationsDeg[^1]);

        var z2o = Assert.Single(MobSkillCatalog.For("n08D")!.Instant!.Effects);
        Assert.True(z2o.LaunchFromCastOrigin);
        Assert.Equal(700 * W, z2o.Length, 8);
        var boom = Assert.Single(z2o.OnEnd);
        Assert.Equal(300 * W, boom.Radius, 8);
        Assert.Equal(5, Assert.Single(boom.OnHit).Waves);

        var z2P = Assert.Single(MobSkillCatalog.For("n0DI")!.Line!.Effects);
        Assert.Equal(.5, z2P.PostDamageHpLossPct, 8);
        var kd = Assert.Single(z2P.HitBuffs);
        Assert.Equal(ControlStatus.Knockdown, kd.Control);
        Assert.Equal(5, kd.Duration, 8);

        var z2F = Assert.Single(MobSkillCatalog.For("n0DP")!.Line!.Effects);
        Assert.Equal(new[] { 0d, 90, 180, 270 }, z2F.BranchAnglesDeg);
        Assert.Equal(71 * 18 * W, z2F.Length, 8);

        var z2H = MobSkillCatalog.For("n0FD")!.Line!.Effects;
        Assert.Equal(2, z2H.Count);
        Assert.Equal(.08 + 16 * .03125, z2H[0].Delay, 8);

        var zF6 = Assert.Single(MobSkillCatalog.For("n0DW")!.Point!.Effects);
        Assert.Equal(6, zF6.Waves);
        Assert.Equal(7, Assert.Single(zF6.Procs).ChanceBase);

        var zg0 = Assert.Single(MobSkillCatalog.For("n0BH")!.Line!.Effects);
        Assert.Equal(7, zg0.BranchAnglesDeg.Count);
        Assert.Equal(150 * W, zg0.BurstRadius, 8);
    }
}
