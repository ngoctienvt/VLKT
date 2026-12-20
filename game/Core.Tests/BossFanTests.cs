using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
namespace VLKT.Core.Tests;
public sealed class BossFanTests
{
    [Theory]
    [InlineData("n04E", 20, 12, 0, 10, 100, 100)]
    [InlineData("n0BI", 20, 12, 0, 10, 100, 100)]
    [InlineData("n04M", 16, 12, 80, 20, 50, 120)]
    [InlineData("n075", 16, 5, 50, 30, 30, 100)]
    [InlineData("n0BE", 16, 7, 0, 25, 40, 150)]
    [InlineData("n0BQ", 16, 9, 0, 25, 50, 150)]
    [InlineData("n0C4", 16, 7, 0, 30, 20, 150)]
    public void FanKeepsPiercingThroughFinalSample(string id, int fe, int count, int offset, int step, int ticks, int radius)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (count == 12 ? kit.Instant : kit.Line)!;
        var e = Assert.Single(skill.Effects);
        var sweep = skill.Vfx.Steps.Single(s => s.Kind == "sweep");
        Assert.Equal(e.BranchAnglesDeg, sweep.Angles);
        Assert.Equal(id != "n04M", sweep.AnglesRelative);
        Assert.Equal(count, e.BranchAnglesDeg.Distinct().Count());
        Assert.Equal(.051 * fe, e.ScaleAt(1), 8);
        Assert.Equal(step * ticks / 64.0, sweep.Distance);
        Assert.Equal(step / 2.0, sweep.Speed);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        boss.FacingDeg = id == "n04M" ? 15 : 0;
        var edge = targets[0]; edge.X = (offset + step * ticks + radius) / 64.0;
        var outside = targets[1]; outside.X = edge.X + .01;
        var mid = targets[2]; mid.X = (offset + step * ticks * .95) / 64.0;
        world.EntitySource = () => new[] { boss, edge, outside, mid };
        var hits = new List<HitEntry>();
        world.OnStrike += s => hits.AddRange(s.Hits);
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 1; i < ticks; i++) world.Tick(1.0 / 32);
        Assert.DoesNotContain(hits, h => h.VictimId == edge.Id);
        world.Tick(1.0 / 32);
        Assert.Single(hits, h => h.VictimId == edge.Id);
        // At x=570 wc3 the adjacent lanes at ±15° both pass within r150 (sample 540).
        Assert.Equal(id == "n0C4" ? 3 : 1, hits.Count(h => h.VictimId == mid.Id));
        Assert.DoesNotContain(hits, h => h.VictimId == outside.Id);
        Assert.Equal(0, world.PendingCount);
    }
}
