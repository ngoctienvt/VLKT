using System;
using System.Collections.Generic;
using VLKT.Core;
using Xunit;
namespace VLKT.Core.Tests;
public sealed class BossPoisonCleanseTests
{
    [Theory]
    [InlineData(1, .15)]
    [InlineData(5, .27)]
    [InlineData(10, .42)]
    public void HealAndBonusScale(int level, double pct)
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["thuy_yen_ln_08"];
        var amounts = new HashSet<double>();
        for (int seed = 0; seed < 100; seed++)
        {
            var (world, hero, _) = CombatTestKit.Setup(skill, level, seed);
            hero.CurrentHp = 100;
            Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out _));
            world.Tick(2);
            amounts.Add(Math.Round((hero.CurrentHp - 100) / hero.GetEffectiveStats().MaxHp, 4));
        }
        Assert.Equal(2, amounts.Count);
        Assert.Contains(pct, amounts);
        Assert.Contains(Math.Round(pct + .1, 4), amounts);
    }

    [Theory]
    [InlineData("n08G", false, 20)]
    // Hoàn Thần Thuật gồng 1.2 s rồi mới giải độc (JASS zE3/oEiy → zEZ cuối kênh): bước 1 s nên giải ở t=4.
    [InlineData("n0BI", true, 8)]
    [InlineData("n0DS", false, 20)]
    public void IndependentPoisonTimers(string id, bool cleanse, int expected)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var poison = MobSkillCatalog.For(id)!.Point!;
        var heal = db.Skills["thuy_yen_ln_08"];
        var hero = CombatTestKit.Caster(); hero.SkillLevels[heal.Id] = 1;
        var boss = CombatTestKit.Dummy("boss", 4, 0);
        var world = new CombatWorld(db.Skills, new Random(7)) { EntitySource = () => new[] { hero, boss } };
        int hits = 0;
        world.OnStrike += s => hits += s.Hits.Count;
        Assert.True(world.TryMobCast(boss, poison, hero));
        world.Tick(1); world.Tick(1);
        Assert.Equal(3, hits);
        if (cleanse)
        {
            hero.X = 30;
            Assert.True(world.TryCast(hero, heal, null, 30, 0, out _, out _));
        }
        for (int i = 0; i < 7; i++) world.Tick(1);
        Assert.Equal(expected, hits);
    }
}
