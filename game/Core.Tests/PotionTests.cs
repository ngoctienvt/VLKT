using Xunit;
namespace VLKT.Core.Tests;

public class PotionTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content")));
    private readonly CombatEntity player = new() {CurrentHp=1,CurrentMp=0,
        BaseStats=new CombatStats {MaxHp=100000,MaxMp=100000}};
    private readonly Inventory bag = new();
    private string Drink(string id)
    {
        var stack = bag.Bag.First(x => x.ItemId == id);
        return player.Potions.Use(player,bag,stack,Db.Items[id].Potion!);
    }
    [Fact]
    public void HpAndMpTickSeparatelyAndDoNotStackAcrossRanks()
    {
        player.Level=50;
        bag.AddItem("pot_hp_1"); bag.AddItem("pot_mp_1"); bag.AddItem("pot_hp_2");
        Drink("pot_hp_1"); Drink("pot_mp_1");
        player.Tick(.75);
        Assert.Equal(1,player.CurrentHp);
        player.Tick(.25);
        Assert.Equal(1501,player.CurrentHp);
        Assert.Equal(300,player.CurrentMp);
        player.Tick(13.9);
        Assert.Equal(15001,player.CurrentHp);
        Assert.Equal(3000,player.CurrentMp);
        Assert.Contains("giãn cách",Drink("pot_hp_2"));
        player.Tick(.1);
        Drink("pot_hp_2");
        Assert.Empty(bag.Bag);
    }
    [Fact]
    public void PickerTakesStrongestUsablePotionOfTheRequestedKind()
    {
        string? Pick(bool hp) => PotionSlotRules.Pick(player, bag, Db.Items, hp, "")?.Id;
        Assert.Null(Pick(true));
        bag.AddItem("pot_hp_1"); bag.AddItem("pot_hp_3"); bag.AddItem("pot_hp_2"); bag.AddItem("pot_mp_1"); bag.AddItem("pot_mp_2");
        player.Level=49;
        Assert.Equal("pot_hp_1",Pick(true));
        Assert.Equal("pot_mp_1",Pick(false));
        player.Level=100;
        Assert.Equal("pot_hp_2",Pick(true));
        Assert.Equal("pot_mp_2",Pick(false));
        player.ChuyenSinh=1;
        Assert.Equal("pot_hp_3",Pick(true));
        Drink("pot_hp_3");
        Assert.Equal("pot_hp_2",Pick(true));
    }
    [Fact]
    public void RebirthKeepsTheReachedLevelForPotions()
    {
        bag.AddItem("pot_hp_2"); bag.AddItem("pot_hp_3"); bag.AddItem("pot_hp_4"); bag.AddItem("pot_mp_2"); bag.AddItem("pot_mp_3");
        player.Level=40;
        Assert.Null(PotionSlotRules.Pick(player,bag,Db.Items,true,""));
        player.Level=100;
        Assert.True(new ProgressionState().TryChuyenSinh(player,ChuyenSinhPath.Long,out _));
        Assert.Equal(40,player.Level);
        Assert.Equal("pot_hp_3",PotionSlotRules.Pick(player,bag,Db.Items,true,"")?.Id);
        Assert.Equal("pot_mp_3",PotionSlotRules.Pick(player,bag,Db.Items,false,"")?.Id);
        Assert.Contains("Cấp độ",Drink("pot_hp_4"));
        Drink("pot_hp_3"); Drink("pot_mp_3");
        player.Tick(1);
        Assert.Equal(5001,player.CurrentHp);
        Assert.Equal(1200,player.CurrentMp);
    }
    [Fact]
    public void HighestRankRequiresRebirthAndDeathStopsTicks()
    {
        Assert.Equal(20,Db.Items.Values.Count(x=>x.Potion != null));
        bag.AddItem("map_item_274");
        player.Level=100; player.ChuyenSinh=7;
        Assert.Contains("Cấp độ",Drink("map_item_274"));
        player.Level=99; player.ChuyenSinh=8;
        Drink("map_item_274");
        player.Tick(1);
        Assert.Equal(28001,player.CurrentHp);
        player.CurrentHp=0; player.Tick(1);
        Assert.Equal(0,player.CurrentHp);
        player.CurrentHp=1; player.Tick(8);
        Assert.Equal(1,player.CurrentHp);
    }
}
