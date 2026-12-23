using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace VLKT.Core.Wiki;

public enum WikiBlockKind { Heading, Text, Facts, List, Entry, GearSet, Evolution }

/// <summary>
/// Một khối nội dung của trang wiki. Chỉ là chữ thuần, không BBCode, để UI tự chọn cách trình bày và ô tìm kiếm đọc được hết.
/// Entry = dòng có icon (chiêu, boss, vật phẩm, NPC...); Link = mã trang mở ra khi bấm; Keywords chỉ dùng để tìm.
/// GearSet = thẻ bộ đồ: Pieces là các món, Facts là chỉ số gom theo nhóm. Evolution = chuỗi bậc trang bị trong Steps.
/// </summary>
public sealed record WikiBlock(WikiBlockKind Kind)
{
    public string Text { get; init; } = "";
    public string Title { get; init; } = "";
    public string Meta { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Link { get; init; } = "";
    public string Keywords { get; init; } = "";
    public IReadOnlyList<(string Label, string Value)> Facts { get; init; } = Array.Empty<(string, string)>();
    public IReadOnlyList<string> Items { get; init; } = Array.Empty<string>();
    public IReadOnlyList<WikiPiece> Pieces { get; init; } = Array.Empty<WikiPiece>();
    public IReadOnlyList<WikiStep> Steps { get; init; } = Array.Empty<WikiStep>();
}

/// <summary>Một món trang bị trong thẻ. Code là mã gốc, dùng để nhận ra món người chơi đang có dù mua hay nhặt.</summary>
public sealed record WikiPiece(int Code, string ItemId, string Name, EquipSlot Slot, string Icon, ItemRarity Rarity, int Level, int ChuyenSinh);

/// <summary>
/// Một bậc trong chuỗi tiến hoá. Upgrade = nâng thẳng từ bậc trước (món cũ biến thành món này), ngược lại là thay bằng món mới.
/// How: cần gì để có bậc này, trống khi chỉ có từ rơi đồ.
/// </summary>
public sealed record WikiStep(string Title, IReadOnlyList<WikiPiece> Pieces, int ChuyenSinh, bool Upgrade, string How, string Link = "");

/// <summary>Một trang wiki. Group gom các trang trong cùng mục (vd. tên phái, loại boss); Subtitle là dòng phụ dưới tên trang.</summary>
public sealed class WikiPage
{
    public string Id { get; }
    public string Category { get; }
    public string Title { get; }
    public string Group { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Icon { get; init; } = "";
    public List<WikiBlock> Blocks { get; } = new();

    public WikiPage(string id, string category, string title) { Id = id; Category = category; Title = title; }

    public WikiPage Heading(string text) => Add(new(WikiBlockKind.Heading) { Text = text });
    public WikiPage Text(string text) => Add(new(WikiBlockKind.Text) { Text = text });
    public WikiPage List(params string[] items) => List((IEnumerable<string>)items);

    public WikiPage List(IEnumerable<string> items)
    {
        var l = items.Where(i => i.Length > 0).ToList();
        return l.Count == 0 ? this : Add(new(WikiBlockKind.List) { Items = l });
    }

    /// <summary>Bảng nhãn / giá trị; dòng có giá trị rỗng được bỏ qua.</summary>
    public WikiPage Facts(params (string Label, string Value)[] facts)
    {
        var l = facts.Where(f => f.Value.Length > 0).ToList();
        return l.Count == 0 ? this : Add(new(WikiBlockKind.Facts) { Facts = l });
    }

    public WikiPage Entry(string icon, string title, string meta = "", string text = "", string link = "", string keywords = "")
        => Add(new(WikiBlockKind.Entry) { Icon = icon, Title = title, Meta = meta, Text = text, Link = link, Keywords = keywords });

    /// <summary>Thẻ bộ đồ: hàng icon các món, thuộc tính bộ (bonuses) và chỉ số gom theo nhóm (stats).</summary>
    public WikiPage GearSet(string title, string meta, string text, IReadOnlyList<WikiPiece> pieces, IEnumerable<string> bonuses, IEnumerable<(string Label, string Value)> stats, string link = "")
        => pieces.Count == 0 ? this : Add(new(WikiBlockKind.GearSet) { Title = title, Meta = meta, Text = text, Pieces = pieces, Items = bonuses.ToList(), Facts = stats.Where(s => s.Value.Length > 0).ToList(), Link = link });

    public WikiPage Evolution(string title, IReadOnlyList<WikiStep> steps)
        => steps.Count == 0 ? this : Add(new(WikiBlockKind.Evolution) { Title = title, Steps = steps });

    private WikiPage Add(WikiBlock b)
    {
        Blocks.Add(b with
        {
            Text = Clean(b.Text), Title = Clean(b.Title), Meta = Clean(b.Meta),
            Facts = b.Facts.Select(f => (Clean(f.Label), Clean(f.Value))).ToList(), Items = b.Items.Select(Clean).ToList(),
        });
        return this;
    }

    /// <summary>Dữ liệu gốc còn sót mã màu WC3 và khoảng trắng đôi.</summary>
    private static string Clean(string s) => Regex.Replace(StoryQuestRules.StripColor(s), "  +", " ").Trim();
}

/// <summary>Kết quả tìm: Block = -1 khi khớp tên trang, ngược lại là khối cần cuộn tới. Label là chữ hiện trong danh sách.</summary>
public sealed record WikiHit(WikiPage Page, int Block, string Label);

public sealed class WikiBook
{
    private readonly Dictionary<string, WikiPage> _byId;
    private readonly List<(WikiPage Page, int Block, string Label, string Name, string Body)> _index = new();

    public IReadOnlyList<string> Categories { get; }
    public IReadOnlyList<WikiPage> Pages { get; }

    public WikiBook(IReadOnlyList<string> categories, IReadOnlyList<WikiPage> pages)
    {
        Categories = categories;
        Pages = pages;
        _byId = pages.ToDictionary(p => p.Id);
        foreach (var p in pages)
        {
            _index.Add((p, -1, p.Title, ItemSearch.Fold(p.Title), ItemSearch.Fold($"{p.Group} {p.Subtitle}")));
            for (int i = 0; i < p.Blocks.Count; i++)
            {
                var b = p.Blocks[i];
                string body = string.Join(' ', new[] { b.Text, b.Meta, b.Keywords }.Concat(b.Items).Concat(b.Facts.Select(f => $"{f.Label} {f.Value}"))
                    .Concat(b.Pieces.Select(x => x.Name)).Concat(b.Steps.SelectMany(s => s.Pieces.Select(x => x.Name).Append(s.Title).Append(s.How))));
                _index.Add((p, i, b.Title.Length > 0 ? b.Title : p.Title, ItemSearch.Fold(b.Title), ItemSearch.Fold(body)));
            }
        }
    }

    public WikiPage? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>
    /// Tìm không phân biệt hoa thường và dấu. Thứ tự: tên trang, tên mục trong trang, rồi nội dung chứa đúng cụm từ; mỗi trang tối đa một dòng khớp
    /// theo nội dung để một từ thông dụng không lấp hết danh sách.
    /// </summary>
    public IReadOnlyList<WikiHit> Search(string query, int limit = 60)
    {
        var words = ItemSearch.Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return Array.Empty<WikiHit>();
        string phrase = string.Join(' ', words);
        var ranked = new List<(int Rank, WikiHit Hit)>();
        var seen = new HashSet<string>();
        foreach (var e in _index)
        {
            bool inName = words.All(w => e.Name.Contains(w, StringComparison.Ordinal));
            if (inName)
            {
                int rank = (e.Block < 0 ? 0 : 2) + (e.Name.StartsWith(words[0], StringComparison.Ordinal) ? 0 : 1);
                ranked.Add((rank, new(e.Page, e.Block, e.Label)));
            }
            else if (words.All(w => e.Name.Contains(w, StringComparison.Ordinal) || e.Body.Contains(w, StringComparison.Ordinal)))
                ranked.Add((e.Body.Contains(phrase, StringComparison.Ordinal) ? 4 : 5, new(e.Page, e.Block, e.Label)));
        }
        // Từ nằm rải rác trong một đoạn dài chỉ là khớp may rủi: bỏ khi đã có kết quả sát hơn.
        if (ranked.Any(r => r.Rank < 5)) ranked.RemoveAll(r => r.Rank == 5);
        var hits = new List<WikiHit>();
        foreach (var (rank, hit) in ranked.OrderBy(r => r.Rank))
        {
            // Trang đã khớp theo tên thì không cần thêm dòng khớp nội dung của chính nó.
            string key = rank >= 4 ? hit.Page.Id : $"{hit.Page.Id}/{hit.Block}";
            if (rank >= 4 && seen.Contains(hit.Page.Id) || !seen.Add(key)) continue;
            seen.Add(hit.Page.Id);
            hits.Add(hit);
            if (hits.Count >= limit) break;
        }
        return hits;
    }
}
