using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class GoldRateTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static RepeatableQuestEnv Env(long gold = 0) => new()
    {
        Prog = new ProgressionState(), Inv = new Inventory { Gold = gold, Silver = 0 }, Hero = new CombatEntity { Level = 40 },
        Rng = new Random(1), ResolveItem = i => $"it{i}"
    };

    [Fact]
    public void EarnedSilverIsFourTimesTheBaseAndReturnsTheRealAmount()
    {
        var env = Env();
        Assert.Equal(6000, env.GiveBac(1500));
        Assert.Equal((6, 0), (env.Inv.Gold, env.Inv.Silver));
        Assert.Equal(0, env.GiveBac(-5));
        Assert.Equal(6, env.Inv.Gold);
    }

    [Fact]
    public void ReturnedMoneyIsNotMultiplied()
    {
        var env = Env();
        env.ReturnBac(1500);
        Assert.Equal((1, 500), (env.Inv.Gold, env.Inv.Silver));
    }

    [Fact]
    public void RefundingTheTuyetTheCharmGivesBackExactlyWhatWasPaid()
    {
        var env = Env(gold: 1650);
        Assert.True(EventNpcRules.ToggleTuyetThe(env).Ok);
        Assert.Equal(0, env.Inv.Gold);
        Assert.True(EventNpcRules.ToggleTuyetThe(env).Ok);
        Assert.Equal(1650, env.Inv.Gold);
    }

    [Fact]
    public void RewardTooltipsShowTheRealGoldButPricesDoNot()
    {
        Assert.Equal("[color=#add8e6]Phần thưởng:[/color]\n- 160 vàng\n- 50 Thiên Thạch", GoldRate.InText("[color=#add8e6]Phần thưởng:[/color]\n- 40 vàng\n- 50 Thiên Thạch"));
        const string price = "[color=#7fff00]Giá:[/color] [color=#ffff00]30 vàng[/color]";
        Assert.Equal(price, GoldRate.InText(price));
        Assert.Contains("- 120 vàng", Db.NpcCatalog.ShopSlots.Values.First(s => s.Title == "Gói Quà Tân Tú").TooltipBbcode);
    }
}
