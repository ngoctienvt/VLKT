using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Một nơi kiếm được vật phẩm: trang wiki của boss, phụ bản, hoạt động hay NPC. Place = chỗ boss xuất hiện hoặc NPC đứng, rỗng khi không rõ.</summary>
public sealed record GearSource(string PageId, string PageTitle, string Meta, string Place = "");

/// <summary>
/// Dùng chung cho trang Trang bị và Build: đổi mã món thành thẻ, dựng từng bậc của chuỗi tiến hoá và tra ngược nơi rơi nguyên liệu
/// từ các trang đã dựng xong (nhờ vậy tỉ lệ rơi luôn khớp với trang boss và phụ bản).
/// </summary>
public sealed class GearBook
{
    private static readonly string[] SourceCategories = { WikiBuilder.Bosses, WikiBuilder.Dungeons, WikiBuilder.Activities, WikiBuilder.Growth };

    private readonly WikiContext _c;
    private readonly Dictionary<string, List<GearSource>> _sources = new();
    private readonly int[] _tagCounts;

    public GearCosts Costs { get; }

    public GearBook(WikiContext c, IEnumerable<WikiPage> pages)
    {
        _c = c;
        Costs = new GearCosts(c);
        foreach (var p in pages.Where(p => SourceCategories.Contains(p.Category)))
            foreach (var b in p.Blocks.Where(b => b.Kind == WikiBlockKind.Entry && b.Link.Length == 0))
            {
                AddSource(b.Title, p, b.Meta);
                if (b.Title.StartsWith("Ngẫu nhiên 1 trong", StringComparison.Ordinal))
                    foreach (string name in b.Text.TrimEnd('.').Split(", ")) AddSource(name, p, b.Meta);
            }
        AddShops(c);
        AddFixed(pages);
        _tagCounts = GearTraits.CountTags(GearFamilies.All.Where(f => f.Weapons != GearWeapons.Shared18).Select(f => ModsOf(PlainCodes(f)))
            .Concat(Enumerable.Range(1, 19).SelectMany(SectGear.TiersOf).Where(t => t.Codes.Length > 1).Select(t => ModsOf(t.Codes))));
    }

    private void AddSource(string item, WikiPage p, string meta)
    {
        if (!_sources.TryGetValue(item, out var l)) _sources[item] = l = new();
        if (l.All(s => s.PageId != p.Id)) l.Add(new(p.Id, p.Title, meta, PlaceOf(p)));
    }

    /// <summary>Câu đầu của mục "Xuất hiện" trên trang boss là nơi đứng; boss phụ bản chỉ giữ tên phụ bản và số ải.</summary>
    private static string PlaceOf(WikiPage p)
        => p.Category == WikiBuilder.Bosses && p.Blocks.FirstOrDefault(b => b.Kind == WikiBlockKind.List)?.Items.FirstOrDefault() is { } at
            ? at.Split(". ")[0].Split(": ")[0].TrimEnd('.') : "";

    /// <summary>Thiên thạch cho người kết liễu boss thế giới; nêu ba boss cho nhiều nhất.</summary>
    private void AddBossStones(string item, int slot)
    {
        var best = _c.Db.WorldBosses.KillRewards.SelectMany(r => r.Value.Stones.Where(s => s.Slot == slot).Select(s => (Name: _c.UnitName(r.Key), s.Max)))
            .Where(b => b.Name.Length > 0).OrderByDescending(b => b.Max).Take(3).Select(b => b.Name).ToList();
        if (best.Count == 0) return;
        if (!_sources.TryGetValue(item, out var l)) _sources[item] = l = new();
        l.Add(new("boss/schedule", "Boss thế giới", $"cho người kết liễu, nhiều nhất ở {string.Join(", ", best)}"));
    }

    /// <summary>Nguồn mà các trang chỉ nhắc trong câu chữ: ghép đá, gói Phúc Lợi, vòng Bát Quái ở Thái Hư, lệnh của boss triệu hồi (MapSummon.AwardOwner).</summary>
    private void AddFixed(IEnumerable<WikiPage> pages)
    {
        void Add(string item, string pageId, string meta) { if (pages.FirstOrDefault(p => p.Id == pageId) is { } p) AddSource(item, p, meta); }
        const string shard = "Mảnh Thiên Thạch", meteor = "Thiên Thạch", stone = "Thiên Thạch Tinh Thạch";
        AddBossStones(shard, 1);
        Add(shard, "act/hoatbat", "thưởng mốc 100 và 200");
        Add(shard, "grow/lichduyet", "gói Phúc Lợi");
        Add(shard, "grow/kytran", "đổi huân chương");
        Add(meteor, "dungeon/quy_mon_hoi_lang", "qua ải 2 đến 6");
        AddBossStones(meteor, 2);
        Add(meteor, "grow/enhance", "ghép từ 5 Mảnh Thiên Thạch");
        Add(meteor, "dungeon/nhat_pham_duong", "bảo rương");
        Add(meteor, "act/hoatbat", "thưởng mốc 300, 400 và 600");
        Add(meteor, "grow/lichduyet", "gói Phúc Lợi");
        Add(meteor, "grow/kytran", "đổi huân chương");
        Add(stone, "grow/enhance", "ghép từ Thiên Thạch");
        Add(stone, "grow/lichduyet", "gói Phúc Lợi");
        Add(stone, "grow/kytran", "đổi huân chương");
        Add(_c.ItemName(411), "boss/n0DY", "chắc chắn");
        Add(_c.ItemName(410), "boss/n0E0", "chắc chắn");
        foreach (string ring in Costs.ThaiHuRings) Add(ring, "dungeon/thai_hu", "qua ải");
    }

    /// <summary>Nguyên liệu bán hoặc đổi thẳng ở NPC.</summary>
    private void AddShops(WikiContext c)
    {
        var cat = c.Db.NpcCatalog;
        foreach (var n in cat.NpcsByUnitId.Values)
            foreach (int id in n.DirectShopSlots.Concat(n.MenuOptionIds.SelectMany(o => cat.GetOptionGrid(o, n.UnitId)?.Slots ?? new())).Where(s => s > 0).Distinct())
            {
                if (cat.GetShopSlot(id) is not { OutputItemId.Length: > 0 } slot || c.Db.Items.GetValueOrDefault(slot.OutputItemId) is not { Slot: EquipSlot.None } item) continue;
                if (!_sources.TryGetValue(item.Name, out var l)) _sources[item.Name] = l = new();
                string npc = NpcName(n.UnitId);
                if (l.All(s => s.PageTitle != npc)) l.Add(new("", npc, "bán hoặc đổi", _c.Where(n.UnitId, 1)));
            }
    }

    public string NpcName(string unitId) => _c.UnitName(unitId).Replace("[Chưởng Môn] ", "");

    public IReadOnlyList<GearSource> SourcesOf(string itemName) => _sources.TryGetValue(itemName, out var l) ? l : Array.Empty<GearSource>();

    public WikiPiece? Piece(int code)
        => Costs.Item(code) is { } i ? new(code, i.Id, string.Join(" ", i.Name.Split(" ", StringSplitOptions.RemoveEmptyEntries)), i.Slot, i.IconPath, i.Rarity, i.ReqLevel, i.ReqChuyenSinh) : null;

    public List<WikiPiece> Pieces(IEnumerable<int> codes) => codes.Select(Piece).OfType<WikiPiece>().ToList();

    /// <summary>Các món không phải vũ khí của một bậc.</summary>
    public static IEnumerable<int> PlainCodes(GearFamily f) => f.CodesFor(0);

    /// <summary>Chỉ số các món cộng thuộc tính bộ khi mặc đủ.</summary>
    public List<StatModifier> ModsOf(IEnumerable<int> codes)
    {
        var items = codes.Select(Costs.Item).OfType<ItemDefinition>().ToList();
        return items.SelectMany(i => i.BaseModifiers).Concat(ActiveSets(items).SelectMany(s => s.Mods)).ToList();
    }

    /// <summary>Thuộc tính bộ đang bật với những món này: tên bộ, số món cần và chỉ số.</summary>
    public List<(string Name, int Need, List<StatModifier> Mods)> ActiveSets(IEnumerable<ItemDefinition> items)
        => items.Where(i => i.SetId is { Length: > 0 }).GroupBy(i => i.SetId!).Where(g => _c.Db.Sets.ContainsKey(g.Key))
            .SelectMany(g => _c.Db.Sets[g.Key].PieceBonuses.Where(b => g.Select(i => i.Slot).Distinct().Count() >= b.Key).OrderBy(b => b.Key)
                .Select(b => (g.First().Name, b.Key, b.Value))).ToList();

    public List<string> BonusLines(IEnumerable<int> codes, bool withName = false)
        => ActiveSets(codes.Select(Costs.Item).OfType<ItemDefinition>())
            .Select(s => (withName ? $"{s.Need} món cùng bộ {FamilyNameOf(s.Name, codes)}: " : $"{s.Need} món: ") + GearTraits.Line(s.Mods)).ToList();

    private string FamilyNameOf(string pieceName, IEnumerable<int> codes)
        => codes.FirstOrDefault(c => Costs.Item(c)?.Name == pieceName) is var code && GearFamilies.Of(code) is { } f ? f.Name : "môn phái";

    public string TraitsOf(IEnumerable<int> codes) => GearTraits.Describe(ModsOf(codes), _tagCounts);

    /// <summary>Cần gì để có mỗi món của bậc này, gộp những món cùng giá: "Nón, Áo, Quần: 200 vàng, ...".</summary>
    public List<string> CostLines(IEnumerable<int> codes, Func<int, GearCost?> costOf)
        => codes.Select(c => (Slot: Costs.Item(c)?.Slot ?? EquipSlot.None, Cost: costOf(c))).Where(x => x.Cost != null)
            .GroupBy(x => x.Cost!.Text).Select(g => $"{string.Join(", ", g.Select(x => UiTextFormatter.Slot(x.Slot)).Distinct())}: {g.Key}").ToList();

    /// <summary>Công thức có một món thuộc dòng: nâng từ bậc trước nếu có, không thì chế tạo.</summary>
    public GearCost? CostOf(int code)
        => GearFamilies.Of(code) is { } f && GearFamilies.PreviousOf(f) is { } prev ? Costs.Upgrade(code - f.Base + prev.Base, code) : Costs.Craft(code);

    /// <summary>Chuỗi tiến hoá của một đường nâng cấp. pick lọc món hợp với nhánh, null = chỉ lấy món đại diện từng loại.</summary>
    public List<WikiStep> Steps(string[] path, Func<GearFamily, IEnumerable<int>>? pick = null)
    {
        var steps = new List<WikiStep>();
        foreach (var f in path.Select(GearFamilies.Get))
        {
            var codes = (pick?.Invoke(f) ?? f.CodesFor(1).GroupBy(c => Costs.Item(c)?.Slot).Select(g => g.First())).ToList();
            var pieces = Pieces(codes);
            if (pieces.Count == 0) continue;
            var costs = codes.Select(CostOf).OfType<GearCost>().ToList();
            bool upgrade = steps.Count > 0 && costs.Count > 0 && costs.All(k => k.Carry != GearCarry.Nothing);
            steps.Add(new(f.Name, pieces, pieces.Max(p => p.ChuyenSinh), upgrade, string.Join('\n', CostLines(codes, CostOf)), "gear/" + f.Line));
        }
        return steps;
    }
}
