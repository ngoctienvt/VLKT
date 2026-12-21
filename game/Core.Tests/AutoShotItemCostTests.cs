using Xunit;
namespace VLKT.Core.Tests;

public class AutoShotItemCostTests
{
    [Fact]
    public void LienXaAutoShotNeedsAndConsumesOneBaoTen()
    {
        var inv = new Inventory();
        var hero = new CombatEntity { IsPlayer = true, CurrentMp = 500, Inventory = inv };
        var sk = new SkillDefinition { Id = "duong_gia_ck_03" };
        hero.SkillLevels[sk.Id] = 1;
        Assert.False(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
        inv.AddItem("orig_12_bao_ten", 2);
        Assert.True(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
        HeroBasicAttackRules.PayAutoCastItem(hero, sk);
        Assert.Equal(1, inv.CountOf("orig_12_bao_ten"));
        var other = new SkillDefinition { Id = "nga_my_02" };
        hero.SkillLevels[other.Id] = 1;
        HeroBasicAttackRules.PayAutoCastItem(hero, other);
        Assert.Equal(1, inv.CountOf("orig_12_bao_ten"));
    }
}

public class DuongMonSupplyTests
{
    [Fact]
    public void EveryFifteenSecondsGivesAmKhiAndCoQuanBySlotOneLevel()
    {
        var inv = new Inventory();
        var hero = new CombatEntity { IsPlayer = true, Inventory = inv };
        double clock = 0;
        Assert.Equal(0, DuongMonSupply.Tick(hero, ref clock, 30));
        hero.SkillLevels[DuongMonSupply.SkillId] = 5;
        Assert.Equal(0, DuongMonSupply.Tick(hero, ref clock, 14.9));
        Assert.Equal(1, DuongMonSupply.Tick(hero, ref clock, 0.1));
        Assert.Equal(11, inv.CountOf(DuongMonSupply.AmKhiItem));
        Assert.Equal(3, inv.CountOf(DuongMonSupply.CoQuanItem));
        Assert.Equal((16, 6), DuongMonSupply.Grant(10));
    }
}
