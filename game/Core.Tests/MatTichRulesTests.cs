using Xunit;
using VLKT.Core;

namespace VLKT.Core.Tests;

public sealed class MatTichRulesTests
{
    private const string Scroll = "map_item_241";

    private static (ProgressionState p, Inventory inv) Ready()
    {
        var inv = new Inventory { Gold = 500 };
        inv.AddItem(Scroll, 2);
        return (new ProgressionState { MatTichTier = 1, MatTichLevel = 100, ChuyenSinh = 3, SuMonPoints = 60000 }, inv);
    }

    [Fact]
    public void Grant_gives_level_one_manual_once()
    {
        var p = new ProgressionState();
        Assert.True(MatTichRules.Grant(p));
        Assert.Equal((1, 1, 30L), (p.MatTichTier, p.MatTichLevel, CombatPowerCalculator.ManualPower(p)));
        p.MatTichLevel = 40;
        Assert.False(MatTichRules.Grant(p));
        Assert.Equal((1, 40, 1200L), (p.MatTichTier, p.MatTichLevel, CombatPowerCalculator.ManualPower(p)));
    }

    [Fact]
    public void Old_save_with_claimed_milestone_gets_the_manual_when_loaded()
    {
        var save = new CharacterSaveData();
        save.Progression.Repeatable.HasMatTich = true;
        var loaded = SaveSystem.DeserializeAndMigrate(SaveSystem.Serialize(save));
        Assert.Equal((1, 1), (loaded.Progression.MatTichTier, loaded.Progression.MatTichLevel));
        Assert.Equal(0, SaveSystem.DeserializeAndMigrate(SaveSystem.Serialize(new CharacterSaveData())).Progression.MatTichTier);
    }

    [Fact]
    public void Breakthrough_costs_500_gold_and_one_scroll_but_keeps_sect_points()
    {
        var (p, inv) = Ready();
        Assert.True(MatTichRules.Breakthrough(p, inv, Scroll, out _));
        Assert.Equal((2, 1, 3030L), (p.MatTichTier, p.MatTichLevel, CombatPowerCalculator.ManualPower(p)));
        Assert.Equal(0, inv.Gold);
        Assert.Equal(1, inv.CountOf(Scroll));
        Assert.Equal(60000, p.SuMonPoints);
        Assert.False(MatTichRules.Breakthrough(p, inv, Scroll, out _));
    }

    [Theory]
    [InlineData("level")]
    [InlineData("rebirth")]
    [InlineData("gold")]
    [InlineData("points")]
    [InlineData("scroll")]
    public void Breakthrough_takes_nothing_when_a_condition_is_missing(string missing)
    {
        var (p, inv) = Ready();
        if (missing == "level") p.MatTichLevel = 99;
        if (missing == "rebirth") p.ChuyenSinh = 2;
        if (missing == "gold") inv.Gold = 499;
        if (missing == "points") p.SuMonPoints = 59999;
        if (missing == "scroll") inv.TryConsume(Scroll, 2);
        var (gold, scrolls) = (inv.Gold, inv.CountOf(Scroll));
        Assert.False(MatTichRules.Breakthrough(p, inv, Scroll, out string message));
        Assert.NotEmpty(message);
        Assert.Equal((gold, scrolls, 1), (inv.Gold, inv.CountOf(Scroll), p.MatTichTier));
    }
}
