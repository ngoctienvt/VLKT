using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class BossAttackChainTests
{
    [Fact]
    public void SpearRollsThreePhysicalHitsAtTwelveHundredths()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0C4")?.Attack;
        Assert.NotNull(skill);
        var e = Assert.Single(skill.Effects);
        Assert.Equal(.306, e.ScaleAt(1), 8);
        Assert.True(e.ProcPerWave);
        Assert.Equal(15, Assert.Single(e.Procs).ChanceBase);
        Assert.Equal(2, e.HitBuffs.Count);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var events = new List<double>();
        world.OnStrike += s => { Assert.Single(s.Hits); events.Add(world.Time); };
        Assert.True(world.TryMobAttackProc(boss, skill, targets[0]));
        for (int i = 0; i < 3; i++) world.Tick(.12);
        Assert.Equal(new[] { .12, .24, .36 }, events);
    }

    [Fact]
    public void NovaKeepsCenterAndRollsOneThreeTickChainPerContact()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n08F")?.Attack;
        Assert.NotNull(skill);
        var e = Assert.Single(skill.Effects);
        Assert.Equal(.255, e.ScaleAt(1), 8);
        Assert.Equal(.051, Assert.Single(e.OnHit).ScaleAt(1), 8);
        var outcomes = new HashSet<int>();
        for (int seed = 0; seed < 100 && outcomes.Count < 2; seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            var v = targets[0];
            v.X = 3; v.Z = 0;
            world.EntitySource = () => new[] { boss, v };
            var times = new List<double>();
            world.OnStrike += s => { if (s.Hits.Count > 0) times.Add(world.Time); };
            Assert.True(world.TryMobAttackProc(boss, skill, v));
            v.Z = 250d / 64;
            world.Tick(.5);
            v.Z += .01;
            for (int i = 0; i < 6; i++) world.Tick(.5);
            Assert.Equal(times.Count == 1 ? new[] { .5 } : new[] { .5, 1.5, 2.5, 3.5 }, times);
            outcomes.Add(times.Count);
            Assert.Equal(0, world.PendingCount);
        }
        Assert.Equal(2, outcomes.Count);
    }
}
