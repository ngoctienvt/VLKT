using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Nguyên liệu của một công thức. Craft = nguyên liệu nghề sống (không rơi thành vật phẩm).</summary>
public sealed record GearMaterial(string Name, int Qty, bool Craft)
{
    public string Text => Qty > 1 ? $"{WikiContext.N(Qty)} {Name}" : Name;
}

/// <summary>Thứ món cũ truyền lại cho món mới khi nâng cấp.</summary>
public enum GearCarry { Nothing, Enhance, EnhanceAndGems }

/// <summary>Cách có một món: NPC, tiền, điểm và nguyên liệu, đọc từ ô cửa hàng hoặc công thức nâng cấp đang chạy.</summary>
public sealed record GearCost(IReadOnlyList<string> NpcUnits, long Gold, string Points, IReadOnlyList<GearMaterial> Materials, GearCarry Carry)
{
    /// <summary>Tên nguyên liệu mà không vật phẩm nào trong game khớp, nên công thức hiện không làm được. Rỗng = làm được.</summary>
    public string Impossible { get; init; } = "";

    /// <summary>"300 vàng, 40.000 tích lũy Tàng Kiếm, Thất Thải Linh Lung, 10 Thiên Thạch Tinh Thạch".</summary>
    public string Text => string.Join(", ", new[] { Gold > 0 ? $"{WikiContext.N(Gold)} vàng" : "", Points }.Concat(Materials.Select(m => m.Text)).Where(s => s.Length > 0));
}

/// <summary>Tra công thức theo mã trang bị (map_equip_N).</summary>
public sealed class GearCosts
{
    /// <summary>Ô cửa hàng cho ra trang bị theo nhánh nên không ghi sẵn món nào (NpcShopLogic.OutputForBranch).</summary>
    private const int TuQuangWeaponSlot = 348, SectWeaponSlot = 747, SectArmorFirstSlot = 668;

    private readonly WikiContext _c;
    private readonly Dictionary<int, NpcShopSlotDef> _bySlotOutput = new();
    private readonly Dictionary<(int From, int To), NpcShopSlotDef> _byUpgrade = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, string> _impossible = new();
    private readonly ILookup<int, string> _npcBySlot, _npcByOption;

    public GearCosts(WikiContext c)
    {
        _c = c;
        var cat = c.Db.NpcCatalog;
        foreach (var s in cat.ShopSlots.Values.OrderBy(s => s.Id))
        {
            if (s.OutputItemId.Length > 0 && c.Db.GearCodeOf(s.OutputItemId) is { } code) _bySlotOutput.TryAdd(code, s);
            foreach (var (from, to) in s.UpgradeTargets)
                if (c.Db.GearCodeOf(from) is { } f && c.Db.GearCodeOf(to) is { } t) _byUpgrade.TryAdd((f, t), s);
        }
        var npcs = cat.NpcsByUnitId.Values;
        _npcByOption = npcs.SelectMany(n => n.MenuOptionIds.Distinct().Select(o => (o, n.UnitId))).ToLookup(x => x.o, x => x.UnitId);
        _npcBySlot = npcs.SelectMany(n => n.DirectShopSlots.Concat(n.MenuOptionIds.SelectMany(o => cat.GetOptionGrid(o, n.UnitId)?.Slots ?? new()))
            .Where(s => s > 0).Distinct().Select(s => (s, n.UnitId))).ToLookup(x => x.s, x => x.UnitId);
    }

    /// <summary>Tên các vòng Bát Quái dùng làm nguyên liệu trang sức Thái Hư.</summary>
    public IEnumerable<string> ThaiHuRings => _c.Db.NpcCatalog.ShopSlots.Values.Where(s => s.UsesThaiHuRings).SelectMany(s => s.ReqMaterials)
        .Select(m => m.Name).Where(n => n.StartsWith("Vòng Thái Hư", StringComparison.Ordinal)).Distinct();

    /// <summary>Món người chơi thật sự nhận được: bản bán ở cửa hàng nếu có (đủ icon), không thì bản gốc theo mã.</summary>
    public ItemDefinition? Item(int code)
        => (_bySlotOutput.TryGetValue(code, out var s) ? _c.Db.Items.GetValueOrDefault(s.OutputItemId) : null) ?? _c.Db.Items.GetValueOrDefault($"map_equip_{code}");

    /// <summary>Công thức nâng món from thành món to; null khi hai món không nối nhau.</summary>
    public GearCost? Upgrade(int from, int to)
    {
        foreach (int option in EventNpcRules.GearUpgradeOptions)
        {
            var r = EventNpcRules.GearUpgradeFor(option)!;
            if (from >= r.FromFirst && from <= r.FromLast && r.ToBase + from - r.FromBase == to) return FromRecipe(r, option);
        }
        if (_byUpgrade.TryGetValue((from, to), out var up)) return FromSlot(up);
        // Ô ghi món cần nâng bằng tên thì không có bảng mã; chỉ nhận khi hai bậc nối nhau đúng món.
        return GearFamilies.Of(to) is { } family && GearFamilies.PreviousOf(family) is { } prev && prev.Contains(from) && to - family.Base == from - prev.Base
            && _bySlotOutput.TryGetValue(to, out var s) ? FromSlot(s) : null;
    }

    /// <summary>Công thức chế tạo hoặc đổi trực tiếp món này; null khi chỉ có từ rơi đồ hay phần thưởng.</summary>
    public GearCost? Craft(int code)
    {
        int slot = code switch
        {
            >= 5413 and <= 5431 => TuQuangWeaponSlot,
            >= 7401 and <= 7419 => SectWeaponSlot,
            >= 7901 and <= 7995 => SectArmorFirstSlot + (code - 7901) % 5,
            _ => 0,
        };
        if ((slot > 0 ? _c.Db.NpcCatalog.GetShopSlot(slot) : null) is { } bySect) return FromSlot(bySect);
        return _bySlotOutput.TryGetValue(code, out var s) ? FromSlot(s) : null;
    }

    private GearCost FromSlot(NpcShopSlotDef s)
    {
        string points = s.PointCost > 0 ? $"{WikiContext.N(s.PointCost)} {PointName(s.PointType)}"
            : s.RequiredSuMonPoints > 0 ? $"cống hiến sư môn đạt {WikiContext.N(s.RequiredSuMonPoints)}" : "";
        return new(_npcBySlot[s.Id].ToList(), s.PriceGold, points,
            s.ReqMaterials.Select(m => new GearMaterial(m.Name, m.Qty, m.ResourceKey.Length > 0)).ToList(), CarryOf(s)) { Impossible = ImpossibleMaterial(s) };
    }

    private string ImpossibleMaterial(NpcShopSlotDef s)
    {
        if (!_impossible.TryGetValue(s.Id, out string? name))
            _impossible[s.Id] = name = s.UsesThaiHuRings ? "" : s.ReqMaterials.FirstOrDefault(m => m.ResourceKey.Length == 0 && !(m.ItemId.Length > 0 && _c.Db.Items.ContainsKey(m.ItemId))
                && !_c.Db.Items.Keys.Any(id => NpcShopLogic.IsMaterialMatch(new ItemInstance { ItemId = id }, m, _c.Db.Items)))?.Name ?? "";
        return name;
    }

    /// <summary>Món này không thể có: công thức của nó hoặc của bậc trước nó thiếu nguyên liệu trong game.</summary>
    public bool Unobtainable(int code)
    {
        if (GearFamilies.Of(code) is not { } f || GearFamilies.PreviousOf(f) is not { } prev) return Craft(code)?.Impossible.Length > 0;
        int from = code - f.Base + prev.Base;
        return Upgrade(from, code)?.Impossible.Length > 0 || Unobtainable(from);
    }

    /// <summary>Cùng điều kiện với NpcShopLogic: món cần nâng khai là nguyên liệu thì bị dùng mất, còn lại luôn giữ cường hóa.</summary>
    private GearCarry CarryOf(NpcShopSlotDef s)
        => s.UpgradeTargets.Count > 0 || s.EligibleRingIds.Count > 0 ? GearCarry.EnhanceAndGems
            : s.ReqEquipmentName.Length == 0 ? GearCarry.Nothing
            : _c.Db.Items.GetValueOrDefault(s.OutputItemId)?.Rank != null ? GearCarry.EnhanceAndGems : GearCarry.Enhance;

    private static string PointName(string type) => type switch
    {
        "tu_quang" => "tích lũy Tử Quang Các", "tang_kiem" => "tích lũy Tàng Kiếm", "cong_trang" => "công trạng",
        _ => NpcShopLogic.PointDisplayName(type),
    };

    private GearCost FromRecipe(EventNpcRules.GearUpgradeRecipe r, int option)
    {
        var mats = r.Materials.Select(m => new GearMaterial(_c.ItemName(m.item), m.qty, false)).ToList();
        if (r.TinhThach > 0) mats.Add(new("Thiên Thạch Tinh Thạch", r.TinhThach, false));
        if (r.OreWood > 0) { mats.Add(new("Vân Mẫu", r.OreWood, true)); mats.Add(new("Đàn Mộc", r.OreWood, true)); }
        return new(_npcByOption[option].ToList(), r.Silver / EventNpcRules.Fh,
            r.TuQuang > 0 ? $"{WikiContext.N(r.TuQuang)} {PointName("tu_quang")}" : "", mats, GearCarry.EnhanceAndGems);
    }
}
