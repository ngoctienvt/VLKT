using VLKT.Core.Wiki;
using Xunit;

namespace VLKT.Core.Tests;

public class KimXaUpgradeGuideTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static readonly KimXaUpgradeGuide Guide = new(new WikiContext(Db));
    private static readonly EquipSlot[] Slots = { EquipSlot.KimXaCloak, EquipSlot.KimXaBadge, EquipSlot.KimXaBoots };

    private static ProgressionState At(int tier)
        => new() { KimXa = Enumerable.Repeat(new KimXaPiece(tier, tier > 0 ? 2 : 0), 3).ToArray() };

    [Fact]
    public void EveryTierListsEachMaterialWithASource()
    {
        foreach (var slot in Slots)
            for (int tier = 0; tier < 9; tier++)
            {
                var next = Guide.Next(At(tier), new Inventory(), slot)!;
                Assert.Equal(tier + 1, next.Tier);
                Assert.Equal(3, next.Materials.Count);
                Assert.All(next.Materials, m => Assert.NotEmpty(m.Sources));
            }
    }

    [Fact]
    public void ShowsPriceBagCountAndPlace()
    {
        var bag = new Inventory();
        bag.AddItem("mat_thien_thach", 7);
        var next = Guide.Next(At(2), bag, EquipSlot.KimXaCloak)!;
        Assert.Equal(200, next.Gold);
        var meteor = next.Materials.Single(m => m.Name == "Thiên Thạch");
        Assert.Equal((7, 20), (meteor.Have, meteor.Need));
        Assert.Contains("Quỷ Môn Hồi Lang", meteor.Sources);
        Assert.Equal("Kiếm Vương: Dã Trư Lâm (chắc chắn)", next.Materials.Single(m => m.Name == "Luyện Lô Thiết Cấp 3").Sources);
        Assert.Equal("Cửu Tuyệt Kiếm Ma: Tàng Kiếm Sơn Trang, Ải 7 (chắc chắn, từ chuyển sinh 1)", next.Materials.Single(m => m.Name == "Tẩy Tâm Thạch Cấp 3").Sources);
    }

    [Fact]
    public void LastStoneComesFromTheSummonedBoss()
        => Assert.Equal("Cùng Kỳ: Vào Mật Thất Sư Môn và dùng Triệu Yêu Phù cấp 4 (chắc chắn)",
            Guide.Next(At(8), new Inventory(), EquipSlot.KimXaBoots)!.Materials.Single(m => m.Name == "Tẩy Tâm Thạch Cấp 9").Sources);

    [Fact]
    public void NothingAtMaxTierOrForOtherSlots()
    {
        Assert.Null(Guide.Next(At(9), new Inventory(), EquipSlot.KimXaCloak));
        Assert.Null(Guide.Next(At(1), new Inventory(), EquipSlot.Helm));
    }
}
