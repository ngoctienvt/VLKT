using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossRemainingHandlersTests
{
    [Fact]
    public void RandomOriginSamplingAppliesBaseOffsetAndDiscreteJassChoices()
    {
        var effect = new SkillEffectDef
        {
            Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Physical,
            Waves = 50, Delay = .1, WaveInterval = .1, TravelSpeed = 15, Length = 1200d / 64,
            LineWidth = 100d / 64, SampleMissileDisc = true, RandomOriginFromCaster = true,
            RandomOriginBaseAlong = -300d / 64, RandomOriginAlongMin = -900d / 64,
            RandomOriginAlongMax = 700d / 64, RandomOriginAlongStep = 200d / 64,
            RandomOriginAnglesDeg = new() { -90, 0, 90 }
        };
        var skill = CombatTestKit.Skill("zli-origin", effect);
        var (world, boss, _) = CombatTestKit.Setup(skill, seed: 11);
        Assert.True(world.TryCast(boss, skill, null, 0, 0, out var result, out _));
        var origins = result!.Geometry!.MissileOrigins!;
        Assert.Equal(50, origins.Count);
        Assert.True(origins.Select(s => (Math.Round(s.X, 5), Math.Round(s.Z, 5))).Distinct().Count() > 1);
        Assert.All(origins, s => Assert.InRange(s.X, -20, 20));
    }
    [Fact]
    public void ZliUsesFiftyPhysicalMissilesWithDiscreteJassOrigins()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n05X")!.Instant!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(50, e.Waves);
        Assert.Equal(DamageKind.Physical, e.DamageKind);
        Assert.Equal(1200d / 64, e.Length, 8);
        Assert.Equal(30d / 64 / (1d / 32), e.TravelSpeed, 8);
        Assert.Equal(2 * 100d / 64, e.LineWidth, 8); // bán kính quét 100wc3
        Assert.Equal(-900d / 64, e.RandomOriginAlongMin, 8);
        Assert.Equal(700d / 64, e.RandomOriginAlongMax, 8);
        Assert.Equal(200d / 64, e.RandomOriginAlongStep, 8);
        Assert.Equal(new[] { -90d, 0d, 90d }, e.RandomOriginAnglesDeg);
        Assert.True(e.RandomOriginFromCaster);
        var buff = Assert.Single(e.HitBuffs);
        Assert.Equal(ControlStatus.Slow, buff.Control);
        Assert.Equal(100, buff.ControlRatePct);
        Assert.Equal(1, buff.Duration);
    }

    [Fact]
    public void Zl4UsesTwoIndependentAbsoluteRandomInboundBranchesPerWave()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0FF")!.Instant!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(50, e.Waves);
        Assert.Equal(.08, e.Delay, 8);
        Assert.Equal(.08, e.WaveInterval, 8);
        Assert.Equal(1000d / 64, e.BranchOriginDistance, 8);
        Assert.True(e.BranchDirectionReversed);
        Assert.Equal(new[] { 10d, 170d, 190d, 350d }, e.RandomBranchAngleRangesDeg);
        Assert.Equal(DamageKind.Physical, e.DamageKind);
        Assert.Equal(ControlStatus.Slow, Assert.Single(e.HitBuffs).Control);
    }

    [Fact]
    public void RandomInboundBranchesCreateTwoLaunchesPerWaveAtTheConfiguredDistance()
    {
        var effect = new SkillEffectDef
        {
            Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Physical,
            Waves = 2, Delay = .08, WaveInterval = .08, Length = 1000d / 64, TravelSpeed = 15,
            LineWidth = 100d / 64, SampleMissileDisc = true,
            RandomBranchAngleRangesDeg = new() { 10, 170, 190, 350 },
            BranchOriginDistance = 1000d / 64, BranchDirectionReversed = true
        };
        var skill = CombatTestKit.Skill("zL4-geometry", effect);
        var (world, boss, _) = CombatTestKit.Setup(skill, seed: 7);
        Assert.True(world.TryCast(boss, skill, null, 0, 0, out var result, out _));
        Assert.Equal(4, result!.ScheduledStrikes);
        Assert.Equal(4, result.Geometry!.Angles!.Count);
        Assert.All(result.Geometry.Angles, angle => Assert.True(
            angle is >= 10 and <= 170 or >= 190 and <= 350));
    }

    [Fact]
    public void ZgjUsesThreeInternalMissilesWithSymmetricTenDegreeJitter()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n02M")!.Line!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(3, e.Waves);
        Assert.Equal(.25, e.Delay, 8);
        Assert.Equal(.25, e.WaveInterval, 8);
        Assert.True(e.LockCastDirection);
        Assert.Equal(DamageKind.Internal, e.DamageKind);
        Assert.Equal(-10d, Assert.Single(e.BranchAnglesDeg));
        Assert.Equal(20, e.RandomBranchRotationMaxDeg, 8);
        Assert.Equal(900d / 64, e.Length, 8);
        Assert.Equal(30d / 64 / (1d / 32), e.TravelSpeed, 8);
        Assert.Equal(ControlStatus.Wounded, Assert.Single(e.HitBuffs).Control);
    }

    [Theory]
    [InlineData("n08B", 300, 8, 1)]
    [InlineData("n0DZ", 750, 8, .5)]
    public void ZhfHasBothJassConfusePulseRings(string id, int radiusWc3, int waves, double delay)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var effects = MobSkillCatalog.For(id)!.Instant!.Effects;
        Assert.Contains(effects, e => e.Radius == radiusWc3 / 64d && e.Waves == waves && e.Delay == delay &&
            Math.Abs(e.WaveInterval - 1) < 1e-9 && e.Shape == SkillShape.SelfCircle && e.DamageKind == DamageKind.Internal && e.HitBuffs.Count == 1 &&
            e.HitBuffs[0].Control == ControlStatus.Confuse &&
            e.HitBuffs[0].ControlRatePct == 12 && e.HitBuffs[0].Duration == 2);
    }

    [Theory]
    [InlineData("n07Q", 600, 8, 1)]
    [InlineData("n0F3", 1000, 8, .5)]
    public void Zn4HasBothJassWoundedPulseRings(string id, int radiusWc3, int waves, double delay)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var effects = MobSkillCatalog.For(id)!.Instant!.Effects;
        Assert.Contains(effects, e => e.Radius == radiusWc3 / 64d && e.Waves == waves && e.Delay == delay &&
            Math.Abs(e.WaveInterval - 1) < 1e-9 && e.Shape == SkillShape.SelfCircle && e.DamageKind == DamageKind.Internal && e.HitBuffs.Count == 1 &&
            e.HitBuffs[0].Control == ControlStatus.Wounded &&
            e.HitBuffs[0].ControlRatePct == 100 && e.HitBuffs[0].Duration == 3);
    }

    [Fact]
    public void ZhfAndZn4RenderRotatingFourArmRings()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        foreach (var id in new[] { "n08B", "n0DZ", "n07Q", "n0F3" })
        {
            var steps = MobSkillCatalog.For(id)!.Instant!.Vfx.Steps;
            Assert.Equal(2, steps.Count(s => s.Kind == "ring"));
            Assert.All(steps.Where(s => s.Kind == "ring"), s =>
            {
                Assert.Equal(2, s.Count);
                Assert.Equal(180, s.StepDeg);
                Assert.Equal(256, s.Repeat);
                Assert.Equal(1d / 32, s.Every, 8);
                Assert.Equal(5, s.RotationStepDeg);
            });
        }
    }

    [Fact]
    public void VolcanoLaunchesAtAbsoluteAnglesAndBurstsOnExpiry()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04G")!.Instant!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(90d / 64, e.LineWidth / 2);
        Assert.Equal(250d / 64, e.BurstRadius);
        var child = Assert.Single(e.OnHit);
        Assert.Equal(SkillShape.Single, child.Shape);
        Assert.Equal(2, child.Waves);
        Assert.Equal(e.StatScale / 2, child.StatScale, 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss };
        var launches = new List<double>();
        var strikes = new List<StrikeRecord>();
        world.OnMissileLaunch += l => launches.Add(l.AngleDeg);
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 800; i++) world.Tick(.01);
        Assert.Equal(Enumerable.Range(1, 18).Select(i => 570d - 30 * i), launches);
        Assert.Equal(18, strikes.Count);
        Assert.Equal(boss.X - (100 + 66 * 15) / 64d, strikes[0].X, 7);
    }

    [Fact]
    public void JumpHasFiveConcentricGroundWavesAtOriginalPosition()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04H")!.Instant!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var x = boss.X;
        var z = boss.Z;
        var rings = skill.Vfx.Steps.Where(s => s.Kind == "ring").ToArray();
        Assert.Equal(5, rings.Length);
        var hits = new List<StrikeRecord>();
        world.OnStrike += r => { if (r.EffectIndex > 0) hits.Add(r); };
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(1.49);
        Assert.Empty(hits);
        for (int i = 0; i < 5; i++)
        {
            world.Tick(i == 0 ? .01 : .5);
            Assert.Equal(i + 1, hits.Count);
            Assert.Equal(x, hits[i].X, 8);
            Assert.Equal(z, hits[i].Z, 8);
            Assert.Equal((300 + 100*i)/64d, skill.Effects[i+1].Radius);
            Assert.Equal(8 + 2*i, rings[i].Count);
            Assert.Equal((200 + 100*i)/64d, rings[i].Radius);
        }
    }

    [Fact]
    public void ThreePiercingMissilesRememberVictimsIndependently()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n05S")!.Line!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(DamageKind.Internal, e.DamageKind);
        Assert.Equal(100d/64, e.LineWidth/2);
        Assert.Equal(200d/64, e.KnockbackDistance);
        Assert.Equal(.5, e.KnockbackSeconds);
        Assert.Equal("cast", e.KnockbackDirection);
        var stun = Assert.Single(e.HitBuffs);
        Assert.Equal(ControlStatus.Stun, stun.Control);
        Assert.Equal(1, stun.Duration);
        Assert.Equal(100, stun.ControlRatePct);
        var (world,boss,targets) = CombatTestKit.Setup(skill);
        var near = targets[0];
        near.X = 1;
        var far = targets[1];
        far.X = 900d/64;
        world.EntitySource = () => new[] { boss, near, far };
        var angles = new List<double>();
        var hits = new List<HitEntry>();
        world.OnMissileLaunch += l => angles.Add(l.AngleDeg);
        world.OnStrike += r => hits.AddRange(r.Hits);
        Assert.True(world.TryMobCast(boss, skill, near));
        Assert.Equal(new[]{ -45d, 0d, 45d }, angles.OrderBy(a => a));
        Assert.Empty(hits);
        world.Tick(1d/32);
        Assert.Equal(3, hits.Count(h => h.VictimId == near.Id));
        for (int i = 1; i < 39; i++) world.Tick(1d/32);
        Assert.Equal(3, hits.Count);
        world.Tick(1d/32);
        Assert.Single(hits, h => h.VictimId == far.Id);
        Assert.Equal(0, world.PendingCount);
    }
}
