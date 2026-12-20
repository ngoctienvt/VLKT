using System.Collections.Generic;
using VLKT.Core;
using Xunit;
namespace VLKT.Core.Tests;
public sealed class BossHeroPullTests
{
    [Theory]
    [InlineData(31.25, true)]
    [InlineData(31.26, false)]
    public void OnlyFirstEligibleHeroIsPulledAndPulsesStayAtOrigin(double distance, bool inRange)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0E5")!.Instant!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var pet = targets[0]; pet.X = 4; pet.CurrentMp = 100;
        var hero = targets[1]; hero.IsPlayer = true; hero.X = distance;
        var other = targets[2]; other.IsPlayer = true; other.X = -15;
        world.EntitySource = () => new[] { boss, pet, hero, other };
        var records = new List<StrikeRecord>();
        world.OnStrike += records.Add;
        Assert.True(world.TryMobCast(boss, skill, hero));
        var pull = Assert.Single(Assert.Single(records).Hits);
        Assert.Equal(inRange ? hero.Id : other.Id, pull.VictimId);
        Assert.Equal(0, pull.Damage);
        world.Tick(.5);
        Assert.Equal(inRange ? 100.0 / 64 : distance, hero.X, 6);
        Assert.Equal(inRange ? -15 : -100.0 / 64, other.X, 6);
        Assert.Equal(4, pet.X);
        boss.X = 50;
        for (int i = 0; i < 8; i++)
        {
            world.Tick(i == 0 ? .5 : 1);
            Assert.Equal(i + 2, records.Count);
            Assert.Equal(0, records[^1].X);
            Assert.Equal(2, records[^1].Hits.Count);
            Assert.Contains(records[^1].Hits, hit => hit.VictimId == pet.Id);
        }
        Assert.Equal(0, pet.CurrentMp);
        Assert.Equal(0, world.PendingCount);
    }
}
