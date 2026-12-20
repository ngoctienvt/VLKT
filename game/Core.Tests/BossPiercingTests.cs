using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
namespace VLKT.Core.Tests;
public sealed class BossPiercingTests
{
    [Theory]
    [InlineData("n04M", 80, 10, 100, 160, 5)]
    [InlineData("n0B7", 80, 10, 100, 160, 5)]
    [InlineData("n07R", 50, 30, 30, 200, 4)]
    [InlineData("n0BO", 0, 20, 45, 120, 5)]
    [InlineData("n0BR", 0, 20, 45, 120, 5)]
    public void PiercingDiscHitsEachVictimOnceAndStartsTimers(string id, int start, int step, int count, int radius, int ticks)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        var effect = Assert.Single(skill.Effects);
        var flight = skill.Vfx.Steps.Single(s => s.Kind == "sweep");
        Assert.Equal(step / 2.0, flight.Speed);
        Assert.Equal(step * count / 64.0, flight.Distance);
        Assert.Equal(start / 64.0, effect.MissileStartOffset);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var first = targets[0]; first.X = (start + step) / 64.0;
        var last = targets[1]; last.X = (start + step * count + radius) / 64.0;
        var outside = targets[2]; outside.X = last.X + .01;
        world.EntitySource = () => new[] { boss, first, last, outside };
        var hits = new List<HitEntry>();
        world.OnStrike += s => hits.AddRange(s.Hits);
        double hp = first.CurrentHp;
        Assert.True(world.TryMobCast(boss, skill, first));
        Assert.Empty(hits);
        world.Tick(1.0 / 32);
        var initial = Assert.Single(hits);
        Assert.Equal(first.Id, initial.VictimId);
        Assert.False(initial.IsDodged);
        Assert.Equal((hp - initial.Damage) * (step == 20 ? .75 : 1), first.CurrentHp, 5);
        for (int i = 1; i < count - 1; i++) world.Tick(1.0 / 32);
        Assert.DoesNotContain(hits, h => h.VictimId == last.Id);
        world.Tick(1.0 / 32);
        var end = Assert.Single(hits, h => h.VictimId == last.Id);
        for (int i = 0; i <= ticks; i++) world.Tick(1);
        Assert.Equal(1 + ticks, hits.Count(h => h.VictimId == first.Id));
        Assert.Equal(end.IsDodged ? 1 : 1 + ticks, hits.Count(h => h.VictimId == last.Id));
        Assert.DoesNotContain(hits, h => h.VictimId == outside.Id);
        Assert.Equal(0, world.PendingCount);
    }
}
