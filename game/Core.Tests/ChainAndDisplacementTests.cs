using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

/// <summary>Đẩy lùi theo thời gian (zzy → zzk), nhảy (Ven), đạn dừng ở địch đầu tiên rồi nổ, DoT con trên từng nạn nhân.</summary>
public sealed class ChainAndDisplacementTests
{
    [Fact]
    public void ForcedMovementOwnsPositionUntilLandingResetOrDeath()
    {
        var (world, boss, units) = Setup(Skill("move"));
        var ai = new MobAiController { AttackRange = 1 };
        var target = units[0];
        var rng = new Random(7);
        world.Displace(boss, 0, 2, 1);
        world.Tick(0.5);
        ai.Update(boss, new[] { target }, 0.05, rng);
        Assert.Equal(0, boss.X);
        Assert.Equal(1, boss.Z);
        world.Tick(0.5);
        Assert.False(boss.IsDisplaced);
        ai.Update(boss, new[] { target }, 0.05, rng);
        Assert.True(boss.X > 0);
        world.Displace(boss, 0, 2, 1);
        world.ResetTransient();
        Assert.False(boss.IsDisplaced);
        Assert.False(world.IsDisplaced(boss));
        world.Displace(boss, 0, 2, 1);
        boss.CurrentHp = 0;
        world.Tick(0.1);
        Assert.False(boss.IsDisplaced);
        Assert.False(world.IsDisplaced(boss));
    }

    [Fact]
    public void KnockbackMovesVictimOverTimeAlongCastDirection()
    {
        var eff = Dmg(SkillShape.TargetCircle, 3, 0.01);
        eff.IgnoreDodge = true; eff.KnockbackDistance = 3.125; eff.KnockbackSeconds = 0.5; eff.KnockbackDirection = "cast";
        var (world, hero, dummies) = Setup(Skill("kb", eff));
        var front = dummies.Single(d => d.Id == "front");
        world.TryCast(hero, world.Catalog["kb"], front, front.X, front.Z, out _, out _);
        Assert.Equal(4, front.X, 6);
        Assert.False(front.Buffs.CanMove);
        Run(world, hero, dummies, 0.25);
        Assert.InRange(front.X, 5.3, 5.8);
        Run(world, hero, dummies, 0.5);
        Assert.Equal(4 + 3.125, front.X, 6);
    }

    [Theory]
    [InlineData(0.8999, 0)]
    [InlineData(0.9001, 3)]
    public void BossResistsNinetyPercentOfKnockbacks(double roll, double pushed)
    {
        var eff = Dmg(SkillShape.TargetCircle, 3, 0.01);
        eff.IgnoreDodge = true; eff.KnockbackDistance = 3; eff.KnockbackSeconds = 0.2;
        var (world, hero, dummies) = Setup(Skill("kb", eff));
        var front = dummies.Single(d => d.Id == "front");
        front.IsBoss = true;
        world = new CombatWorld(world.Catalog, new JassCombatCoreTests.FixedRandom(roll)) { EntitySource = () => dummies.Append(hero) };
        world.TryCast(hero, world.Catalog["kb"], front, front.X, front.Z, out _, out _);
        Run(world, hero, dummies, 0.5);
        Assert.Equal(4 + pushed, front.X, 6);
    }

    [Fact]
    public void TimedDashLandsAfterDashSeconds()
    {
        var dash = new SkillEffectDef { Kind = SkillEffectKind.Dash, DashDistance = 10, DashSeconds = 1.0 };
        var slam = Dmg(SkillShape.TargetCircle, 2, 0.01);
        slam.Delay = 1.0; slam.IgnoreDodge = true;
        var (world, hero, dummies) = Setup(Skill("leap", dash, slam));
        var hits = new List<(double t, string id)>();
        world.OnStrike += r => hits.AddRange(r.Hits.Select(h => (world.Time, h.VictimId)));
        world.TryCast(hero, world.Catalog["leap"], null, 8, 0, out _, out _);
        Assert.Equal(0, hero.X, 6);
        Run(world, hero, dummies, 0.5);
        Assert.InRange(hero.X, 3.5, 4.5);
        Run(world, hero, dummies, 0.6);
        Assert.Equal(8, hero.X, 6);
        Assert.Empty(hits.Where(h => h.id == "front_far" && h.t < 0.99));
    }

    [Fact]
    public void MissileStopsAtFirstEnemyThenExplodesAndDots()
    {
        var eff = Dmg(SkillShape.Line, scale: 0.01);
        eff.Kind = SkillEffectKind.Projectile; eff.IgnoreDodge = true;
        eff.TravelSpeed = 20; eff.Length = 20; eff.LineWidth = 1; eff.StopOnFirstHit = true;
        var boom = Dmg(SkillShape.TargetCircle, 2, 0.01); boom.IgnoreDodge = true;
        eff.OnEnd.Add(boom);
        var dot = new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.Single, StatScale = 0.01, IgnoreDodge = true, Waves = 3, WaveInterval = 1, Delay = 1 };
        eff.OnHit.Add(dot);
        var (world, hero, dummies) = Setup(Skill("st", eff));
        var byVictim = new Dictionary<string, int>();
        world.OnStrike += r => { foreach (var h in r.Hits) byVictim[h.VictimId] = byVictim.GetValueOrDefault(h.VictimId) + 1; };
        world.TryCast(hero, world.Catalog["st"], null, 20, 0, out _, out _);
        Run(world, hero, dummies, 4.0);
        Assert.Equal(1 + 1 + 3, byVictim["front"]); // đạn + nổ + 3 nhịp DoT
        Assert.False(byVictim.ContainsKey("front_far")); // đạn đã dừng ở "front"
    }

    [Fact]
    public void MissileWithoutHitExplodesAtRangeEnd()
    {
        var eff = Dmg(SkillShape.Line, scale: 0.01);
        eff.Kind = SkillEffectKind.Projectile; eff.IgnoreDodge = true;
        eff.TravelSpeed = 20; eff.Length = 12; eff.LineWidth = 1; eff.StopOnFirstHit = true;
        var boom = Dmg(SkillShape.TargetCircle, 1, 0.01); boom.IgnoreDodge = true;
        eff.OnEnd.Add(boom);
        var (world, hero, dummies) = Setup(Skill("end", eff));
        var centres = new List<double>();
        world.OnStrike += r => centres.Add(r.X);
        world.TryCast(hero, world.Catalog["end"], null, 0, 20, out _, out _); // bắn về +z: không trúng ai trên đường
        Run(world, hero, dummies, 2.0);
        Assert.Contains(centres, x => Math.Abs(x) < 1e-6);
    }
}
