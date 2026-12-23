using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Khảm đá quý (xhxvf / nZsc / zfD / zp3): 4 loại × 8 cấp nằm trong kho riêng (nx), mỗi trang bị nhận hai viên khác loại,
/// tháo ra không mất gì, chuyển được sang món chưa khảm, 4 viên cùng loại cùng cấp ghép thành 1 viên cấp kế.
/// Chỉ số mỗi viên theo vị trí trang bị (oYz1).
/// </summary>
public static class GemRules
{
    public const int Types = 4, MaxGrade = 8, SocketsPerGear = 2, CombineCount = 4;
    private const string Prefix = "da_quy_";

    public static string Id(int type, int grade) => $"{Prefix}{type}_{grade}";
    public static int StockKey(int type, int grade) => (type - 1) * MaxGrade + grade;
    public static string NameOf(int type, int grade) => $"{EventNpcRules.GemTypeNames[type - 1]} (cấp {grade})";
    public static int Stock(ProgressionState p, int type, int grade) => p.GemStock.GetValueOrDefault(StockKey(type, grade));

    public static bool TryParse(string? id, out int type, out int grade)
    {
        type = grade = 0;
        if (id == null || !id.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        var parts = id[Prefix.Length..].Split('_');
        return parts.Length == 2 && int.TryParse(parts[0], out type) && int.TryParse(parts[1], out grade)
            && type is >= 1 and <= Types && grade is >= 1 and <= MaxGrade;
    }

    public static bool Accepts(EquipSlot slot) => slot is EquipSlot.Weapon or EquipSlot.Helm or EquipSlot.Armor or EquipSlot.Pants
        or EquipSlot.Ring1 or EquipSlot.Ring2;

    /// <summary>oYz1: chỉ số của một viên khi khảm vào vị trí này.</summary>
    public static IReadOnlyList<StatModifier> Modifiers(EquipSlot slot, int type, int grade)
    {
        string source = $"gem:{Id(type, grade)}";
        StatModifier[] One(StatKey stat, double perGrade) => [new(source, stat, perGrade * grade)];
        return (slot, type) switch
        {
            (EquipSlot.Helm, 1) => One(StatKey.TocDoXuatChieuPct, .05),
            (EquipSlot.Helm, 2) => One(StatKey.GiamStPhaiChiuPct, .03),
            (EquipSlot.Helm, 3) => One(StatKey.MaxHp, 2000),
            (EquipSlot.Helm, 4) => One(StatKey.ChinhXac, 200),
            (EquipSlot.Armor or EquipSlot.Pants, 1) => One(StatKey.SucManh, 25),
            (EquipSlot.Armor or EquipSlot.Pants, 2) => One(StatKey.NoiCong, 25),
            (EquipSlot.Armor or EquipSlot.Pants, 3) => One(StatKey.ThanPhap, 25),
            (EquipSlot.Armor or EquipSlot.Pants, 4) => One(StatKey.GanCot, 25),
            (EquipSlot.Ring1 or EquipSlot.Ring2, 1) => One(StatKey.PhongThuBaoKich, 25),
            (EquipSlot.Ring1 or EquipSlot.Ring2, 2) => One(StatKey.GiamStBaoKichPct, .04),
            (EquipSlot.Ring1 or EquipSlot.Ring2, 3) => One(StatKey.BaoKich, 30),
            (EquipSlot.Ring1 or EquipSlot.Ring2, 4) => One(StatKey.StBaoKichPct, .05),
            (EquipSlot.Weapon, 1) => One(StatKey.NgoaiCong, 200),
            (EquipSlot.Weapon, 2) => One(StatKey.NoiKich, 200),
            (EquipSlot.Weapon, 3) => [new(source, StatKey.TangStNoiPct, .08 * grade), new(source, StatKey.TangStNgoaiPct, .08 * grade)],
            (EquipSlot.Weapon, 4) => One(StatKey.TiLeDocSatPct, .05),
            _ => [],
        };
    }

    public static bool TrySocket(Inventory inv, ProgressionState p, string gearId, string gemId, ContentDatabase db, out string message)
    {
        if (!FindGear(inv, gearId, db, out var gear)) { message = "Không tìm thấy trang bị có thể khảm."; return false; }
        if (!TryParse(gemId, out int type, out int grade)) { message = "Vật phẩm không phải đá quý."; return false; }
        if (gear.SocketedGems.Count >= SocketsPerGear) { message = "Trang bị đã kín lỗ khảm."; return false; }
        if (gear.SocketedGems.Any(g => TryParse(g, out int t, out _) && t == type)) { message = "Hai viên đá trên một trang bị phải khác loại."; return false; }
        if (Stock(p, type, grade) < 1) { message = $"Kho không có {NameOf(type, grade)}."; return false; }
        p.GemStock[StockKey(type, grade)]--;
        gear.SocketedGems.Add(gemId);
        message = $"Đã khảm {NameOf(type, grade)}.";
        return true;
    }

    public static bool TryRemove(Inventory inv, ProgressionState p, string gearId, string gemId, ContentDatabase db, out string message)
    {
        if (!FindGear(inv, gearId, db, out var gear) || !gear.SocketedGems.Contains(gemId) || !TryParse(gemId, out int type, out int grade))
        { message = "Trang bị không có viên đá này."; return false; }
        if (EventNpcRules.AddGem(p, type, grade, 1) == 0) { message = "Kho đá quý đã đầy."; return false; }
        gear.SocketedGems.Remove(gemId);
        message = $"Đã tháo {NameOf(type, grade)} về kho.";
        return true;
    }

    /// <summary>zfD: chuyển toàn bộ đá sang trang bị chưa khảm.</summary>
    public static bool TryTransfer(Inventory inv, string fromId, string toId, ContentDatabase db, out string message)
    {
        if (fromId == toId || !FindGear(inv, fromId, db, out var from) || !FindGear(inv, toId, db, out var to))
        { message = "Chọn hai trang bị khác nhau có thể khảm."; return false; }
        if (from.SocketedGems.Count == 0) { message = "Trang bị chưa khảm đá quý."; return false; }
        if (to.SocketedGems.Count > 0) { message = "Chỉ có thể di chuyển đá quý sang trang bị chưa khảm."; return false; }
        to.SocketedGems.AddRange(from.SocketedGems);
        from.SocketedGems.Clear();
        message = "Đá quý đã được di chuyển sang trang bị mới.";
        return true;
    }

    /// <summary>zp3: 4 viên thành 1 viên cấp kế, không tốn ngân lượng.</summary>
    public static bool TryCombine(ProgressionState p, string gemId, out string message)
    {
        if (!TryParse(gemId, out int type, out int grade)) { message = "Vật phẩm không phải đá quý."; return false; }
        if (grade >= MaxGrade) { message = "Đá quý đã đạt cấp tối đa."; return false; }
        if (Stock(p, type, grade) < CombineCount) { message = $"Cần {CombineCount} {NameOf(type, grade)} (có {Stock(p, type, grade)})."; return false; }
        if (EventNpcRules.AddGem(p, type, grade + 1, 1) == 0) { message = "Kho đá quý đã đầy."; return false; }
        p.GemStock[StockKey(type, grade)] -= CombineCount;
        message = $"Ghép thành công {NameOf(type, grade + 1)}.";
        return true;
    }

    private static bool FindGear(Inventory inv, string id, ContentDatabase db, out ItemInstance gear)
    {
        gear = inv.Equipped.Values.Concat(inv.Bag).FirstOrDefault(i => i.InstanceId == id)!;
        return gear is { Quantity: 1 } && db.Items.TryGetValue(gear.ItemId, out var def) && Accepts(def.Slot);
    }

    /// <summary>Khai báo 32 viên, đặt đúng 2 lỗ cho trang bị và bỏ các viên đá không có trong map gốc khỏi bảng rơi.</summary>
    public static void Apply(ContentDatabase db)
    {
        for (int type = 1; type <= Types; type++)
            for (int grade = 1; grade <= MaxGrade; grade++)
                db.Items[Id(type, grade)] = new ItemDefinition
                {
                    Id = Id(type, grade), Name = NameOf(type, grade), IsGem = true, IconPath = $"icons/shop/daquy{type}_{grade}.png",
                    Rarity = grade switch { <= 2 => ItemRarity.Green, <= 4 => ItemRarity.Purple, <= 6 => ItemRarity.Gold, _ => ItemRarity.Platinum },
                };
        foreach (var item in db.Items.Values)
            item.MaxSockets = Accepts(item.Slot) ? SocketsPerGear : 0;
        foreach (var table in db.DropTables.Values)
            table.Entries.RemoveAll(e => e.ItemId != null && LegacyGem(e.ItemId) != null);
    }

    /// <summary>Đá của save cũ (Hồng/Lam/Lục/Hoàng Bảo Thạch và đá đổi ở cửa hàng) → loại và cấp thật.</summary>
    private static (int Type, int Grade)? LegacyGem(string id) => id switch
    {
        "gem_hong_1" => (1, 1), "gem_hong_2" => (1, 2), "gem_lam_1" => (2, 1), "gem_lam_2" => (2, 2),
        "gem_luc_1" => (3, 1), "gem_hoang_1" => (4, 1),
        _ when id.StartsWith("orig_", StringComparison.Ordinal) && int.TryParse(id.Split('_')[1], out int slot) => slot switch
        {
            >= 634 and <= 637 => (slot - 633, 5), >= 678 and <= 681 => (slot - 677, 4), >= 763 and <= 766 => (slot - 762, 6), _ => null
        },
        _ => null,
    };

    /// <summary>Chạy khi nạp save: đổi đá cũ sang kho, giữ trên trang bị tối đa hai viên khác loại, phần dư về kho.</summary>
    public static int RestoreLegacy(Inventory inv, ProgressionState p, ContentDatabase db)
    {
        int changed = 0;
        void Store(int type, int grade, int qty)
        {
            // Save cũ được bù đủ, kể cả khi vượt sức chứa của kho.
            p.GemStock[StockKey(type, grade)] = p.GemStock.GetValueOrDefault(StockKey(type, grade)) + qty;
            changed += qty;
        }
        foreach (var stack in inv.Bag.ToArray())
            if (LegacyGem(stack.ItemId) is { } gem)
            {
                Store(gem.Type, gem.Grade, stack.Quantity);
                inv.Bag.Remove(stack);
            }
        foreach (var gear in inv.Bag.Concat(inv.Equipped.Values))
        {
            bool accepts = !db.Items.TryGetValue(gear.ItemId, out var def) || Accepts(def.Slot);
            if (accepts && gear.SocketedGems.All(g => TryParse(g, out _, out _))) continue;
            var kept = new List<string>();
            foreach (string old in gear.SocketedGems)
            {
                (int Type, int Grade)? gem = TryParse(old, out int t, out int g) ? (t, g) : LegacyGem(old);
                if (gem is not { } real) { kept.Add(old); continue; }
                bool clash = kept.Any(k => TryParse(k, out int kt, out _) && kt == real.Type);
                if (!accepts || clash || kept.Count >= SocketsPerGear) Store(real.Type, real.Grade, 1);
                else { kept.Add(Id(real.Type, real.Grade)); changed++; }
            }
            gear.SocketedGems.Clear();
            gear.SocketedGems.AddRange(kept);
        }
        return changed;
    }
}
