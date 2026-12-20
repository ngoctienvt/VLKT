using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class FireBeamTests
{
    [Theory]
    [InlineData("n074", 16)]
    [InlineData("n0DS", 32)]
    [InlineData("n0FB", 20)]
    public void EachBeamUsesPreviousFacingAndLeavesThreeIndependentTicks(string id, int fe)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * fe, effect.ScaleAt(1), 8);
        Assert.Equal(effect.ScaleAt(1), Assert.Single(effect.OnHit).ScaleAt(1));
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var records = new List<StrikeRecord>();
        world.OnStrike += records.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        boss.FacingDeg = 90;
        world.Tick(.3);
        Assert.Empty(records);
        var hp = victim.CurrentHp;
        world.Tick(.1);
        var first = Assert.Single(records);
        Assert.Equal(300d / 64, first.X, 8);
        Assert.Equal((hp - Assert.Single(first.Hits).Damage) * .9, victim.CurrentHp, 6);
        boss.X = 20;
        boss.FacingDeg = 180;
        world.Tick(.1);
        world.Tick(.1);
        world.Tick(.1);
        Assert.Equal(2, records.Count);
        Assert.Equal(20, records[1].X, 8);
        Assert.Equal(-300d / 64, records[1].Z, 8);
        victim.X = 60;
        for (int i = 0; i < 12; i++) world.Tick(.1);
        Assert.Contains(records, r => Math.Abs(r.X - (20 - 300d / 64)) < 1e-8);
        Assert.Equal(4, records.Sum(r => r.Hits.Count));
        Assert.Equal(0, world.PendingCount);
    }
}
