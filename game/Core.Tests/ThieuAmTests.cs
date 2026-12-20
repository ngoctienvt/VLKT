using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class ThieuAmTests
{
    [Fact]
    public void BrushUsesForwardCenterAndTenTimerSteps()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["vo_dang_tg_09"];
        var (world, hero, targets) = CombatTestKit.Setup(skill);
        var edge = targets[0];
        edge.X = 300d / 64;
        var outside = targets[1];
        outside.X = edge.X + .001;
        world.EntitySource = () => new[] { hero, edge, outside };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryCast(hero, skill, null, 7, 0, out _, out var error), error);
        hero.X = 30;
        world.Tick(9d / 32);
        Assert.Empty(strikes);
        world.Tick(1d / 32);
        var strike = Assert.Single(strikes);
        Assert.Equal(150d / 64, strike.X, 8);
        Assert.Equal(edge.Id, Assert.Single(strike.Hits).VictimId);
        Assert.Contains(skill.Vfx.Steps, s => s.MatchesWave(strike.EffectIndex, strike.Wave));
    }

    [Fact]
    public void ArmorCompensationStopsAtTriple()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["vo_dang_tg_09"];
        double Damage(double armor)
        {
            var (world, hero, targets) = CombatTestKit.Setup(skill);
            var victim = targets[0];
            victim.BaseStats.NgoaiPhong = armor;
            world.EntitySource = () => new[] { hero, victim };
            var strikes = new List<StrikeRecord>();
            world.OnStrike += strikes.Add;
            Assert.True(world.TryCast(hero, skill, null, 7, 0, out _, out var error), error);
            world.Tick(10d / 32);
            return Assert.Single(Assert.Single(strikes).Hits).Damage;
        }
        double baseline = Damage(0);
        Assert.True(baseline > 0);
        Assert.Equal(baseline, Damage(200), 2);
        Assert.Equal(baseline * .75, Damage(300), 2);
    }

    [Fact]
    public void BossStunsThenDetonatesAtEachOriginalPosition()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n030")!.Instant;
        Assert.NotNull(skill);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var a = targets[0];
        var b = targets[1];
        var c = targets[2];
        a.X = 1000d / 64;
        b.X = a.X - 1;
        c.X = a.X + .001;
        world.EntitySource = () => new[] { boss, a, b, c };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, a));
        Assert.Contains(a.Buffs.ActiveBuffs, x => x.Def.Control == ControlStatus.Stun);
        Assert.Contains(b.Buffs.ActiveBuffs, x => x.Def.Control == ControlStatus.Stun);
        Assert.Empty(c.Buffs.ActiveBuffs);
        a.X = 40;
        world.Tick(9d / 32);
        Assert.Empty(strikes);
        world.Tick(1d / 32);
        Assert.Equal(2, strikes.Count);
        Assert.Equal(new[] { b.X, 1000d / 64 }, strikes.Select(x => x.X).Order());
        Assert.All(strikes, s => Assert.Equal(new[] { b.Id, c.Id }.Order(), s.Hits.Select(h => h.VictimId).Order()));
        Assert.Contains(c.Buffs.ActiveBuffs, x => x.Def.Control == ControlStatus.Root);
        Assert.Equal(0, world.PendingCount);
    }
}
