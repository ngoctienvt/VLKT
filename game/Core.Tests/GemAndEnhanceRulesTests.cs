using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class GemAndEnhanceRulesTests
{
    private static (ContentDatabase Db, Inventory Inv, ProgressionState P) Setup()
    {
        var db = new ContentDatabase();
        db.Items["helm"] = new ItemDefinition { Id = "helm", Name = "Nón", Slot = EquipSlot.Helm };
        db.Items["sword"] = new ItemDefinition { Id = "sword", Name = "Kiếm", Slot = EquipSlot.Weapon, Rarity = ItemRarity.Platinum };
        db.Items["ring"] = new ItemDefinition { Id = "ring", Name = "Nhẫn", Slot = EquipSlot.Ring1 };
        db.Items["gem_hong_1"] = new ItemDefinition { Id = "gem_hong_1", IsGem = true };
        db.DropTables["t"] = new DropTable { Entries = { new DropEntry { ItemId = "gem_hong_1" }, new DropEntry { ItemId = "helm" } } };
        GemRules.Apply(db);
        var inv = new Inventory { Silver = 0 };
        foreach (string id in new[] { "helm", "sword", "ring" }) inv.AddItem(id, 1, false);
        return (db, inv, new ProgressionState());
    }

    [Theory]
    [InlineData(EquipSlot.Helm, 1, StatKey.TocDoXuatChieuPct, .15)] [InlineData(EquipSlot.Helm, 2, StatKey.GiamStPhaiChiuPct, .09)]
    [InlineData(EquipSlot.Helm, 3, StatKey.MaxHp, 6000)] [InlineData(EquipSlot.Helm, 4, StatKey.ChinhXac, 600)]
    [InlineData(EquipSlot.Armor, 1, StatKey.SucManh, 75)] [InlineData(EquipSlot.Pants, 2, StatKey.NoiCong, 75)]
    [InlineData(EquipSlot.Armor, 3, StatKey.ThanPhap, 75)] [InlineData(EquipSlot.Pants, 4, StatKey.GanCot, 75)]
    [InlineData(EquipSlot.Ring1, 1, StatKey.PhongThuBaoKich, 75)] [InlineData(EquipSlot.Ring2, 2, StatKey.GiamStBaoKichPct, .12)]
    [InlineData(EquipSlot.Ring1, 3, StatKey.BaoKich, 90)] [InlineData(EquipSlot.Ring2, 4, StatKey.StBaoKichPct, .15)]
    [InlineData(EquipSlot.Weapon, 1, StatKey.NgoaiCong, 600)] [InlineData(EquipSlot.Weapon, 2, StatKey.NoiKich, 600)]
    [InlineData(EquipSlot.Weapon, 3, StatKey.TangStNoiPct, .24)] [InlineData(EquipSlot.Weapon, 3, StatKey.TangStNgoaiPct, .24)]
    [InlineData(EquipSlot.Weapon, 4, StatKey.TiLeDocSatPct, .15)]
    public void GradeThreeGem_GivesTheMapStat(EquipSlot slot, int type, StatKey stat, double value)
        => Assert.Equal(value, GemRules.Modifiers(slot, type, 3).Single(m => m.Stat == stat).Value, 9);

    [Fact]
    public void Gear_HoldsTwoDifferentGemsAndGivesThemBack()
    {
        var (db, inv, p) = Setup();
        string sword = inv.Bag.Single(i => i.ItemId == "sword").InstanceId;
        foreach (int type in new[] { 1, 2, 3 }) p.GemStock[GemRules.StockKey(type, 1)] = 2;
        Assert.True(GemRules.TrySocket(inv, p, sword, GemRules.Id(1, 1), db, out _));
        Assert.False(GemRules.TrySocket(inv, p, sword, GemRules.Id(1, 1), db, out _));
        Assert.True(GemRules.TrySocket(inv, p, sword, GemRules.Id(2, 1), db, out _));
        Assert.False(GemRules.TrySocket(inv, p, sword, GemRules.Id(3, 1), db, out _));
        Assert.Equal((1, 1, 2), (GemRules.Stock(p, 1, 1), GemRules.Stock(p, 2, 1), GemRules.Stock(p, 3, 1)));
        Assert.True(GemRules.TryRemove(inv, p, sword, GemRules.Id(1, 1), db, out _));
        Assert.False(GemRules.TryRemove(inv, p, sword, GemRules.Id(1, 1), db, out _));
        Assert.Equal(2, GemRules.Stock(p, 1, 1));
    }

    [Fact]
    public void Transfer_NeedsAnEmptyTarget_AndCombineTakesFour()
    {
        var (db, inv, p) = Setup();
        var helm = inv.Bag.Single(i => i.ItemId == "helm");
        var sword = inv.Bag.Single(i => i.ItemId == "sword");
        sword.SocketedGems.AddRange([GemRules.Id(1, 2), GemRules.Id(4, 1)]);
        Assert.True(GemRules.TryTransfer(inv, sword.InstanceId, helm.InstanceId, db, out _));
        Assert.Equal((0, 2), (sword.SocketedGems.Count, helm.SocketedGems.Count));
        sword.SocketedGems.Add(GemRules.Id(2, 1));
        Assert.False(GemRules.TryTransfer(inv, sword.InstanceId, helm.InstanceId, db, out _));

        p.GemStock[GemRules.StockKey(1, 7)] = 5;
        Assert.True(GemRules.TryCombine(p, GemRules.Id(1, 7), out _));
        Assert.Equal((1, 1), (GemRules.Stock(p, 1, 7), GemRules.Stock(p, 1, 8)));
        Assert.False(GemRules.TryCombine(p, GemRules.Id(1, 7), out _));
        p.GemStock[GemRules.StockKey(1, 8)] = 4;
        Assert.False(GemRules.TryCombine(p, GemRules.Id(1, 8), out _));
    }

    [Fact]
    public void OldSaves_KeepTheirGemsAsMapGems()
    {
        var (db, inv, p) = Setup();
        Assert.Equal("helm", Assert.Single(db.DropTables["t"].Entries).ItemId);
        inv.AddItem("gem_hong_1", 90);
        var sword = inv.Bag.Single(i => i.ItemId == "sword");
        sword.SocketedGems.AddRange(["gem_lam_2", "gem_lam_1", "gem_luc_1", "gem_hoang_1"]);
        db.Items["mount"] = new ItemDefinition { Id = "mount", Slot = EquipSlot.Mount };
        inv.Equipped[EquipSlot.Mount] = new ItemInstance { ItemId = "mount", SocketedGems = ["gem_hoang_1"] };
        GemRules.RestoreLegacy(inv, p, db);
        Assert.Empty(inv.Equipped[EquipSlot.Mount].SocketedGems);
        Assert.Equal([GemRules.Id(2, 2), GemRules.Id(3, 1)], sword.SocketedGems);
        Assert.Equal((90, 1, 2), (GemRules.Stock(p, 1, 1), GemRules.Stock(p, 2, 1), GemRules.Stock(p, 4, 1)));
        Assert.DoesNotContain(inv.Bag, i => i.ItemId == "gem_hong_1");
        Assert.Equal(0, GemRules.RestoreLegacy(inv, p, db));
    }

    [Theory]
    [InlineData(0, 600, "mat_manh_thien_thach", 2)] [InlineData(3, 9600, "mat_manh_thien_thach", 8)]
    [InlineData(4, 15000, "mat_thien_thach", 3)] [InlineData(6, 29400, "mat_thien_thach", 9)]
    [InlineData(7, 38400, "mat_thien_thach_tinh_thach", 2)] [InlineData(14, 135000, "mat_thien_thach_tinh_thach", 16)]
    public void EnhanceCost_IsDoubledForWeapons(int level, long silver, string stone, int quantity)
    {
        var armor = EquipmentEnhanceLogic.GetEnhanceCost(level, EquipSlot.Armor);
        var weapon = EquipmentEnhanceLogic.GetEnhanceCost(level, EquipSlot.Weapon);
        Assert.Equal((silver, stone, quantity), (armor.Silver, armor.StoneId, armor.StoneQty));
        Assert.Equal((silver * 2, stone, quantity * 2), (weapon.Silver, weapon.StoneId, weapon.StoneQty));
    }

    [Fact]
    public void MaxLevel_FollowsTheGearGrade()
    {
        static int Max(ItemRarity r, EquipSlot s = EquipSlot.Helm) => EquipmentEnhanceLogic.MaxLevelOf(new ItemDefinition { Slot = s, Rarity = r });
        Assert.Equal((7, 7, 11, 14, 15), (Max(ItemRarity.Common), Max(ItemRarity.Blue), Max(ItemRarity.Purple), Max(ItemRarity.Gold), Max(ItemRarity.Platinum)));
        Assert.Equal(0, Max(ItemRarity.Platinum, EquipSlot.Ring1));
    }

    [Fact]
    public void Detach_ReturnsTheTableStonesAndSeventyPercent()
    {
        var (db, inv, _) = Setup();
        var sword = inv.Bag.Single(i => i.ItemId == "sword");
        sword.EnhanceLevel = 15;
        Assert.True(EquipmentEnhanceLogic.TryDowngrade(inv, sword.InstanceId, db, out _));
        int Count(string id) => inv.Bag.Where(i => i.ItemId == id).Sum(i => i.Quantity);
        Assert.Equal((0, 40, 36, 144), (sword.EnhanceLevel, Count(EquipmentEnhanceLogic.StoneManhId), Count(EquipmentEnhanceLogic.StoneThienThachId), Count(EquipmentEnhanceLogic.StoneTinhThachId)));
        Assert.Equal(1_041_600, inv.Gold * 1000L + inv.Silver);
        Assert.False(EquipmentEnhanceLogic.TryDowngrade(inv, sword.InstanceId, db, out _));
    }
}
