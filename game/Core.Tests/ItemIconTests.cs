using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class ItemIconTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void EveryItem_HasAnIcon()
    {
        var missing = Db.Items.Values.Where(i => string.IsNullOrWhiteSpace(i.IconPath)).Select(i => $"{i.Id} {i.Name}").ToList();
        Assert.True(missing.Count == 0, $"{missing.Count} items without icon: {string.Join(", ", missing.Take(20))}");
    }

    [Theory]
    [InlineData("map_equip_1101", "icons/shop/TB_non_22.png")]      // chỉ có trong jass-gear
    [InlineData("map_equip_1018", "icons/shop/VK_quat_499.png")]    // sandbox để trống
    [InlineData("map_equip_8516", "icons/shop/VK_kiem_658.png")]    // Huyết Sát, không mượn của Thiên Nghĩa
    [InlineData("map_equip_6926", "icons/shop/VK_quat_535.png")]    // Thông Thiên Linh Lung
    [InlineData("map_equip_4905", "icons/shop/VK_kiem_309.png")]    // vũ khí Sát Thủ Đường
    [InlineData("map_equip_4043", "icons/shop/VK_trienthu_1.png")]  // texture gốc không được đóng gói
    [InlineData("orig_605_dap_van_phien", "icons/shop/VK_quat_515.png")]
    [InlineData("mat_da_gau", "icons/shop/BTNvatpham_18.png")]
    [InlineData("mat_thien_thach", "icons/shop/thienthach2.png")]
    public void Item_UsesItsOriginalMapIcon(string id, string icon) => Assert.Equal(icon, Db.Items[id].IconPath);

    [Fact]
    public void DungeonDropCopies_ShareTheIconOfTheirGearCode()
    {
        var drops = Db.Items.Values.Where(i => i.Id.StartsWith("eq_")).ToList();
        Assert.NotEmpty(drops);
        Assert.All(drops, d => Assert.Equal(Db.Items[$"map_equip_{Db.GearCodeOf(d.Id)}"].IconPath, d.IconPath));
    }
}
