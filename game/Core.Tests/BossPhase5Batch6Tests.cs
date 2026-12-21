using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5 lô 6–15: vòng hội tụ góc ngẫu nhiên (ziT), đạn gốc ngẫu nhiên trong hình vuông (zLN),
/// lệch ngẫu nhiên cộng trên góc đợt (z_B, zL1), và số liệu các hàm boss cuối.</summary>
public sealed class BossPhase5Batch6Tests
{
    private const double W = 1d / 64;

    private static SkillEffectDef Missile() => new()
    {
        Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Internal,
        Delay = .1, Length = 8, TravelSpeed = 100, LineWidth = 2, SampleMissileDisc = true
    };

    [Fact]
    public void RingRandomAngleStartsEachWaveOnTheRing()
    {
        var e = Missile();
        e.RingRadius = 600 * W; e.RingRandomAngle = true; e.Waves = 20; e.WaveInterval = .15;
        var skill = CombatTestKit.Skill("ring", e);
        var (world, boss, _) = CombatTestKit.Setup(skill, seed: 3);
        Assert.True(world.TryCast(boss, skill, null, 5, 5, out var res, out _));
        Assert.Equal(20, res!.ScheduledStrikes);
        var origins = res.Geometry!.MissileOrigins!.Select(p => (OriginX: p.X, OriginZ: p.Z)).ToList();
        Assert.Equal(20, origins.Count);
        Assert.All(origins, o => Assert.Equal(600 * W, Math.Sqrt((o.OriginX - 5) * (o.OriginX - 5) + (o.OriginZ - 5) * (o.OriginZ - 5)), 6));
        Assert.True(origins.Distinct().Count() > 10);
    }

    [Fact]
    public void RandomOriginSquareKeepsOriginsInsideTheSquare()
    {
        var e = Missile();
        e.BranchAnglesDeg = new() { 0 }; e.RandomOriginSquareHalf = 800 * W; e.Waves = 30;
        var skill = CombatTestKit.Skill("square", e);
        var (world, boss, _) = CombatTestKit.Setup(skill, seed: 5);
        Assert.True(world.TryCast(boss, skill, null, 5, 0, out var res, out _));
        var origins = res!.Geometry!.MissileOrigins!;
        Assert.Equal(30, origins.Count);
        Assert.All(origins, o => { Assert.InRange(o.X, -12.5, 12.5); Assert.InRange(o.Z, -12.5, 12.5); });
        Assert.Equal(30, res.Geometry.Angles!.Count);
    }

    [Fact]
    public void JitterAddsOnTopOfTheVolleyAngle()
    {
        var e = Missile();
        e.BranchAnglesDeg = new() { 0 }; e.LiveFacingVolley = true; e.LockCastDirection = true;
        e.LaunchFacingJitterDeg = 8; e.LaunchFacingJitterStepDeg = 4; e.Waves = 40; e.WaveInterval = .05;
        var skill = CombatTestKit.Skill("jit", e);
        var (world, boss, dummies) = CombatTestKit.Setup(skill, seed: 9);
        var angles = new List<double>();
        world.OnMissileLaunch += l => angles.Add(Math.Round(l.AngleDeg, 6));
        Assert.True(world.TryCast(boss, skill, null, 0, 10, out _, out _));
        CombatTestKit.Run(world, boss, dummies, 2.5);
        Assert.Equal(40, angles.Count);
        // Hướng thi triển (0, 10) là 270° trong hệ WC3 của game (Z = −Y); lệch là bội số của 4 trong [−8, 8].
        Assert.All(angles, a => Assert.Contains(Math.Round(((a % 360) + 360) % 360 - 270, 6), new[] { -8d, -4, 0, 4, 8 }));
        Assert.True(angles.Distinct().Count() > 1);
    }

    [Fact]
    public void Phase5LastBatchesMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var zo7 = Assert.Single(MobSkillCatalog.For("n0C8")!.Line!.Effects);
        Assert.True(zo7.MissileCarriesCaster);
        Assert.Equal(.2, zo7.DamagePerPreviousTarget, 8);
        Assert.Equal(7, zo7.OnHitChancePct, 8);
        Assert.True(zo7.OnHitChanceOncePerCast);

        var zO = MobSkillCatalog.For("n0DY")!.Line!.Effects;
        Assert.Equal(9, zO.Count);
        Assert.Equal(new[] { 8, 3, 1 }, zO.Take(3).Select(e => e.Waves));
        Assert.Equal(.4 + 14 * 3 * .03125, zO[2].Delay, 8);

        var zHZ = Assert.Single(MobSkillCatalog.For("n08F")!.Line!.Effects);
        Assert.Equal(10, zHZ.Waves);
        Assert.Equal(150 * W, zHZ.WaveAdvance, 8);
        Assert.Equal(4, Assert.Single(zHZ.OnHit).Waves);

        var zH9 = MobSkillCatalog.For("n075")!.Point!.Effects;
        Assert.Equal(4, zH9[0].Waves);
        Assert.Equal(5, zH9[1].Delay, 8);
        Assert.Equal(.2, zH9[1].PostDamageHpLossPct, 8);

        var zOK = MobSkillCatalog.For("n06G")!.Line!.Effects;
        Assert.Equal(6, zOK.Count);
        Assert.Equal(300 * W, Assert.Single(zOK[0].OnHit).Radius, 8);

        var zlQ = MobSkillCatalog.For("n0DU")!.Line!.Effects;
        Assert.Equal(3, zlQ.Count);
        Assert.Equal(.99, zlQ[0].TargetManaLossPct, 8);
    }
}
