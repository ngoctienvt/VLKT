using Xunit;

namespace VLKT.Core.Tests;

public class GearStatsTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void RebirthKeepsTheReachedLevelForGearAndMounts()
    {
        var hero = new CombatEntity { Level = 99 };
        ItemDefinition Gear(int level, int cs) => Db.Items.Values.First(i => i.Rank != null && i.Slot != EquipSlot.Weapon
            && i.ReqLevel == level && i.ReqChuyenSinh == cs && GearWearRules.Allows(i, hero));
        bool Wear(ItemDefinition item)
        {
            var inv = new Inventory();
            inv.AddItem(item.Id);
            return inv.TryEquip(inv.Bag.Single().InstanceId, hero, Db.Items, out _);
        }
        var level100 = Gear(100, 0); var rebirth1 = Gear(1, 1); var rebirth2 = Gear(1, 2);
        var mount70 = NgoaiHinhRules.Mounts.First(m => m.ReqLevel == 70 && m.ReqChuyenSinh == 0);
        Assert.False(Wear(level100));
        hero.Level = 40;
        Assert.False(NgoaiHinhRules.CanRide(hero, mount70));
        hero.Level = 100;
        Assert.False(Wear(rebirth1));
        Assert.True(new ProgressionState().TryChuyenSinh(hero, ChuyenSinhPath.Long, out _));
        Assert.Equal(40, hero.Level);
        Assert.True(Wear(level100));
        Assert.True(Wear(rebirth1));
        Assert.False(Wear(rebirth2));
        Assert.True(NgoaiHinhRules.CanRide(hero, mount70));
    }

    [Fact]
    public void DungeonIdsKeepTheirIdentityAndMatchZpa()
    {
        var drops = Db.Items.Values.Where(x => x.Id.StartsWith("eq_")).ToList();
        Assert.Equal(43, drops.Count);
        foreach (var item in drops)
        {
            int code = Convert.ToInt32(item.Id.Split('_')[1], 16);
            var map = Db.Items[$"map_equip_{code}"];
            Assert.NotEmpty(item.BaseModifiers);
            Assert.Equal(map.BaseModifiers, item.BaseModifiers);
            Assert.Equal(map.Rank, item.Rank);
            Assert.Equal(map.Slot, item.Slot);
        }
        var helm = Db.Items["eq_10cd_thiet_tuyen_lap"];
        Assert.Equal(80, helm.ReqLevel);
        Assert.Equal(2800, helm.SellPriceSilver);
        Assert.Equal(1200, helm.Rank!.Power(0));
        Assert.Equal(5200, helm.BaseModifiers.Single(m => m.Stat == StatKey.MaxHp).Value);
    }

    [Fact]
    public void RankCoversAllSourcesAndDistinguishesDisplayLevelFromScaling()
    {
        Assert.Equal(2201, Db.Items.Values.Count(x => x.Id.StartsWith("map_equip_") && x.Rank != null));
        Assert.Equal(10, Db.Items["map_equip_1001"].ReqLevel);
        Assert.Equal(100, Db.Items["map_equip_5101"].ReqLevel);
        var ring = Db.Items["map_equip_6707"];
        Assert.Equal(15, ring.Rank!.Level);
        Assert.Equal(9040, ring.SellPriceSilver);
        Assert.Equal(3180, ring.Rank.Power(15));
        var armor = Db.Items["map_equip_6701"];
        var instance = new ItemInstance { ItemId = armor.Id, EnhanceLevel = 7 };
        var stats = GearStats.Modifiers(armor, instance, Db.Items).ToList();
        Assert.Equal(42, stats.Single(m => m.Stat == StatKey.NgoaiPhong).Value);
        Assert.Equal(500, stats.Single(m => m.Stat == StatKey.NgoaiCong).Value);
        Assert.Equal("+28%", StatLabels.Delta(StatKey.MaxHpPct, 0.28, true));
        Assert.Equal("+15%", StatLabels.Delta(StatKey.SectGearSkillBoost, 0.15, false));
    }

    [Fact]
    public void ShopUsesTheActualWeaponAndDistinguishesIdenticalTitles()
    {
        ItemDefinition Output(int slot) => Db.Items[Db.NpcCatalog.GetShopSlot(slot)!.OutputItemId];
        Assert.Equal(50, Output(126).ReqLevel);
        Assert.Equal(54, Output(126).BaseModifiers.Single(m => m.Stat == StatKey.NoiCong).Value);
        Assert.Equal(EquipSlot.Weapon, Output(129).Slot);
        Assert.Equal(EquipSlot.Ring2, Output(181).Slot);
        Assert.Equal(775, Output(642).BaseModifiers.Single(m => m.Stat == StatKey.ChinhXac).Value);
        Assert.Equal(74, Output(651).BaseModifiers.Single(m => m.Stat == StatKey.TocDanh).Value);
        Assert.NotEqual(Output(646).Id, Output(648).Id);
    }

    [Theory]
    [InlineData(348, 5426, EquipSlot.Weapon)]
    [InlineData(668, 7966, EquipSlot.Helm)]
    [InlineData(669, 7967, EquipSlot.Armor)]
    [InlineData(670, 7968, EquipSlot.Pants)]
    [InlineData(671, 7969, EquipSlot.Ring1)]
    [InlineData(672, 7970, EquipSlot.Ring2)]
    [InlineData(747, 7414, EquipSlot.Weapon)]
    public void SectCraftingUsesB2(int slot, int code, EquipSlot expected)
    {
        var hero = new CombatEntity { SectId = "thieu_lam", Branch = "tuc_gia" };
        var id = NpcShopLogic.OutputForBranch(Db.NpcCatalog.GetShopSlot(slot)!, hero);
        Assert.Equal($"map_equip_{code}", id);
        Assert.Equal(expected, Db.Items[id].Slot);
    }

    [Fact]
    public void UltimateWeaponUsesTheInputWeaponVariant()
    {
        var recipe = Db.NpcCatalog.GetShopSlot(748)!;
        Assert.Equal(19, recipe.UpgradeTargets.Count);
        Assert.Equal("map_equip_8614", recipe.UpgradeTargets["map_equip_7414"]);
        Assert.Equal(7, recipe.ReqMaterials.Count);
        Assert.Equal(10, Db.Items["map_equip_8614"].ReqChuyenSinh);
    }

    [Theory]
    [InlineData(308, 6101, 6201)]
    [InlineData(320, 6113, 6213)]
    [InlineData(449, 6114, 6214)]
    [InlineData(734, 6118, 6218)]
    public void PhaQuanUpgradesTheMatchingTuyetTheWeapon(int slotId, int from, int to)
    {
        var slot = Db.NpcCatalog.GetShopSlot(slotId)!;
        var hero = new CombatEntity { Level = 100, ChuyenSinh = 5 };
        var state = new ProgressionState { ChuyenSinh = 5 };
        state.CraftResources[EventNpcRules.OreTier10] = state.CraftResources[EventNpcRules.WoodTier10] = 5;
        var inv = new Inventory { Gold = 500 };
        inv.AddItem("orig_64_that_thai_linh_lung", 1);
        inv.AddItem("dg_aa_pha_quan_lenh", 1);

        // Vũ khí Tuyệt Thế của nhánh khác không dùng được và không mất gì.
        inv.Bag.Add(new ItemInstance { ItemId = $"map_equip_{(from == 6101 ? 6102 : 6101)}" });
        Assert.False(NpcShopLogic.TryPurchaseOrCraft(slot, hero, inv, state, Db, 1, out _));
        Assert.Equal(500, inv.Gold);
        inv.Bag.RemoveAt(inv.Bag.Count - 1);

        inv.Bag.Add(new ItemInstance { ItemId = $"map_equip_{from}", EnhanceLevel = 7, SocketedGems = ["gem_hong_1", "gem_lam_1"] });
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(slot, hero, inv, state, Db, 1, out var message), message);
        var made = Assert.Single(inv.Bag);
        Assert.Equal(to, Db.GearCodeOf(made.ItemId));
        Assert.Equal(7, made.EnhanceLevel);
        Assert.Equal(new[] { "gem_hong_1", "gem_lam_1" }, made.SocketedGems);
        Assert.Equal(0, inv.Gold);
        Assert.Equal(0, state.CraftResources[EventNpcRules.OreTier10]);
        Assert.Equal(0, state.CraftResources[EventNpcRules.WoodTier10]);
    }

    [Fact]
    public void EveryTuyetTheWeapon_IncludingDrops_CanBecomePhaQuan()
    {
        var targets = Db.NpcCatalog.ShopSlots.Values.SelectMany(s => s.UpgradeTargets).ToLookup(x => x.Key, x => Db.GearCodeOf(x.Value));
        var peerless = Db.Items.Keys.Where(id => Db.GearCodeOf(id) is >= 6101 and <= 6118).ToList();
        Assert.True(peerless.Count >= 18);
        Assert.All(peerless, id => Assert.Equal(Db.GearCodeOf(id) + 100, Assert.Single(targets[id])));
    }

    [Theory]
    [InlineData("orig_576_tang_kiem_tu_kim_mao")]
    [InlineData("map_equip_5301")]
    public void TangKiemUpgradeKeepsEnhancementAndBothSockets(string id)
    {
        var slot = Db.NpcCatalog.GetShopSlot(349)!;
        var inv = new Inventory { Gold = 300 };
        var state = new ProgressionState { ChuyenSinh = 5, TichLuy = 40000 };
        var input = new ItemInstance { ItemId = id, EnhanceLevel = 7, SocketedGems = ["gem_hong_1", "gem_lam_1"] };
        inv.Bag.Add(input);
        Assert.Null(NpcShopLogic.FindPrerequisite(inv, Db.NpcCatalog.GetShopSlot(350)!, Db.Items));
        inv.AddItem("orig_64_that_thai_linh_lung", 1);
        inv.AddItem("mat_tang_kiem_lenh", 1);
        inv.AddItem("mat_thien_thach_tinh_thach", 10);
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(slot, new CombatEntity { Level = 100, ChuyenSinh = 5 },
            inv, state, Db, 1, out var message), message);
        Assert.Equal(slot.OutputItemId, Assert.Single(inv.Bag).ItemId);
        Assert.Equal(7, inv.Bag[0].EnhanceLevel);
        Assert.Equal(new[] { "gem_hong_1", "gem_lam_1" }, inv.Bag[0].SocketedGems);
    }

    [Theory]
    [InlineData("eq_1336_diet_yen_dao")]
    [InlineData("map_equip_4918")]
    public void EnhancedWeaponAndGemMatchCombat(string id)
    {
        var weapon = Db.Items[id];
        Assert.Equal(6780, weapon.SellPriceSilver);
        Assert.Equal(6240, weapon.Rank!.Power(10));
        var inst = new ItemInstance { ItemId = id, EnhanceLevel = 10, SocketedGems = ["gem_hong_1"] };
        var inv = new Inventory();
        inv.Equipped[EquipSlot.Weapon] = inst;
        var mods = inv.CollectEquipmentModifiers(Db.Items);
        Assert.Equal(GearStats.Modifiers(weapon, inst, Db.Items), mods);
        Assert.Equal(2525, mods.Where(m => m.Stat == StatKey.NgoaiCong).Sum(m => m.Value));
        Assert.Equal(2500, mods.Single(m => m.Stat == StatKey.NoiKich).Value);
        var bonus = mods.Single(m => m.Stat == StatKey.TangStNgoaiPct);
        Assert.Equal(0.31, bonus.Value);
        Assert.EndsWith("+31%", StatLabels.Line(bonus));
    }
}
