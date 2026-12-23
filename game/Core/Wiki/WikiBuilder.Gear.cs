using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Trang bị: mỗi dòng một trang gồm chuỗi nâng cấp, từng bộ và nơi kiếm nguyên liệu.</summary>
public static partial class WikiBuilder
{
    private static string LineId(string line) => "gear/" + line;

    private static IEnumerable<WikiPage> GearPages(WikiContext c, GearBook g)
    {
        var overview = new WikiPage("gear", Gear, "Các dòng trang bị") { Subtitle = "Dòng nào nâng lên được, dòng nào phải thay" };
        overview.Text("Mặc đủ 2 hoặc 3 món cùng bộ (nón, áo, quần) thì bật thêm thuộc tính bộ. Riêng bộ môn phái tính cả vũ khí, nhẫn và ngọc bội. " +
                "Rê chuột vào từng món để xem chỉ số và so với món đang mặc.")
            .Heading("Nâng cấp hay thay mới").List(
                "Mũi tên \"nâng\": món cũ biến thành món mới, giữ nguyên cường hóa. Cứ cường hóa món cũ, không phí.",
                "Mũi tên \"thay\": phải làm món mới từ đầu, đồ đã cường hóa trên món cũ không đi theo.",
                "Bộ môn phái chỉ nâng được từ vũ khí Hoàng Kim lên vũ khí Trấn Phái, các bậc khác đều là thay mới.")
            .Heading("Chọn dòng");
        var pages = new List<WikiPage>();
        foreach (var line in GearFamilies.Lines)
        {
            var page = LinePage(c, g, line);
            pages.Add(page);
            var families = GearFamilies.All.Where(f => f.Line == line.Id).ToList();
            var cs = families.SelectMany(f => g.Pieces(f.CodesFor(1))).Select(p => p.ChuyenSinh).ToList();
            overview.Entry(page.Icon, line.Name, $"{Span(cs.Min(), cs.Max())} · {families.Count} bậc", line.Intro, page.Id);
        }
        overview.Entry("", "Bộ môn phái và build từng nhánh", "Cấp 50 đến chuyển sinh 10 · 5 bậc", "Mỗi nhánh có bộ riêng, xem ở trang build của nhánh đó.", "build");
        yield return overview;
        foreach (var p in pages) yield return p;
    }

    private static string Span(int from, int to) => from == to ? RebirthText(from) : from == 0 ? $"Chưa chuyển sinh đến chuyển sinh {to}" : $"Chuyển sinh {from} đến {to}";
    private static string RebirthText(int cs) => cs == 0 ? "Chưa chuyển sinh" : $"Chuyển sinh {cs}";

    private static WikiPage LinePage(WikiContext c, GearBook g, GearLine line)
    {
        var families = GearFamilies.All.Where(f => f.Line == line.Id).ToList();
        var p = new WikiPage(LineId(line.Id), Gear, line.Name)
        {
            Subtitle = string.Join(", ", families.Select(f => f.Name).Take(4)) + (families.Count > 4 ? "..." : ""),
            Icon = families.SelectMany(f => g.Pieces(f.CodesFor(1))).FirstOrDefault(x => x.Icon.Length > 0)?.Icon ?? "",
        };
        p.Text(line.Intro);
        var npcs = families.SelectMany(f => f.CodesFor(1)).Select(g.CostOf).OfType<GearCost>().SelectMany(k => k.NpcUnits).Distinct().ToList();
        p.Facts(npcs.Select(n => (g.NpcName(n), c.Where(n, 1) is { Length: > 0 } w ? Cap(w) : "Xem trên bản đồ")).DistinctBy(x => x.Item1).ToArray());

        if (line.Paths.Length > 0) p.Heading("Chuỗi tiến hoá");
        foreach (var path in line.Paths)
            p.Evolution($"{GearFamilies.Get(path[0]).Name} lên {GearFamilies.Get(path[^1]).Name}", g.Steps(path));

        p.Heading("Từng bậc");
        foreach (var f in families) AddFamily(p, g, f);
        AddMaterials(p, g, families.SelectMany(f => f.CodesFor(1)).Select(g.CostOf).OfType<GearCost>());
        return p;
    }

    private static void AddFamily(WikiPage p, GearBook g, GearFamily f)
    {
        bool weaponsOnly = f.WeaponOffset == 0 && f.Weapons != GearWeapons.None;
        var codes = weaponsOnly ? Enumerable.Range(f.Base + 1, f.Count).ToList() : GearBook.PlainCodes(f).ToList();
        var pieces = g.Pieces(codes);
        var prev = GearFamilies.PreviousOf(f);
        // Ô có quá nhiều loại (18 vũ khí, 8 nhẫn) thì mỗi loại một kiểu, cộng lại sẽ ra đặc trưng sai.
        var typical = codes.GroupBy(code => g.Costs.Item(code)?.Slot).Where(x => x.Count() <= 4).SelectMany(x => x).ToList();
        var text = new List<string>();
        if (typical.Count > 0) text.Add($"Đặc trưng: {g.TraitsOf(typical)}.");
        var cost = g.CostLines(f.CodesFor(1), g.CostOf);
        if (cost.Count > 0) text.Add((prev == null ? "Cần: " : $"Nâng từ {prev.Name}: ") + string.Join("; ", cost) + ".");
        else if (FoundAt(g, f) is { Length: > 0 } found) text.Add(found);
        if (f.CodesFor(1).Any(g.Costs.Unobtainable))
        {
            string missing = f.CodesFor(1).Select(g.CostOf).FirstOrDefault(k => k?.Impossible.Length > 0)?.Impossible ?? "";
            text.Add(missing.Length > 0 ? $"Hiện chưa làm được: NPC đòi nguyên liệu {missing} nhưng không vật phẩm nào trong game khớp tên đó." : $"Hiện chưa làm được vì chưa có {prev!.Name}.");
        }
        if (f.Weapons != GearWeapons.None) text.Add("Vũ khí khác nhau theo nhánh, xem món của bạn ở trang build.");
        if (prev != null && f.CodesFor(1).Select(g.CostOf).Any(k => k?.Carry == GearCarry.Nothing)) text.Add("Món cũ bị dùng làm nguyên liệu nên cường hóa không được giữ.");
        p.GearSet(f.Name, RebirthText(pieces.Max(x => x.ChuyenSinh)), string.Join('\n', text), pieces, g.BonusLines(codes), StatsBySlot(g, codes));
    }

    /// <summary>Bộ không chế tạo được thì ghi nơi nhận: boss rơi, hoặc mốc thưởng.</summary>
    private static string FoundAt(GearBook g, GearFamily f)
    {
        var names = Enumerable.Range(f.Base + 1, f.Count).Select(g.Costs.Item).OfType<ItemDefinition>().Select(i => i.Name).Append(f.Name).Distinct();
        var pages = names.SelectMany(g.SourcesOf).DistinctBy(s => s.PageId).Select(s => s.PageTitle).ToList();
        return pages.Count == 0 ? "" : $"Có ở: {string.Join(", ", pages.Take(6))}{(pages.Count > 6 ? $" và {pages.Count - 6} nơi khác" : "")}.";
    }

    /// <summary>Chỉ số từng ô. Ô có nhiều loại (vd. bốn nón Tử Quang) thì tách phần chung và phần riêng.</summary>
    private static List<(string, string)> StatsBySlot(GearBook g, IEnumerable<int> codes)
    {
        var result = new List<(string, string)>();
        foreach (var slot in codes.Select(g.Costs.Item).OfType<ItemDefinition>().GroupBy(i => i.Slot))
        {
            var variants = slot.Select(i => i.BaseModifiers).ToList();
            var common = variants[0].Where(m => variants.All(v => v.Any(x => x.Stat == m.Stat && x.Value == m.Value))).ToList();
            string line = GearTraits.Line(common);
            var own = variants.Select(v => GearTraits.Line(v.Where(m => !common.Any(x => x.Stat == m.Stat && x.Value == m.Value)))).Where(t => t.Length > 0).Distinct().ToList();
            if (own.Count > 0 && variants.Count <= 6) line += (line.Length > 0 ? ". Chọn một: " : "Chọn một: ") + string.Join(" / ", own);
            result.Add((UiTextFormatter.Slot(slot.Key), line));
        }
        return result;
    }

    private static void AddMaterials(WikiPage p, GearBook g, IEnumerable<GearCost> costs)
    {
        var mats = costs.SelectMany(k => k.Materials).GroupBy(m => m.Name).Select(m => m.First()).ToList();
        if (mats.Count == 0) return;
        p.Heading("Kiếm nguyên liệu ở đâu");
        // Nguyên liệu có cùng nơi kiếm (vd. tám vòng Bát Quái) thì gộp một dòng.
        foreach (var same in mats.Where(m => !m.Craft && g.SourcesOf(m.Name).Count > 0).GroupBy(m => SourceText(g.SourcesOf(m.Name))))
        {
            var link = g.SourcesOf(same.First().Name).FirstOrDefault(s => s.PageId.Length > 0);
            p.Entry("", string.Join(", ", same.Select(m => m.Name)), link != null ? $"Mở trang {link.PageTitle}" : "", same.Key, link?.PageId ?? "");
        }
        var crafts = mats.Where(m => m.Craft).Select(m => m.Name).ToList();
        if (crafts.Count > 0) p.Entry("", "Nguyên liệu nghề sống", "Tự thu thập", string.Join(", ", crafts) + ".", "grow/life");
    }

    private static string SourceText(IReadOnlyList<GearSource> from, int max = 5)
        => string.Join(", ", from.Take(max).Select(s => s.Meta.Length > 0 ? $"{s.PageTitle} ({LowerFirst(s.Meta)})" : s.PageTitle)) + (from.Count > max ? $" và {from.Count - max} nơi khác." : ".");

    private static string LowerFirst(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..];
}
