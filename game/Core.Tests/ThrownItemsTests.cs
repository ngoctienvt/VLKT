using System.Linq;
using Xunit;

namespace VLKT.Core.Tests;

public class ThrownItemsTests
{
    [Fact]
    public void Part_of_a_stack_moves_to_the_teammate()
    {
        Inventory giver = new(), taker = new();
        giver.AddItem("mat", 10);
        taker.AddItem("mat", 2);
        var thrown = ThrownItems.TakeFromBag(giver, giver.Bag[0].InstanceId, 3)!;
        Assert.Equal((7, 3), (giver.CountOf("mat"), thrown.Quantity));
        Assert.True(ThrownItems.PutInBag(taker, thrown, true));
        Assert.Equal(5, Assert.Single(taker.Bag).Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(99)]
    public void Whole_stack_leaves_the_bag(int qty)
    {
        var inv = new Inventory();
        inv.AddItem("mat", 4);
        Assert.Equal(4, ThrownItems.TakeFromBag(inv, inv.Bag[0].InstanceId, qty)!.Quantity);
        Assert.Empty(inv.Bag);
    }

    [Fact]
    public void Enhanced_and_socketed_gear_keeps_its_upgrades()
    {
        Inventory giver = new(), taker = new();
        giver.Bag.Add(new ItemInstance { ItemId = "sword", EnhanceLevel = 7, SocketedGems = { "gem" } });
        taker.AddItem("sword", 1, false);
        var thrown = ThrownItems.TakeFromBag(giver, giver.Bag[0].InstanceId, 1)!;
        Assert.True(ThrownItems.PutInBag(taker, thrown, false));
        Assert.Equal(2, taker.Bag.Count);
        var got = taker.Bag.Last();
        Assert.Equal((7, "gem"), (got.EnhanceLevel, Assert.Single(got.SocketedGems)));
    }

    [Fact]
    public void Unknown_item_or_negative_amount_changes_nothing()
    {
        var inv = new Inventory();
        inv.AddItem("mat", 4);
        Assert.Null(ThrownItems.TakeFromBag(inv, "missing", 1));
        Assert.Null(ThrownItems.TakeFromBag(inv, inv.Bag[0].InstanceId, -1));
        Assert.Equal(4, inv.CountOf("mat"));
    }

    [Fact]
    public void Overflowing_stack_is_refused()
    {
        var inv = new Inventory();
        inv.AddItem("mat", int.MaxValue);
        Assert.False(ThrownItems.PutInBag(inv, new ItemInstance { ItemId = "mat" }, true));
    }
}
