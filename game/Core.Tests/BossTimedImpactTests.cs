using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossTimedImpactTests
{
    [Theory]
    [InlineData("n07R", 16, .5, 8, 1000)]
    [InlineData("n0F0", 20, .5, 8, 1000)]
    [InlineData("n08D", 16, 1, 3, 400)]
    [InlineData("n0DG", 16, 1, 3, 400)]
    [InlineData("n054", 16, .5, 5, 220)]
    public void TimedImpactKeepsVictimAfterLeavingArea(string id, int coefficient, double delay, int ticks, int radius)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (ticks == 8 ? kit.Instant : kit.Point)!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(radius / 64.0, eff.Radius);
        Assert.Equal(.051 * coefficient, eff.ScaleAt(1), 8);
        Assert.Equal(eff.ScaleAt(1), Assert.Single(eff.OnHit).ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.CurrentMp = 100;
        world.EntitySource = () => new[] { boss, victim };
        var hits = new List<HitEntry>();
        world.OnStrike += s => hits.AddRange(s.Hits);
        Assert.True(world.TryMobCast(boss, skill, victim));
        boss.X = 60;
        world.Tick(delay - .01);
        Assert.Empty(hits);
        world.Tick(.01);
        Assert.Single(hits);
        if (id == "n054") Assert.Equal(50, victim.CurrentMp);
        victim.X = -60;
        for (int i = 1; i <= ticks; i++)
        {
            world.Tick(1);
            Assert.Equal(i + 1, hits.Count);
        }
        Assert.Equal(0, world.PendingCount);
        Assert.All(hits, h => Assert.Equal(victim.Id, h.VictimId));
    }

    [Fact]
    public void BlackHoleStaysAtCastOriginAndDrainsAfterEachStrike()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n075")!.Instant!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.IsStaticDummy = false; // Kiểm cả né và trúng trên mục tiêu chiến đấu.
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        boss.X = 50;
        int dodged = 0;
        for (int i = 0; i < 8; i++)
        {
            double hp = victim.CurrentHp;
            world.Tick(1);
            Assert.Equal(i + 1, strikes.Count);
            var hit = Assert.Single(strikes[i].Hits);
            // oRkcz: SetUnitState(LIFE ×.95) đứng ngoài VrK nên né vẫn mất 5%.
            if (hit.IsDodged) { dodged++; Assert.Equal(hp * .95, victim.CurrentHp, 5); }
            else Assert.Equal((hp - hit.Damage) * .95, victim.CurrentHp, 5);
        }
        Assert.InRange(dodged, 1, 7);
        Assert.Equal(0, world.PendingCount);
    }
    [Theory]
    [InlineData("n039", 5, 1.0)]
    [InlineData("n073", 10, 1.0 / 3)]
    [InlineData("n07N", 20, 1.0)]
    [InlineData("n082", 5, .5)]
    public void BurstAndFollowUpKeepSeparateDamageScales(string id, int ticks, double fraction)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (id == "n039" ? kit.Point : kit.Instant)!;
        var eff = Assert.Single(skill.Effects);
        var child = Assert.Single(eff.OnHit);
        Assert.Equal(.051 * 16 * fraction, child.ScaleAt(1), 8);
        Assert.Equal(id is "n073" or "n082", child.CleansablePoison);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var hits = new List<HitEntry>();
        world.OnStrike += s => hits.AddRange(s.Hits);
        Assert.True(world.TryMobCast(boss, skill, victim));
        Assert.Equal(id == "n039", Assert.Single(hits).Damage == 0);
        world.Tick(.99);
        Assert.Single(hits);
        world.Tick(.01);
        Assert.Equal(2, hits.Count);
        if (id == "n07N") Assert.Equal(4 + 600.0 / 64, victim.X, 6);
        victim.X = 60;
        for (int i = 2; i <= ticks; i++)
        {
            world.Tick(1);
            Assert.Equal(i + 1, hits.Count);
        }
        Assert.Equal(0, world.PendingCount);
    }
}
