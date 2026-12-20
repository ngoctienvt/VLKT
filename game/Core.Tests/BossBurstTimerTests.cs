using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossBurstTimerTests
{
    [Theory]
    [InlineData("n0B3", false, 8, 4, .5)]
    [InlineData("n0B3", true, 1, 4, 1)]
    [InlineData("n0B5", false, 5, 10, 1)]
    [InlineData("n0EU", false, 3, 0, 0)]
    public void BurstKeepsVictimAndDamageOrder(string id, bool point, int seconds, int ticks, double fraction)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (point ? kit.Point : kit.Instant)!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(seconds, Assert.Single(eff.HitBuffs).Duration);
        Assert.Equal((id == "n0EU" ? 30 : 16) * .051, eff.ScaleAt(1), 8);
        if (ticks > 0) Assert.Equal(eff.ScaleAt(1) * fraction, Assert.Single(eff.OnHit).ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.IsStaticDummy = false;
        var outside = targets[1];
        outside.X = point ? 8 : id == "n0EU" ? 19 : 13;
        world.EntitySource = () => new[] { boss, victim, outside };
        var hits = new List<HitEntry>();
        world.OnStrike += r => hits.AddRange(r.Hits);
        double hp = victim.CurrentHp;
        Assert.True(world.TryMobCast(boss, skill, victim));
        var first = Assert.Single(hits);
        Assert.Equal(victim.Id, first.VictimId);
        Assert.True(first.Damage > 0);
        Assert.Equal((hp - first.Damage) * (id == "n0B5" ? .7 : 1), victim.CurrentHp, 5);
        if (ticks > 0) victim.X = 50;
        world.Tick(.5);
        if (id == "n0EU") Assert.Equal(50.0 / 64, victim.X, 5);
        Assert.Single(hits);
        for (int i = 0; i <= ticks; i++)
        {
            world.Tick(i == 0 ? .5 : 1);
            Assert.Equal(1 + System.Math.Min(i + 1, ticks), hits.Count);
        }
        Assert.All(hits, hit => Assert.Equal(victim.Id, hit.VictimId));
    }
}
