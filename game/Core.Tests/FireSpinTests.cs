using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class FireSpinTests
{
    [Theory]
    [InlineData("n0F2")]
    [InlineData("n0FH")]
    public void SpinStaysAtLaunchAndOnlyLastPulseCanPush(string id)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Instant!;
        foreach (var variant in new[] { skill, db.Skills["minh_giao_07"] })
            Assert.Contains(variant.Vfx.Steps, s => s.Kind == "hit" && s.Model == "MGD_target1.mdl" && s.Anchor == "chest");
        var e = Assert.Single(skill.Effects);
        Assert.Equal(.051 * 20, e.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Physical, e.DamageKind);
        Assert.Equal(80, e.KnockbackChancePct);
        Assert.True(e.KnockbackFinalWaveOnly);
        Assert.Equal(200d / 64, e.KnockbackDistance);
        var proc = Assert.Single(e.Procs);
        Assert.True(proc.KnockbackGuaranteed);
        Assert.Equal(7, proc.Chance(1));
        Assert.Equal(2, proc.DamageMultiplier);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 279d / 64;
        var outside = CombatTestKit.Dummy("outside", 281d / 64, 0);
        world.EntitySource = () => new[] { boss, victim, outside };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        boss.X = 12;
        for (int i = 0; i < 5; i++)
        {
            world.Tick(3d / 32);
            Assert.Equal(i, strikes.Count);
            world.Tick(1d / 32);
            Assert.Equal(i + 1, strikes.Count);
            Assert.Equal(victim.Id, Assert.Single(strikes[i].Hits).VictimId);
        }
        Assert.Equal(0, world.PendingCount);
    }
}
