namespace VLKT.Core;

/// <summary>Một điều kiện chuyển sinh: số đang có trên số cần.</summary>
public sealed record RebirthRequirement(string Label, long Have, long Need, bool Spent)
{
    public bool Met => Have >= Need;
}

/// <summary>Điều kiện chuyển sinh kế tiếp ở Thế Ngoại Cao Nhân, đúng những gì TryPurchaseOrCraft kiểm tra.</summary>
public static class RebirthRequirements
{
    public static NpcShopSlotDef? NextSlot(ContentDatabase db, ProgressionState state) =>
        db.NpcCatalog.ShopSlots.Values.FirstOrDefault(x => x.RebirthTier > 0 && x.RebirthTier == state.ChuyenSinh + 1);

    /// <summary>Ô chọn hướng ở Thế Ngoại Cao Nhân (395–398).</summary>
    public static NpcShopSlotDef? PathSlot(ContentDatabase db, ChuyenSinhPath path) => path switch
    {
        ChuyenSinhPath.Long => db.NpcCatalog.GetShopSlot(395),
        ChuyenSinhPath.Phung => db.NpcCatalog.GetShopSlot(396),
        ChuyenSinhPath.Ho => db.NpcCatalog.GetShopSlot(397),
        ChuyenSinhPath.Quy => db.NpcCatalog.GetShopSlot(398),
        _ => null
    };

    public static IReadOnlyList<RebirthRequirement> For(NpcShopSlotDef slot, CombatEntity hero, Inventory inv, ProgressionState state)
    {
        var book = slot.ReqMaterials.Single();
        return
        [
            new("Cấp độ", hero.Level, 100, false),
            new("Danh vọng", state.DanhVong, slot.RequiredDanhVong, false),
            new("Điểm sư môn", state.SuMonPoints, slot.RequiredSuMonPoints, false),
            new("Vàng", inv.Gold, slot.PriceGold, true),
            new("Chân khí", state.ChanKhi, slot.ChanKhiCost, true),
            new(book.Name, inv.Bag.Where(x => x.ItemId == book.ItemId).Sum(x => (long)x.Quantity), 1, true),
        ];
    }
}
