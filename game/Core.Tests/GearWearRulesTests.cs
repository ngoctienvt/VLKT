using VLKT.Core.Wiki;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Nhánh của map gốc theo B2, và nhân vật mặc được một món cho các test quét toàn bộ trang bị.</summary>
internal static class Wearers
{
    public static readonly (string Sect, string Branch)[] ByB2 =
    {
        ("thieu_lam", "vo_tong"), ("thieu_lam", "thien_tong"), ("duong_gia", "thuong_ky"), ("duong_gia", "cung_ky"), ("nga_my", "phat_gia"),
        ("nga_my", "tuc_gia"), ("vo_dang", "dao_gia"), ("vo_dang", "tuc_gia"), ("duong_mon", "am_khi"), ("cai_bang", "tinh_y"),
        ("cai_bang", "o_y"), ("ngu_doc", "ta_hiep"), ("ngu_doc", "co_su"), ("thieu_lam", "tuc_gia"), ("con_lon", "kiem_ton"),
        ("thuy_yen", "vu_tien"), ("thuy_yen", "linh_nu"), ("minh_giao", "tran_binh"), ("minh_giao", "thanh_chien")
    };

    public static CombatEntity Join(CombatEntity hero, int b2)
    {
        (hero.SectId, hero.Branch) = ByB2[b2 - 1];
        return hero;
    }

    /// <summary>Cho nhân vật vào nhánh đầu tiên mặc được món này.</summary>
    public static CombatEntity JoinFor(CombatEntity hero, ItemDefinition item)
    {
        for (int b2 = 1; b2 <= ByB2.Length; b2++)
            if (GearWearRules.Allows(item, Join(hero, b2))) return hero;
        throw new InvalidOperationException($"No branch can wear {item.Id}");
    }
}

public class GearWearRulesTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static CombatEntity Hero(int b2) => Wearers.Join(new CombatEntity { Level = 100, ChuyenSinh = 12 }, b2);

    private static int[] BranchesAllowed(int code) =>
        Enumerable.Range(1, 19).Where(b2 => GearWearRules.Allows(Db.Items[$"map_equip_{code}"], Hero(b2))).ToArray();

    [Fact]
    public void WearersMatchTheBranchNumbersOfTheMap()
    {
        for (int b2 = 1; b2 <= 19; b2++)
            Assert.Equal(b2, KinhMachCatalog.ResolveWc3SectIndex(Wearers.ByB2[b2 - 1].Sect, Wearers.ByB2[b2 - 1].Branch));
    }

    // 6101..6118 (Tuyệt Thế) chỉ đòi loại vũ khí, tham số nhánh của zpa bằng 0.
    [Theory]
    [InlineData(6101, new[] { 1, 10 })]
    [InlineData(6102, new[] { 2 })]
    [InlineData(6103, new[] { 3 })]
    [InlineData(6104, new[] { 4 })]
    [InlineData(6105, new[] { 5, 7, 15 })]
    [InlineData(6106, new[] { 6 })]
    [InlineData(6108, new[] { 8, 18 })]
    [InlineData(6109, new[] { 9 })]
    [InlineData(6111, new[] { 11, 14 })]
    [InlineData(6112, new[] { 12 })]
    [InlineData(6113, new[] { 13 })]
    [InlineData(6114, new[] { 14, 19 })]
    [InlineData(6115, new[] { 16 })]
    [InlineData(6116, new[] { 17 })]
    [InlineData(6117, new[] { 8, 18 })]
    public void WeaponTypeDecidesWhichBranchesCanWearIt(int code, int[] branches) => Assert.Equal(branches, BranchesAllowed(code));

    [Fact]
    public void SectGearOnlyFitsItsOwnBranch()
    {
        for (int b2 = 1; b2 <= 19; b2++)
            foreach (int code in SectGear.TiersOf(b2).SelectMany(t => t.Codes))
                Assert.Equal(new[] { b2 }, BranchesAllowed(code));
    }

    [Fact]
    public void ArmorWithoutABranchFitsEveryone() => Assert.Equal(19, BranchesAllowed(1101).Length);

    [Fact]
    public void WrongWeaponStaysInTheBagAndKeepsTheOldOneEquipped()
    {
        var hero = Hero(18);
        var inv = new Inventory();
        inv.AddItem("map_equip_8618", 1, false);
        Assert.True(inv.TryEquip(inv.Bag.Single().InstanceId, hero, Db.Items, out _));
        // Đao Thánh Chiến sai loại, bút Võ Đang đúng loại nhưng sai nhánh.
        foreach (string id in new[] { "map_equip_8619", "map_equip_8608" })
        {
            inv.Bag.Clear();
            inv.AddItem(id, 1, false);
            Assert.False(inv.TryEquip(inv.Bag.Single().InstanceId, hero, Db.Items, out string error));
            Assert.Equal("Môn phái của bạn không thể sử dụng trang bị này!", error);
            Assert.Equal(id, inv.Bag.Single().ItemId);
            Assert.Equal("map_equip_8618", inv.Equipped[EquipSlot.Weapon].ItemId);
        }
    }

    [Fact]
    public void ShopAndDungeonCopiesKeepTheRuleOfTheirSource()
    {
        int copies = 0;
        foreach (var (id, copy) in Db.Items)
        {
            if (Db.GearCodeOf(id) is not { } code || id == $"map_equip_{code}" || !Db.Items.TryGetValue($"map_equip_{code}", out var source)) continue;
            Assert.Equal((source.WeaponType, source.ReqBranch), (copy.WeaponType, copy.ReqBranch));
            copies++;
        }
        Assert.True(copies > 300);
        Assert.All(Db.Items.Values.Where(i => i.Slot == EquipSlot.Weapon && i.Rank != null), i => Assert.NotEqual(WeaponType.None, i.WeaponType));
    }

    [Fact]
    public void WeaponsGivenByBranchCanBeWornByThatBranch()
    {
        for (int b2 = 1; b2 <= 19; b2++)
        {
            var codes = new List<int> { TanThuRules.StarterWeapon(b2), EventNpcRules.TuyetTheWeaponOf(b2), NpcServiceRewards.TinhKhacWeaponOf(b2) };
            codes.AddRange(Db.Sandbox!.GearPools.Where(p => p.Category == 1 && p.Branch == b2).SelectMany(p => Enumerable.Range(p.First, p.Count)));
            Assert.All(codes, code => Assert.Contains(b2, BranchesAllowed(code)));
        }
    }

    [Fact]
    public void BranchDescriptionNamesTheWeaponTheBranchCanWear()
    {
        foreach (var sect in Db.Sects.Values)
            foreach (var branch in sect.Branches)
            {
                int b2 = KinhMachCatalog.ResolveWc3SectIndex(sect.Id, branch.Id);
                var usable = Enum.GetValues<WeaponType>().Where(t => GearWearRules.CanUse(b2, t)).Select(GearWearRules.Name);
                Assert.Equal(usable.Order(), branch.WeaponType.Split(" / ").Order());
            }
        var huyetNhan = Db.Sects["minh_giao"].Branches.Single(b => b.Id == "huyet_nhan");
        Assert.Equal(("Đao", DamageKind.Physical), (huyetNhan.WeaponType, huyetNhan.PrimaryDamageKind));
    }

    [Fact]
    public void WikiOnlySuggestsGearTheBranchCanWear()
    {
        for (int b2 = 1; b2 <= 19; b2++)
        {
            var hero = Hero(b2);
            foreach (int code in GearFamilies.All.SelectMany(f => f.CodesFor(b2)))
                if (Db.Items.TryGetValue($"map_equip_{code}", out var item)) Assert.True(GearWearRules.Allows(item, hero), $"b2={b2} {item.Id} {item.Name}");
        }
    }

    [Fact]
    public void HeroWithoutASectCannotWearRestrictedGear()
    {
        var hero = new CombatEntity { Level = 100, ChuyenSinh = 12 };
        Assert.False(GearWearRules.Allows(Db.Items["map_equip_6101"], hero));
        Assert.True(GearWearRules.Allows(Db.Items["map_equip_1101"], hero));
    }
}
