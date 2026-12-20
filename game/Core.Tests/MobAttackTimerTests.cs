using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class MobAttackTimerTests
{
    [Theory]
    [InlineData("n02M")]
    [InlineData("n0AY")]
    [InlineData("hero")]
    public void StaffKeepsOriginalTargetPointAndRollsEachPulse(string id)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = id == "hero" ? db.Skills["cai_bang_03"] : MobSkillCatalog.For(id)?.Attack;
        Assert.NotNull(skill);
        var e = Assert.Single(skill.Effects);
        Assert.True(e.ProcPerWave);
        Assert.Equal(id == "hero" ? 2.4 : .255, e.ScaleAt(1), 8);
        Assert.Equal(7, Assert.Single(e.Procs).ChanceBase);
        Assert.Equal("hit", Assert.Single(skill.Vfx.Steps).Kind);
        var (world, caster, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 2; victim.Z = 0;
        targets[1].X = 2; targets[1].Z = 150d / 64;
        targets[2].X = 2; targets[2].Z = -151d / 64;
        world.EntitySource = () => new[] { caster, victim, targets[1], targets[2] };
        var ticks = new List<int>();
        world.OnStrike += s => {
            Assert.Equal(targets[1].Id, Assert.Single(s.Hits).VictimId);
            ticks.Add((int)(world.Time * 32));
        };
        Assert.True(id == "hero" ? world.TryHeroAttackProc(caster, skill, victim) : world.TryMobAttackProc(caster, skill, victim));
        victim.X = 20;
        for (int i = 0; i < 18; i++) world.Tick(1d / 32);
        Assert.Equal(new[] { 6, 12, 18 }, ticks);
    }

    [Theory]
    [InlineData("n0DW")]
    [InlineData("n0E6")]
    public void FourHitsFollowVictimAndStopOnDeath(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)?.Attack;
        Assert.NotNull(skill);
        Assert.Equal(.255, Assert.Single(skill.Effects).ScaleAt(1), 8);
        foreach (bool dies in new[] { false, true })
        {
            var (world, caster, targets) = CombatTestKit.Setup(skill);
            var victim = targets[0];
            var hits = new List<StrikeRecord>();
            world.OnStrike += hits.Add;
            Assert.True(world.TryMobAttackProc(caster, skill, victim));
            Assert.Empty(hits);
            for (int i = 1; i <= 4; i++)
            {
                victim.X = i * 5;
                if (dies && i == 3) victim.CurrentHp = 0;
                world.Tick(.2);
                Assert.Equal(dies ? Math.Min(i, 2) : i, hits.Count);
                if (!dies || i < 3) Assert.Equal(victim.Id, Assert.Single(hits.Last().Hits).VictimId);
            }
            Assert.Equal(0, world.PendingCount);
        }
    }
}
