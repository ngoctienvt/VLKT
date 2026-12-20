using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossLaneTimerTests
{
    [Theory]
    [InlineData("n05X", 16, false)]
    [InlineData("n0BZ", 16, false)]
    [InlineData("n0ET", 20, false)]
    [InlineData("n07Y", 16, true)]
    [InlineData("n0BB", 16, true)]
    [InlineData("n0E3", 20, true)]
    public void AdvancingBurstsKeepEveryLane(string id, int coefficient, bool sand)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (id == "n0E3" ? kit.Point : kit.Line)!;
        var angles = sand ? new double[] { 0, 15, 30, -15, -30, -40, -40 } : new double[] { 0, 15, -15, 30, -30 };
        Assert.Equal(angles, skill.Effects.Select(e => e.WaveAngleDeg));
        Assert.Equal(angles.Length, skill.Vfx.Steps.Count(s => s.Kind == "advance"));
        foreach (var e in skill.Effects)
        {
            Assert.Equal(coefficient * .051, e.ScaleAt(1), 8);
            Assert.Equal(sand ? 4 : 1, Assert.Single(e.HitBuffs).Duration);
        }
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0]; victim.X = 10; victim.Z = 0;
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(sand ? .3 : .2);
        Assert.Equal(angles.Length, strikes.Count);
        Assert.Equal((sand ? 100 : 140) / 64.0, strikes.Max(s => s.X), 6);
        world.Tick(5);
        Assert.Equal(angles.Length * (sand ? 15 : 10), strikes.Count);
        Assert.Equal((sand ? 1500 : 1040) / 64.0, strikes.Max(s => s.X), 6);
    }

    [Theory]
    [InlineData("n072", 16)]
    [InlineData("n0E9", 30)]
    [InlineData("n0EV", 44)]
    public void WoundMissileStartsFiveInternalTicks(string id, int coefficient)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * coefficient, effect.ScaleAt(1), 8);
        Assert.Equal(3, Assert.Single(effect.HitBuffs).Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0]; victim.X = 6; victim.Z = 0;
        world.EntitySource = () => new[] { boss, victim };
        var hits = 0;
        world.OnStrike += s => hits += s.Hits.Count(h => h.VictimId == victim.Id);
        Assert.True(world.TryMobCast(boss, skill, victim));
        for (int i = 0; i < 32; i++) world.Tick(1.0 / 32);
        Assert.Equal(1, hits);
        for (int i = 0; i < 6 * 32; i++) world.Tick(1.0 / 32);
        Assert.Equal(6, hits);
    }
}
