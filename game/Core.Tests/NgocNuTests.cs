using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class NgocNuTests
{
    [Theory]
    [InlineData("hero")]
    [InlineData("n05S")]
    [InlineData("n0C9")]
    [InlineData("n0EZ")]
    public void MissileBurstsOnFirstVictimNotMissileHead(string id)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        bool hero = id == "hero";
        var skill = hero ? db.Skills["nga_my_02"] : MobSkillCatalog.For(id)?.Attack;
        Assert.NotNull(skill);
        var effect = skill.Effects[0];
        Assert.Equal(hero ? 5 : .255, effect.ScaleAt(1), 8);
        if (!hero) Assert.Empty(effect.Procs);
        Assert.Equal(140d / 64, effect.BurstRadius);
        Assert.Equal(7d / 32, skill.Vfx.Steps.Single(s => s.Kind == "sweep").At);
        var (world, caster, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 2; victim.Z = 0;
        targets[1].X = 2; targets[1].Z = 140d / 64;
        targets[2].X = 2; targets[2].Z = -141d / 64;
        world.EntitySource = () => new[] { caster, victim, targets[1], targets[2] };
        var seen = new List<double>();
        world.OnStrike += s => {
            seen.Add(world.Time);
            Assert.Equal(2, s.X);
            Assert.Equal(0, s.Z);
            Assert.Equal(new[] { victim.Id, targets[1].Id }, s.Hits.Select(h => h.VictimId));
        };
        Assert.True(hero ? world.TryHeroAttackProc(caster, skill, victim) : world.TryMobAttackProc(caster, skill, victim));
        Assert.Contains(caster.Buffs.ActiveBuffs, b => b.Def.Id == "buff_nmk_ngoc_nu_as");
        for (int i = 0; i < 15; i++) world.Tick(1d / 32);
        Assert.Equal(new[] { 8d / 32, 15d / 32 }, seen);
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void EmptyFlightExpiresWithoutBurst()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["nga_my_02"];
        var (world, caster, targets) = CombatTestKit.Setup(skill);
        targets[0].X = 15.5; targets[0].Z = 0;
        world.EntitySource = () => new[] { caster, targets[0] };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryHeroAttackProc(caster, skill, targets[0]));
        for (int i = 0; i < 35; i++) world.Tick(1d / 32);
        Assert.Equal(1, world.PendingCount);
        world.Tick(1d / 32);
        Assert.Empty(strikes);
        Assert.Equal(0, world.PendingCount);
    }
}
