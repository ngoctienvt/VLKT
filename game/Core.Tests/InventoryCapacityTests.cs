using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace VLKT.Core.Tests;

public class InventoryCapacityTests
{
    internal static void Fill(Inventory inv, int count = 400)
    {
        while (inv.Bag.Count < count) Assert.True(inv.AddItem("mat_da_su_tinh", stackable: false));
        inv.MaxBagSlots = inv.Bag.Count;
    }

    [Fact]
    public void InvalidStacksCannotOverflowOrConsumeCapacity()
    {
        var inv = new Inventory();
        Assert.True(inv.AddItem("stack", int.MaxValue));
        Fill(inv);
        Assert.False(inv.AddItem("stack"));
        Assert.False(inv.AddItem("invalid", 0));
        Assert.Equal(int.MaxValue, inv.CountOf("stack"));
        Assert.Equal(400, inv.MaxBagSlots);
    }

    [Fact]
    public void AddSplitAndDeliverGrowByOneRow()
    {
        var inv = new Inventory();
        Assert.Equal(400, inv.MaxBagSlots);
        Fill(inv);
        Assert.True(inv.HasFreeSlot());
        Assert.True(inv.AddItem("new", 2));
        Assert.Equal(408, inv.MaxBagSlots);
        Fill(inv, 408);
        Assert.True(inv.TrySplitStack(inv.Bag[400].InstanceId, 1, out _));
        Assert.Equal(416, inv.MaxBagSlots);
        Fill(inv, 416);
        inv.PendingStageRewards["reward"] = 5;
        inv.DeliverStageRewards();
        Assert.Equal(424, inv.MaxBagSlots);
        Assert.Equal(5, inv.CountOf("reward"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void SwapAndUnequipPreserveInstances(int quantity)
    {
        var inv = new Inventory();
        var old = new ItemInstance { ItemId = "old", EnhanceLevel = 7 };
        inv.Equipped[EquipSlot.Weapon] = old;
        inv.AddItem("new", quantity);
        Fill(inv);
        var defs = new Dictionary<string, ItemDefinition> { ["new"] = new() { Slot = EquipSlot.Weapon, ReqLevel = 0 } };
        Assert.True(inv.TryEquip(inv.Bag[0].InstanceId, new CombatEntity(), defs, out _));
        Assert.Same(old, inv.Bag.Last());
        Assert.Equal(quantity == 1 ? 400 : 408, inv.MaxBagSlots);
        Fill(inv, inv.MaxBagSlots);
        var worn = inv.Equipped[EquipSlot.Weapon];
        Assert.True(inv.TryUnequip(EquipSlot.Weapon, out var returned));
        Assert.Same(worn, returned);
        Assert.Same(worn, inv.Bag.Last());
        Assert.Equal(quantity == 1 ? 408 : 416, inv.MaxBagSlots);
    }

    [Theory]
    [InlineData(2, 400)]
    [InlineData(450, 456)]
    public void OldSaveKeepsBagOrder(int count, int expected)
    {
        var data = new CharacterSaveData { SaveVersion = 1 };
        Fill(data.Inventory, count);
        data.Inventory.MaxBagSlots = 48;
        var loaded = SaveSystem.DeserializeAndMigrate(JsonSerializer.Serialize(data));
        Assert.Equal(2, loaded.SaveVersion);
        Assert.Equal(expected, loaded.Inventory.MaxBagSlots);
        Assert.Equal(data.Inventory.Bag.Select(x => x.InstanceId), loaded.Inventory.Bag.Select(x => x.InstanceId));
    }

    [Fact]
    public void MoveUsesLiveIdsRejectsOtherGroupsAndAppendsAfterLastMember()
    {
        var defs = new Dictionary<string, ItemDefinition> {
            ["a"] = new() { Slot = EquipSlot.Weapon }, ["b"] = new() { Slot = EquipSlot.Helm },
            ["c"] = new() { IsConsumable = true }, ["d"] = new() { IsGem = true }
        };
        var inv = new Inventory();
        foreach (string id in new[] { "a", "c", "b", "d", "other" })
            inv.Bag.Add(new() { InstanceId = id, ItemId = id });
        Assert.False(inv.TryMoveInSection("a", "c", false, defs, out _));
        Assert.False(inv.TryMoveInSection("a", "missing", true, defs, out _));
        Assert.True(inv.TryMoveInSection("a", "b", false, defs, out _));
        Assert.Equal("bcadother", string.Concat(inv.Bag.Select(x => x.ItemId)));
        Assert.True(inv.TryMoveInSection("b", "a", true, defs, out _));
        Assert.Equal("cabdother", string.Concat(inv.Bag.Select(x => x.ItemId)));
        inv.SortBag(defs);
        Assert.Equal("abcdother", string.Concat(inv.Bag.Select(x => x.ItemId)));
    }
}
