using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>NPC chỉ có chức năng mà map gốc gán (VeJ / zbB); không có NPC tự chế.</summary>
public class NpcRoleTests
{
    private static readonly string GameDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(Path.Combine(GameDir, "Content"));

    [Theory]
    [InlineData("n05L", NpcMapRole.Dungeon)]   // Sứ Giả Tàng Kiếm
    [InlineData("n0EN", NpcMapRole.Shop)]      // Chủ Dược Điếm Biện Kinh
    [InlineData("n0BD", NpcMapRole.Travel)]    // Xa Phu Phượng Tường
    [InlineData("n02P", NpcMapRole.Plain)]     // Bách Thảo Ông chỉ có nhiệm vụ, không bán thuốc
    [InlineData("n02B", NpcMapRole.Plain)]     // Thái Thú Biện Kinh
    [InlineData("n02X", NpcMapRole.Plain)]     // Kiếm Đồng đứng cảnh
    [InlineData("n0FO", NpcMapRole.Plain)]     // Tượng Thần Bí đứng cảnh
    public void MapRoleFollowsOriginalBinding(string unitId, NpcMapRole role) => Assert.Equal(role, Db.NpcCatalog.RoleOf(unitId));

    [Fact]
    public void BienKinhHasOneTangKiemEnvoyAndOneMedicineSeller()
    {
        string path = Path.Combine(GameDir, "..", "data", "raw", "world-spawns.json");
        if (!File.Exists(path)) return;   // data/ không nằm trong git
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var bienKinh = doc.RootElement.GetProperty("npcs").EnumerateArray()
            .Where(n => n.GetProperty("x").GetDouble() / 64 is > -400 and < -240 && -n.GetProperty("y").GetDouble() / 64 is > 240 and < 400)
            .Select(n => n.GetProperty("unitId").GetString()!).ToList();
        Assert.Equal(1, bienKinh.Count(id => id is "n05L" or "n05Y"));
        Assert.Equal("n0EN", Assert.Single(bienKinh, id => SellsMedicine(id)));
    }

    private static bool SellsMedicine(string unitId) => Db.NpcCatalog.FindNpc(unitId) is { } npc
        && (npc.MenuOptionIds.Contains(9) || npc.DirectShopSlots.Contains(17));

    [Theory]
    [InlineData(395)]
    [InlineData(396)]
    [InlineData(397)]
    [InlineData(398)]
    public void PathSlotsShowNoGoldCost(int slotId)
    {
        var slot = Db.NpcCatalog.GetShopSlot(slotId)!;
        Assert.Equal(0, slot.PriceGold);
        Assert.DoesNotContain("100 vàng", slot.TooltipBbcode);
    }
}
