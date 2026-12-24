using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Một nguyên liệu của lần nâng cấp kế tiếp: số đang có trong túi, số cần và nơi kiếm.</summary>
public sealed record KimXaMaterial(string Name, int Have, int Need, string Sources);

/// <summary>Lần nâng cấp kế tiếp của một món Kim Xà ở Mạc Tam.</summary>
public sealed record KimXaNextTier(int Tier, int Gold, IReadOnlyList<KimXaMaterial> Materials);

/// <summary>Món Kim Xà cần gì để lên cấp tiếp theo và kiếm ở đâu. Giá đọc từ luật của Mạc Tam, nơi kiếm tra từ <see cref="GearBook"/>.</summary>
public sealed class KimXaUpgradeGuide
{
    private const int MaxSources = 3;
    private readonly ContentDatabase _db;
    private readonly GearBook _book;

    public KimXaUpgradeGuide(WikiContext c)
    {
        _db = c.Db;
        _book = WikiBuilder.BuildSources(c);
    }

    /// <summary>Null khi ô này không phải Kim Xà hoặc món đã đạt cấp cao nhất. Món chưa luyện thì trả về cấp 1.</summary>
    public KimXaNextTier? Next(ProgressionState state, Inventory bag, EquipSlot slot)
    {
        int part = KimXaSlots.PartFor(slot);
        if (part < 0) return null;
        // Ba hệ cùng giá nên lấy luật của hệ nào cũng được.
        var rule = _db.NpcCatalog.ShopSlots.Values.Select(s => s.KimXa).FirstOrDefault(r => r is { Operation: "upgrade" } && r.Part == part);
        if (rule?.Quote(state) is not { } cost) return null;
        return new(state.KimXa[part].Tier + 1, cost.Gold, cost.Materials.Select(m =>
        {
            string name = _db.Items[m.Key].Name;
            return new KimXaMaterial(name, bag.Bag.Where(i => i.ItemId == m.Key).Sum(i => i.Quantity), m.Value, SourceText(name));
        }).ToList());
    }

    private string SourceText(string item)
    {
        var all = _book.SourcesOf(item);
        // Boss phụ bản đã ghi tên phụ bản nên không nhắc lại chính phụ bản đó.
        var from = all.Where(s => !all.Any(o => o.Place.StartsWith(s.PageTitle + ",", StringComparison.Ordinal))).ToList();
        string text = string.Join("; ", from.Take(MaxSources).Select(Describe));
        return from.Count > MaxSources ? $"{text}; và {from.Count - MaxSources} nơi khác" : text;
    }

    private static string Describe(GearSource s)
    {
        if (s.PageId == "grow/enhance") return char.ToUpperInvariant(s.Meta[0]) + s.Meta[1..];
        string meta = s.Meta.Length > 0 ? char.ToLowerInvariant(s.Meta[0]) + s.Meta[1..].Replace(" · ", ", ") : "";
        return s.PageTitle + (s.Place.Length > 0 ? $": {s.Place}" : "") + (meta.Length > 0 ? $" ({meta})" : "");
    }
}
