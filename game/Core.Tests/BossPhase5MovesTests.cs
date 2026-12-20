using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5: hàm boss dịch chuyển theo đòn (zge, zlB, zlF) và vùng nổ lặp tại chỗ (zHU, zgX).</summary>
public sealed class BossPhase5MovesTests
{
    private static SkillEffectDef Circle(int waves) => new()
    {
        Kind = SkillEffectKind.AoE, Shape = SkillShape.TargetCircle, DamageKind = DamageKind.Physical,
        Radius = 200d / 64, Waves = waves, Delay = .3, WaveInterval = .3, StatScale = 1
    };

    [Fact]
    public void CasterTeleportsEachWaveThenReturnsAfterTheLastWave()
    {
        var e = Circle(3);
        e.CasterTeleportsToCenter = true;
        e.CasterReturnAfterSeconds = .2;
        var skill = CombatTestKit.Skill("tele", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        Assert.True(world.TryCast(hero, skill, null, 8, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, .35);
        Assert.Equal(8, hero.X, 6);
        CombatTestKit.Run(world, hero, dummies, .6);
        Assert.Equal(8, hero.X, 6);
        CombatTestKit.Run(world, hero, dummies, .3);
        Assert.Equal(0, hero.X, 6);
        Assert.Equal(0, hero.Z, 6);
    }

    [Fact]
    public void ChaseMovesLaterCentersToAHeroNearTheLastCenter()
    {
        var e = Circle(3);
        e.CasterTeleportsToCenter = true;
        e.ChaseHeroRadius = 800d / 64;
        var skill = CombatTestKit.Skill("chase", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        var foe = CombatTestKit.Dummy("foe", 6, 0);
        foe.IsPlayer = true;
        foe.IsStaticDummy = false;
        dummies.Add(foe);
        world.Register(foe);
        var all = new List<CombatEntity> { hero };
        all.AddRange(dummies);
        world.EntitySource = () => all;
        var centers = new List<double>();
        world.OnStrike += r => centers.Add(r.X);
        Assert.True(world.TryCast(hero, skill, null, 5, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, .35);
        foe.X = 9;
        CombatTestKit.Run(world, hero, dummies, .3);
        CombatTestKit.Run(world, hero, dummies, .3);
        Assert.Equal(new[] { 5d, 6d, 9d }, centers.Select(c => Math.Round(c, 6)).ToArray());
        Assert.Equal(9, hero.X, 6);
    }

    [Fact]
    public void RepeatTicksStrikeTheSameLockedPointAgain()
    {
        var e = Circle(1);
        e.Radius = 5;
        e.Delay = .5;
        e.FollowCaster = true;
        e.ScatterSquareHalf = 1e-6;
        e.ScatterImpactDelay = 1;
        e.RepeatTicks = 2;
        e.RepeatInterval = 1;
        var skill = CombatTestKit.Skill("repeat", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        var times = new List<double>();
        world.OnStrike += r => { if (r.Hits.Any(h => h.VictimId == "front")) times.Add(world.Time); };
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, .6);
        hero.X = 30;
        CombatTestKit.Run(world, hero, dummies, 4, .01);
        Assert.Equal(3, times.Count);
        Assert.InRange(times[0], 1.49, 1.52);
        Assert.InRange(times[1] - times[0], .99, 1.02);
        Assert.InRange(times[2] - times[1], .99, 1.02);
    }

    [Fact]
    public void Phase5BatchOneSlotsMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var zge = Assert.Single(MobSkillCatalog.For("n089")!.Instant!.Effects);
        Assert.Equal(14, zge.Waves);
        Assert.Equal(400d / 64, zge.ScatterSquareHalf, 8);
        Assert.True(zge.CasterTeleportsToCenter);
        Assert.Equal(.2, zge.CasterReturnAfterSeconds, 8);
        Assert.Equal(ControlStatus.Root, Assert.Single(zge.HitBuffs).Control);

        var zlB = Assert.Single(MobSkillCatalog.For("n0BR")!.Point!.Effects);
        Assert.Equal(9, zlB.Waves);
        Assert.Equal(800d / 64, zlB.ChaseHeroRadius, 8);
        var zlF = Assert.Single(MobSkillCatalog.For("n0E4")!.Point!.Effects);
        Assert.Equal(6, zlF.Waves);

        var zHU = Assert.Single(MobSkillCatalog.For("n08F")!.Instant!.Effects);
        Assert.Equal(10, zHU.Waves);
        Assert.Equal(5, zHU.RepeatTicks);
        Assert.Equal(800d / 64, zHU.ScatterSquareHalf, 8);
        Assert.True(zHU.Quang);

        var zgX = Assert.Single(MobSkillCatalog.For("n0C6")!.Instant!.Effects);
        Assert.Equal(5, zgX.RepeatTicks);
        Assert.Equal(2, zgX.HitBuffs.Count);
        var poison = Assert.Single(zgX.OnHit);
        Assert.Equal(DamageKind.Poison, poison.DamageKind);
        Assert.Equal(4, poison.Waves);

        var zlm = MobSkillCatalog.For("n0BR")!.Instant!;
        Assert.Equal(2, zlm.Effects.Count);
        Assert.All(zlm.Effects, x => { Assert.Equal(33, x.Waves); Assert.Equal(8, x.LaunchFacingJitterDeg); Assert.Equal(1500d / 64, x.Length, 8); });
        Assert.Equal(.55, MobSkillCatalog.For("n0DY")!.Instant!.Effects[0].Delay, 8);

        var zlZ = Assert.Single(MobSkillCatalog.For("n0AT")!.Instant!.Effects);
        Assert.Equal(600, zlZ.VolleyRotationsDeg[0]);
        Assert.Equal(30, zlZ.VolleyRotationsDeg[^1]);
        Assert.Equal(ElementType.Hoa, zlZ.Element);

        var z28 = Assert.Single(MobSkillCatalog.For("n0E7")!.Instant!.Effects);
        Assert.Equal(71 * 18d / 64, z28.Length, 8);
        Assert.Equal(15, z28.LaunchFacingJitterDeg);
        var zLf = Assert.Single(MobSkillCatalog.For("n0E7")!.Point!.Effects);
        Assert.Equal(.16 + 18 * .03125, zLf.Delay, 8);

        var zll = MobSkillCatalog.For("n07Y")!.Instant!;
        Assert.Equal(12, zll.Effects.Count);
        Assert.Equal(330, zll.Effects[^1].WaveAngleDeg);

        var ziY = Assert.Single(MobSkillCatalog.For("n0B3")!.Line!.Effects);
        Assert.Equal(new[] { 0d, 15, -15, 30, -30, 45, -45 }, ziY.BranchAnglesDeg);
        Assert.Equal(200d / 64, ziY.BurstRadius, 8);

        var zHs = Assert.Single(MobSkillCatalog.For("n0BO")!.Point!.Effects);
        Assert.Equal(.15, zHs.TargetHpLossPct, 8);
        Assert.True(zHs.ApplyHpLossBeforeRoll);
        var zgd = Assert.Single(MobSkillCatalog.For("n07R")!.Point!.Effects);
        Assert.Equal(1, zgd.TargetManaLossPct);
        Assert.Equal(4, Assert.Single(zgd.OnHit).Waves);
    }
}
