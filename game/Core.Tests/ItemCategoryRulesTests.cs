using Xunit;

namespace VLKT.Core.Tests;

public class ItemCategoryRulesTests
{
    [Fact]
    public void LoadedItemsRespectOverridesAndRuntimeUseRules()
    {
        var db = ContentDatabase.LoadFromDirectory(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(System.AppContext.BaseDirectory, "../../../../Content")));
        Assert.Equal(ItemCategory.Material, db.Items["dg_133_da_dia_long"].Category);
        Assert.Equal(ItemCategory.Special, db.Items["dg_1e5_huyet_sat_lenh_vu_khi"].Category);
        Assert.Equal(ItemCategory.Consumable, db.Items["dg_d1_manh_long_chau_hoang"].Category);
        Assert.Equal(ItemCategory.Consumable, db.Items["hoi_sinh_dan"].Category);
    }

    [Fact]
    public void ExplicitCategoryOverridesInference()
    {
        Assert.Equal(ItemCategory.Equipment, ItemCategoryRules.Infer(new() { Slot = EquipSlot.Weapon, IsGem = true }));
        Assert.Equal(ItemCategory.Material, new ItemDefinition { IsGem = true }.Category);
        Assert.Equal(ItemCategory.Material, new ItemDefinition { Id = "mat_a" }.Category);
        Assert.Equal(ItemCategory.Consumable, new ItemDefinition { GrantChanKhi = 1 }.Category);
        Assert.Equal(ItemCategory.Special, new ItemDefinition().Category);
        Assert.Equal(ItemCategory.Special, new ItemDefinition { IsConsumable = true, Category = ItemCategory.Special }.Category);
    }
}

public class ItemSearchTests
{
    [Theory]
    [InlineData("Huyết Sát Lệnh", " huyet sat ", true)]
    [InlineData("Đá Đỏ", "DA ĐO", true)]
    [InlineData("Đá Đỏ", "đồng", false)]
    [InlineData("Đá Đỏ", "", true)]
    public void MatchesVietnamese(string name, string query, bool result)
        => Assert.Equal(result, ItemSearch.Matches(name, query));
}
