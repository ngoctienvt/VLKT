using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class NpcCatalogTests
{
    private static ContentDatabase LoadContent()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Content"));
        return ContentDatabase.LoadFromDirectory(dir);
    }

    [Fact]
    public void Catalog_LoadsAuthenticNpcMenus_ForReferenceNpcs()
    {
        var db = LoadContent();
        Assert.NotEmpty(db.NpcCatalog.MenuOptions);
        Assert.NotEmpty(db.NpcCatalog.ShopSlots);
        Assert.NotEmpty(db.NpcCatalog.NpcsByUnitId);

        // Sứ Giả Tàng Kiếm ngoài thành (n05L): 30 (Tàng Kiếm Sơn Trang), 31 (Nâng Cấp), 113 (Mua)
        var tkOut = db.NpcCatalog.FindNpc("n05L");
        Assert.NotNull(tkOut);
        Assert.Equal(new[] { 30, 31, 113 }, tkOut!.MenuOptionIds);

        // Sứ Giả Tàng Kiếm trong phó bản (n05Y): 32 (Đối Thoại), 31 (Nâng Cấp), 113 (Mua), 33 (Rời Khỏi)
        var tkIn = db.NpcCatalog.FindNpc("n05Y");
        Assert.NotNull(tkIn);
        Assert.Equal(new[] { 32, 31, 113, 33 }, tkIn!.MenuOptionIds);

        // Phiêu Kỵ Tướng Quân Quách Quân Bằng (n03V): 24 (Thiên Môn Trận), 25 (Trung Cấp), 26 (Cao Cấp)
        var qqb = db.NpcCatalog.FindNpc("n03V");
        Assert.NotNull(qqb);
        Assert.Equal(new[] { 24, 25, 26 }, qqb!.MenuOptionIds);

        // Chủ Dược Điếm (option 9): đúng 10 bình thuốc (5 HP hàng 1, 5 MP hàng 2)
        var potGrid = db.NpcCatalog.GetOptionGrid(9);
        Assert.NotNull(potGrid);
        Assert.Equal(10, potGrid!.Slots.Count(x => x > 0));
        Assert.Equal(new[] { 17, 18, 19, 20, 21, 22, 23, 24, 25, 26 }, potGrid.Slots.Take(10));

        // Chủ Tiệm Tạp Hóa (n024): có 12 (Bán Trang Bị)
        var tapHoa = db.NpcCatalog.FindNpc("n024");
        Assert.NotNull(tapHoa);
        Assert.Contains(12, tapHoa!.MenuOptionIds);

        // Thợ Rèn Mãnh Nham (n040): 13 (Cường Hóa & Hạ Cấp), 14/15 (Ghép đá), 115 (Khảm Đá)
        var thoRen = db.NpcCatalog.FindNpc("n040");
        Assert.NotNull(thoRen);
        Assert.Contains(13, thoRen!.MenuOptionIds);
        Assert.Contains(14, thoRen.MenuOptionIds);
        Assert.Contains(15, thoRen.MenuOptionIds);
        Assert.Contains(115, thoRen.MenuOptionIds);
    }

    [Fact]
    public void Craft_BachKimViemDeTrang_EnforcesGoldPointsMaterialsAndPrereqEquip()
    {
        var db = LoadContent();
        var slot = db.NpcCatalog.GetShopSlot(754); // Bạch Kim Viêm Đế Trang
        Assert.NotNull(slot);
        Assert.Equal(600, slot!.PriceGold);
        Assert.Equal("tang_kiem", slot.PointType);
        Assert.Equal(60000, slot.PointCost);

        var entity = new CombatEntity { Level = 100, ChuyenSinh = 5 };
        var inv = new Inventory { Gold = 500, Silver = 0 };
        var prog = new ProgressionState { ChuyenSinh = 5, TichLuy = 60000 };

        // Thiếu vàng -> fail
        Assert.False(NpcShopLogic.TryPurchaseOrCraft(slot, entity, inv, prog, db, 1, out string err1));
        Assert.Contains("vàng", err1);

        // Đủ vàng, đủ tích lũy, đủ nguyên liệu & trang bị Thiên Chi Tàng Kiếm -> thành công
        inv.Gold = 600;
        inv.AddItem("orig_64_that_thai_linh_lung", 1, true);
        inv.AddItem("mat_tang_kiem_lenh", 1, true);
        inv.AddItem("mat_thien_thach_tinh_thach", 20, true);
        var prereqSlot = db.NpcCatalog.GetShopSlot(351)!; // Thiên Chi Tàng Kiếm Ô Tàm Phục
        inv.AddItem(db.NpcCatalog.GetShopSlot(349)!.OutputItemId, 1, false); // nón cùng bộ không được dùng thay
        inv.AddItem(prereqSlot.OutputItemId, 1, false);
        var source = inv.Bag.Single(i => i.ItemId == prereqSlot.OutputItemId);
        source.EnhanceLevel = 8;
        source.SocketedGems.AddRange(["gem_hong_1", "gem_lam_1"]);

        Assert.True(NpcShopLogic.TryPurchaseOrCraft(slot, entity, inv, prog, db, 1, out string okMsg));
        Assert.Contains("Bạch Kim Viêm Đế Trang", okMsg);
        var upgraded = inv.Bag.Single(i => i.ItemId == slot.OutputItemId);
        Assert.Equal(8, upgraded.EnhanceLevel);
        Assert.Equal(source.SocketedGems, upgraded.SocketedGems);
        Assert.Equal(0, inv.Gold);
        Assert.Equal(0, prog.TichLuy);
        Assert.Contains(inv.Bag, i => i.ItemId == slot.OutputItemId);
        Assert.DoesNotContain(inv.Bag, i => i.ItemId == prereqSlot.OutputItemId);
    }

    [Fact]
    public void EnhanceDowngradeAndCombineStone_WorkAuthentically()
    {
        var db = LoadContent();
        var inv = new Inventory { Gold = 20, Silver = 0 };
        inv.AddItem("wpn_tan_thu", 1, false);
        inv.AddItem(EquipmentEnhanceLogic.StoneManhId, 9, true);
        string eqId = inv.Bag.First(i => i.ItemId == "wpn_tan_thu").InstanceId;
        int Stones(string id) => inv.Bag.Where(i => i.ItemId == id).Sum(i => i.Quantity);

        // Vũ khí +0 → +1: 1.200 bạc và 4 Mảnh Thiên Thạch.
        Assert.True(EquipmentEnhanceLogic.TryEnhanceAuthentic(inv, eqId, db, out _));
        Assert.Equal(1, inv.Bag.First(i => i.InstanceId == eqId).EnhanceLevel);
        Assert.Equal((18, 800), (inv.Gold, inv.Silver));
        Assert.Equal(5, Stones(EquipmentEnhanceLogic.StoneManhId));

        // Ghép 5 Mảnh Thiên Thạch + 1 vàng → 1 Thiên Thạch.
        Assert.True(EquipmentEnhanceLogic.TryCombineStone(inv, 1, out _));
        Assert.Equal(17, inv.Gold);
        Assert.Equal(1, Stones(EquipmentEnhanceLogic.StoneThienThachId));

        // Tách về +0: trả đủ 4 mảnh và 70% của 1.200 bạc.
        Assert.True(EquipmentEnhanceLogic.TryDowngrade(inv, eqId, db, out _));
        Assert.Equal(0, inv.Bag.First(i => i.InstanceId == eqId).EnhanceLevel);
        Assert.Equal(4, Stones(EquipmentEnhanceLogic.StoneManhId));
        Assert.Equal(17 * 1000 + 800 + 840, inv.Gold * 1000L + inv.Silver);
    }
}
