using System.Linq;

namespace VLKT.Core;

/// <summary>Đồ người chơi tự thả xuống đất cho đồng đội nhặt.</summary>
public static class ThrownItems
{
    /// <summary>Tiền tố mã đồ thả: tự nhặt và Auto bỏ qua, nếu không người thả sẽ hút lại ngay.</summary>
    public const string IdPrefix = "thrown_";
    /// <summary>Thời gian nằm trên đất (giây) trước khi biến mất.</summary>
    public const double LifeSeconds = 300;

    public static bool IsThrown(string lootId) => lootId.StartsWith(IdPrefix, System.StringComparison.Ordinal);

    /// <summary>
    /// Lấy <paramref name="qty"/> món ra khỏi túi (0 hoặc hơn số đang có = cả chồng). Cường hoá và ngọc khảm đi theo món đồ.
    /// </summary>
    public static ItemInstance? TakeFromBag(Inventory inv, string instanceId, int qty)
    {
        var inst = inv.Bag.FirstOrDefault(i => i.InstanceId == instanceId);
        if (inst == null || qty < 0) return null;
        if (qty == 0 || qty >= inst.Quantity)
        {
            inv.Bag.Remove(inst);
            return inst;
        }
        inst.Quantity -= qty;
        return new ItemInstance
        {
            ItemId = inst.ItemId, Quantity = qty, EnhanceLevel = inst.EnhanceLevel, SocketedGems = inst.SocketedGems.ToList(),
        };
    }

    /// <summary>Bỏ món đã thả vào túi: đồ thường gộp chồng, đồ đã cường hoá hoặc khảm giữ nguyên.</summary>
    public static bool PutInBag(Inventory inv, ItemInstance item, bool stackable)
    {
        if (item.EnhanceLevel == 0 && item.SocketedGems.Count == 0)
            return inv.AddItem(item.ItemId, item.Quantity, stackable);
        inv.EnsureCapacity(1);
        inv.Bag.Add(item);
        return true;
    }
}
