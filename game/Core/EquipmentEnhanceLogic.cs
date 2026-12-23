using System;
using System.Linq;

namespace VLKT.Core;

public sealed record EnhanceCost(long Silver, string StoneId, string StoneName, int StoneQty)
{
    public string SilverText => Silver % RepeatableQuestConst.Fh == 0
        ? $"{Silver / RepeatableQuestConst.Fh:N0} vàng"
        : $"{Silver / RepeatableQuestConst.Fh:N0} vàng {Silver % RepeatableQuestConst.Fh} bạc";
}

/// <summary>Cường hóa và tách cường hóa ở Thợ Rèn (zpC / zp9 / bảng TACHCUONGHOA).</summary>
public static class EquipmentEnhanceLogic
{
    public const string StoneManhId = "mat_manh_thien_thach";
    public const string StoneThienThachId = "mat_thien_thach";
    public const string StoneTinhThachId = "mat_thien_thach_tinh_thach";
    public const int MaxLevel = 15;

    // TACHCUONGHOA: tổng đá mỗi loại và ngân lượng đã tốn tới +1..+15 (nón, áo, quần; vũ khí gấp đôi).
    private static readonly int[] RefundManh = { 2, 8, 12, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20 };
    private static readonly int[] RefundThach = { 0, 0, 0, 0, 3, 9, 18, 18, 18, 18, 18, 18, 18, 18, 18 };
    private static readonly int[] RefundTinh = { 0, 0, 0, 0, 0, 0, 0, 2, 6, 12, 20, 30, 42, 56, 72 };
    private static readonly int[] SpentSilver =
        { 600, 3000, 8400, 18000, 33000, 54600, 84000, 122400, 171000, 231000, 303600, 390000, 491400, 609000, 744000 };

    public static bool CanEnhance(EquipSlot slot) => slot is EquipSlot.Weapon or EquipSlot.Helm or EquipSlot.Armor or EquipSlot.Pants;
    private static int Factor(EquipSlot slot) => slot == EquipSlot.Weapon ? 2 : 1;

    /// <summary>zp9: phẩm trang bị quyết định mức cường hóa cao nhất. Món không có mã zpa suy phẩm từ màu.</summary>
    public static int MaxLevelOf(ItemDefinition def)
    {
        if (!CanEnhance(def.Slot)) return 0;
        int grade = def.Rank?.Grade ?? def.Rarity switch
        {
            ItemRarity.Purple => 3, ItemRarity.Gold => 4, ItemRarity.Platinum => 5, _ => 2
        };
        return grade switch { <= 2 => 7, 3 => 11, 4 => 14, _ => MaxLevel };
    }

    public static EnhanceCost GetEnhanceCost(int level, EquipSlot slot)
    {
        int f = Factor(slot);
        long silver = (long)(level + 1) * (level + 1) * 600 * f;
        return level < 4 ? new(silver, StoneManhId, "Mảnh Thiên Thạch", (level * 2 + 2) * f)
            : level < 7 ? new(silver, StoneThienThachId, "Thiên Thạch", (level - 3) * 3 * f)
            : new(silver, StoneTinhThachId, "Thiên Thạch Tinh Thạch", (level - 6) * 2 * f);
    }

    public static bool TryEnhanceAuthentic(Inventory inv, string equipInstanceId, ContentDatabase db, out string message)
    {
        if (!Find(inv, equipInstanceId, db, out var eq, out var def)) { message = "Không tìm thấy trang bị."; return false; }
        int max = MaxLevelOf(def);
        if (max == 0) { message = "Chỉ cường hóa được vũ khí, nón, áo và quần."; return false; }
        if (eq.EnhanceLevel >= max) { message = $"Trang bị đã cường hóa đến cấp tối đa (+{max})!"; return false; }
        var cost = GetEnhanceCost(eq.EnhanceLevel, def.Slot);
        if (!inv.CanAffordSilver(cost.Silver)) { message = $"Ngân lượng không đủ (cần {cost.SilverText})!"; return false; }
        int have = inv.Bag.Where(i => i.ItemId == cost.StoneId).Sum(i => i.Quantity);
        if (have < cost.StoneQty) { message = $"Cần {cost.StoneQty} {cost.StoneName} (có {have})."; return false; }
        inv.TrySpendSilver(cost.Silver);
        inv.RemoveItem(cost.StoneId, cost.StoneQty);
        eq.EnhanceLevel++;
        message = $"{def.Name} đã được cường hóa đến +{eq.EnhanceLevel} (-{cost.SilverText}, -{cost.StoneQty} {cost.StoneName}).";
        return true;
    }

    /// <summary>Tách toàn bộ cường hóa: trả đá theo bảng gốc và 70% ngân lượng.</summary>
    public static bool TryDowngrade(Inventory inv, string equipInstanceId, ContentDatabase db, out string message)
    {
        if (!Find(inv, equipInstanceId, db, out var eq, out var def)) { message = "Không tìm thấy trang bị."; return false; }
        if (!CanEnhance(def.Slot) || eq.EnhanceLevel <= 0) { message = "Trang bị chưa được cường hóa."; return false; }
        int i = Math.Min(eq.EnhanceLevel, MaxLevel) - 1, f = Factor(def.Slot);
        void Give(string id, int qty) { if (qty > 0) inv.AddItem(id, qty * f, true); }
        Give(StoneManhId, RefundManh[i]);
        Give(StoneThienThachId, RefundThach[i]);
        Give(StoneTinhThachId, RefundTinh[i]);
        inv.AddSilver((long)SpentSilver[i] * f * 7 / 10);
        eq.EnhanceLevel = 0;
        message = $"Cường hóa đã tách khỏi {def.Name}, nhận lại toàn bộ đá và 70% ngân lượng.";
        return true;
    }

    private static bool Find(Inventory inv, string id, ContentDatabase db, out ItemInstance eq, out ItemDefinition def)
    {
        eq = inv.Equipped.Values.Concat(inv.Bag).FirstOrDefault(i => i.InstanceId == id)!;
        def = null!;
        return eq is { Quantity: 1 } && db.Items.TryGetValue(eq.ItemId, out def!);
    }

    public static bool TryCombineStone(Inventory inv, int tier, out string message)
    {
        if (tier == 1)
        {
            if (inv.Gold < 1) { message = "Cần 1 vàng để ghép Mảnh Thiên Thạch."; return false; }
            int have = inv.Bag.Where(i => i.ItemId == StoneManhId).Sum(i => i.Quantity);
            if (have < 5) { message = $"Cần 5 Mảnh Thiên Thạch (hiện có {have})."; return false; }
            inv.Gold -= 1;
            inv.RemoveItem(StoneManhId, 5);
            inv.AddItem(StoneThienThachId, 1, true);
            message = "Ghép thành công 1 Thiên Thạch (-5 Mảnh Thiên Thạch, -1 vàng)!";
            return true;
        }
        if (tier == 2)
        {
            if (inv.Gold < 4) { message = "Cần 4 vàng để ghép Thiên Thạch."; return false; }
            int have = inv.Bag.Where(i => i.ItemId == StoneThienThachId).Sum(i => i.Quantity);
            if (have < 5) { message = $"Cần 5 Thiên Thạch (hiện có {have})."; return false; }
            inv.Gold -= 4;
            inv.RemoveItem(StoneThienThachId, 5);
            inv.AddItem(StoneTinhThachId, 1, true);
            message = "Ghép thành công 1 Thiên Thạch Tinh Thạch (-5 Thiên Thạch, -4 vàng)!";
            return true;
        }
        message = "Cấp ghép đá không hợp lệ.";
        return false;
    }
}
