using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossAdvanceChainTests
{
    [Theory]
    [InlineData("n04S", true, 16, 8, 150, 5)]
    [InlineData("n0EW", false, 20, 8, 150, 5)]
    [InlineData("n04S", false, 16, 1, 150, 5)]
    [InlineData("n04X", false, 16, 1, 250, 3)]
    [InlineData("n0B4", false, 16, 1, 250, 3)]
    [InlineData("n08B", false, 16, 1, 200, 3)]
    [InlineData("n0DZ", false, 20, 1, 200, 3)]
    [InlineData("n0B5", false, 16, 1, 250, 3)]
    public void WavesAndIndependentTimers(string id, bool instant, int fe, int lanes, int radius, int ticks)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (instant ? kit.Instant : kit.Line)!;
        int waves = radius == 200 ? 8 : 10;
        double dt = radius == 200 ? .2 : .3;
        Assert.Equal(lanes, skill.Effects.Count);
        Assert.Equal(lanes, skill.Vfx.Steps.Count(s => s.Kind == "advance"));
        if (lanes == 8) Assert.Equal(new double[] { 45, 90, 135, 180, 225, 270, 315, 0 }, skill.Effects.Select(e => e.WaveAngleDeg));
        foreach (var eff in skill.Effects)
        {
            Assert.Equal(radius / 64.0, eff.Radius);
            Assert.Equal(.051 * fe, eff.ScaleAt(1), 8);
            var child = Assert.Single(eff.OnHit);
            Assert.Equal(.051 * fe * (ticks == 5 ? .25 : 1), child.ScaleAt(1), 8);
            Assert.Equal(ticks == 5, child.CleansablePoison);
        }
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        boss.FacingDeg = 0;
        var victim = targets[0];
        victim.X = 825 / 64.0;
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(dt);
        Assert.Equal(lanes, strikes.Count);
        Assert.Equal(150 / 64.0, strikes.Max(s => s.X), 6);
        for (int i = 1; i < waves; i++) world.Tick(dt);
        Assert.Equal(150 * waves / 64.0, strikes.Max(s => s.X), 6);
        victim.X = 80;
        for (int i = 0; i < ticks; i++) world.Tick(1);
        int impacts = radius == 250 ? 4 : 2;
        var primary = strikes.Where(s => s.StrikeIndex < waves * lanes).SelectMany(s => s.Hits).ToList();
        Assert.Equal(impacts, primary.Count);
        int applied = primary.Count(h => !h.IsDodged);
        Assert.True(applied > 0);
        Assert.Equal(waves * lanes + applied * ticks, strikes.Count);
        Assert.Equal(impacts + applied * ticks, strikes.Sum(s => s.Hits.Count));
        Assert.Equal(0, world.PendingCount);
    }
}
