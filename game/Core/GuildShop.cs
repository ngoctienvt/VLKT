namespace VLKT.Core;

public static class GuildShop
{
    public static int DungeonPoints(ProgressionState p,string key,int amount,DateTimeOffset now)
        => (key is "tang_kiem" or "tu_quang") && p.GuildBoostUntil.GetValueOrDefault(key)>now
            ? checked(amount*2) : amount;

    public static bool Buy(NpcShopSlotDef slot,Inventory inv,ProgressionState p,ContentDatabase db,
        int qty,DateTimeOffset now,out string message)
    {
        if (qty!=1 || slot.PointCost<=0 || slot.OutputQuantity<1 || db.Sandbox==null)
        { message="Mỗi lần chỉ mua một gói bang hội."; return false; }
        if (p.GuildLevel<slot.RequiredGuildLevel)
        { message=$"Cần bang hội cấp {slot.RequiredGuildLevel}."; return false; }
        // z17 requires the full balance before applying the best available voucher.
        if (p.GuildFund<slot.PointCost)
        { message=$"Cần {slot.PointCost:N0} ngân quỹ bang hội."; return false; }
        ItemInstance? voucher=null;
        int discount=0;
        for(int id=379;id>=377;id--)
        {
            string? key=Array.Find(db.Sandbox.Links,x=>x.ItemId==id)?.RuntimeId;
            if (key==null) continue;
            voucher=inv.Bag.FirstOrDefault(x=>x.ItemId==key && x.Quantity>0);
            if (voucher==null) continue;
            discount=10+(id-377)*5;
            break;
        }
        long charge=(long)slot.PointCost*(100-discount)/100;
        if (slot.GuildBoost.Length>0)
        {
            if (slot.GuildBoost is not ("tang_kiem" or "tu_quang") || p.GuildBoostUntil.GetValueOrDefault(slot.GuildBoost)>now)
            { message="Mật Tín vẫn còn hiệu lực."; return false; }
            p.GuildBoostUntil[slot.GuildBoost]=now.AddMinutes(30);
            message=$"{slot.Title}: nhân đôi điểm phụ bản trong 30 phút.";
        }
        else
        {
            string id=slot.OutputItemId;
            if (!db.Items.TryGetValue(id,out var item) || (slot.RequireFreeSlot && inv.Bag.Count>=inv.MaxBagSlots) ||
                inv.Bag.Any(x=>x.ItemId==id && x.Quantity>int.MaxValue-slot.OutputQuantity) || !inv.AddItem(id,slot.OutputQuantity))
            { message="Không thể nhận vật phẩm. Kiểm tra hành trang."; return false; }
            message=$"Nhận {item.Name} x{slot.OutputQuantity}.";
        }
        if (voucher!=null && --voucher.Quantity==0) inv.Bag.Remove(voucher);
        p.GuildFund-=charge;
        message+=$" Trừ {charge:N0} ngân quỹ.";
        if (discount>0) message+=$" Đã dùng phiếu giảm {discount}%.";
        return true;
    }
}
