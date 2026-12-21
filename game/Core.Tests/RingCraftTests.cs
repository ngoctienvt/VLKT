using Xunit;
namespace VLKT.Core.Tests;

public class RingCraftTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content")));

    [Fact]
    public void SameNameRingsKeepSeparateStatsAndOldSaveIds()
    {
        var ids = new[] {99,100,101,460,461,462,463,464,465}.Select(i => Db.NpcCatalog.GetShopSlot(i)!.OutputItemId).ToArray();
        Assert.Equal(9,ids.Distinct().Count());
        Assert.Equal("orig_99_che_tao_dong_phuong_long_chau",ids[0]);
        Assert.Equal("orig_460_thien_dia_gioi",ids[3]);
        Assert.Equal("orig_463_nhat_nguyet_gioi",ids[6]);
        Assert.All(ids,id=>Assert.Equal(EquipSlot.Ring1,Db.Items[id].Slot));
        var modifiers = Db.Items[ids[4]].BaseModifiers;
        Assert.Equal(139, Assert.Single(modifiers,x=>x.Stat==StatKey.BaoKich).Value);
        Assert.Equal(.51, Assert.Single(modifiers,x=>x.Stat==StatKey.StBaoKichPct).Value);
        Assert.Contains(modifiers,x=>x.Stat==StatKey.ChinhXac && x.Value==1150);
    }

    [Fact]
    public void LegacyStackEquipsOnlyOneAndFullBagSwapIsAtomic()
    {
        var inv = new Inventory { MaxBagSlots = 1 };
        var player = new CombatEntity { Level = 100, ChuyenSinh = 8 };
        inv.AddItem("orig_99_che_tao_dong_phuong_long_chau",3);
        var stack = Assert.Single(inv.Bag);
        Assert.True(inv.TryEquip(stack.InstanceId,player,Db.Items,out _));
        Assert.Equal(2,stack.Quantity);
        Assert.Equal(1,inv.Equipped[EquipSlot.Ring1].Quantity);
        Assert.NotEqual(stack.InstanceId,inv.Equipped[EquipSlot.Ring1].InstanceId);
        Assert.True(inv.TryEquip(stack.InstanceId,player,Db.Items,out _));
        Assert.Equal(1,stack.Quantity);
        Assert.Equal(2,inv.Bag.Count);
        Assert.Equal(8,inv.MaxBagSlots);
    }

    [Theory]
    [InlineData(460)] [InlineData(461)] [InlineData(462)]
    [InlineData(463)] [InlineData(464)] [InlineData(465)]
    public void FullBagUpgradeRequiresOneRingAndPreservesSockets(int id)
    {
        var slot=Db.NpcCatalog.GetShopSlot(id)!;
        var inv=new Inventory {Gold=1000, MaxBagSlots=5};
        bool Craft()=>NpcShopLogic.TryPurchaseOrCraft(slot,new CombatEntity {Level=100,ChuyenSinh=8},inv,new ProgressionState(),Db,1,out _);
        var old=new ItemInstance {ItemId="orig_99_che_tao_dong_phuong_long_chau", EnhanceLevel=9, SocketedGems=new(){"gem_hong_1","gem_hong_1"}};
        inv.Bag.Add(old);
        foreach(var req in slot.ReqMaterials) Assert.True(inv.AddItem(req.ItemId,req.Qty));
        Assert.Equal(5,inv.Bag.Count);
        inv.Bag.Last().Quantity--;
        Assert.False(Craft());
        Assert.Equal(1000,inv.Gold);
        Assert.Same(old,inv.Bag.First());
        inv.Bag.Last().Quantity++;
        Assert.True(Craft());
        var result=Assert.Single(inv.Bag);
        Assert.Equal(slot.OutputItemId,result.ItemId);
        Assert.Equal(9,result.EnhanceLevel);
        Assert.Equal(old.SocketedGems,result.SocketedGems);
        Assert.Equal(0,inv.Gold);
    }
}
