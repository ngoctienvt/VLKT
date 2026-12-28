using System.Globalization;
using System.Text.Json;

namespace VLKT.Core;

/// <summary>Một khoản thưởng để giao diện vẽ thành ô hình.</summary>
/// <param name="Key">Mã vật phẩm, "craft:nghề:cấp", hoặc tên của tiền và điểm.</param>
/// <param name="Dropped">Còn nằm dưới đất, phải nhặt.</param>
/// <param name="IsItem">Chỉ vật phẩm mới hiện thành hình; tiền, kinh nghiệm và điểm chỉ ghi trong khung chat.</param>
public sealed record RewardEntry(string Key, string Name, long Quantity, bool Dropped = false, bool IsItem = true)
{
    public const string CraftPrefix = "craft:";

    [System.Text.Json.Serialization.JsonIgnore]
    public string? CraftIcon => Key.StartsWith(CraftPrefix) && Key.Split(':') is [_, var skill, var tier] && Icons.TryGetValue(skill, out var icon)
        ? $"icons/lifeskill/BTNnguyenlieu_{icon}{tier}.png" : null;

    private static readonly Dictionary<string, string> Icons = new() { ["Eitn"] = "khoang", ["KW7k"] = "go", ["Hz6S"] = "to", ["D2NK"] = "da", ["KjFc"] = "thuoc" };

    /// <summary>Số ngắn cho ô nhỏ: 950, 12,5k, 1,8tr. Luôn làm tròn xuống.</summary>
    public static string Compact(long n)
    {
        static string Short(long value, long unit, string suffix) =>
            (Math.Floor(value * 10.0 / unit) / 10).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + suffix;
        return n >= 1_000_000_000 ? Short(n, 1_000_000_000, "tỷ") : n >= 1_000_000 ? Short(n, 1_000_000, "tr") : n >= 10_000 ? Short(n, 1_000, "k") : n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }

    /// <summary>Danh sách gửi cho giao diện: chỉ gồm vật phẩm.</summary>
    public static string Pack(IEnumerable<RewardEntry> entries) => JsonSerializer.Serialize(entries.Where(e => e.IsItem));
    public static RewardEntry[] Unpack(string json) => json.Length == 0 ? [] : JsonSerializer.Deserialize<RewardEntry[]>(json) ?? [];

    /// <summary>Gộp các món cùng mã.</summary>
    public static IEnumerable<RewardEntry> Merge(IEnumerable<RewardEntry> entries) =>
        entries.GroupBy(e => (e.Key, e.Dropped)).Select(g => g.First() with { Quantity = g.Sum(e => e.Quantity) });
}

/// <summary>
/// Ảnh chụp những gì nhân vật đang có. So hai ảnh trước và sau một việc (hạ boss, trả nhiệm vụ, vượt ải) để biết đã nhận được gì,
/// nên thông báo luôn đủ và đúng dù phần thưởng đi qua nhiều nơi.
/// </summary>
public sealed class RewardLedger
{
    private static readonly (string Label, Func<ProgressionState, long> Read)[] Points =
    {
        ("kinh nghiệm Hoá Cảnh", p => p.HoaCanhExp),
        ("danh vọng", p => p.DanhVong),
        ("cống hiến sư môn", p => p.SuMonPoints),
        ("hiệp nghĩa", p => p.HiepNghia),
        ("công trạng", p => p.CongTrang),
        ("quân công", p => p.QuanCong),
        ("điểm Tàng Kiếm", p => p.TichLuy),
        ("điểm Tử Quang", p => p.TuQuangPoints),
        ("điểm sự kiện", p => p.EventPoints),
        ("điểm Mộc Nhân", p => p.MocNhanPoints),
        ("Ngũ Sắc Chi Tinh", p => p.NguSacChiTinh),
        ("chân khí", p => p.ChanKhi),
        ("điểm Kinh Mạch", p => p.TotalKinhMachPointsEarned),
        ("Huân Chương Anh Hùng", p => p.HeroMedals),
        ("hoạt bát", p => Math.Max(p.TotalHoatBat, p.HoatBat)),
        ("ngân quỹ bang", p => p.GuildFund),
        ("Lệnh Bài Bang Hội", p => p.GuildTokens),
    };

    private readonly long _exp, _silver;
    private readonly long[] _points;
    private readonly Dictionary<string, long> _items = new();

    public RewardLedger(CombatEntity hero, Inventory inventory, ProgressionState progression)
    {
        _exp = TotalExp(hero);
        _silver = inventory.TotalSilverValue;
        _points = Points.Select(x => x.Read(progression)).ToArray();
        foreach (var item in inventory.Bag) Count(item.ItemId, item.Quantity);
        foreach (var item in inventory.Equipped.Values) Count(item.ItemId, item.Quantity);
        foreach (var (id, qty) in inventory.PendingStageRewards) Count(id, qty);
        foreach (var (key, qty) in progression.CraftResources) Count(RewardEntry.CraftPrefix + key, qty);
        for (int type = 1; type <= GemRules.Types; type++)
            for (int grade = 1; grade <= GemRules.MaxGrade; grade++)
                if (GemRules.Stock(progression, type, grade) is > 0 and var stock) Count(GemRules.Id(type, grade), stock);
    }

    private void Count(string id, long qty) => _items[id] = _items.GetValueOrDefault(id) + qty;

    /// <summary>Kinh nghiệm tính từ cấp 1, để lên cấp giữa chừng vẫn ra đúng số đã nhận.</summary>
    private static long TotalExp(CombatEntity hero)
    {
        long total = (long)hero.Exp;
        for (int level = 1; level < hero.Level; level++) total += ProgressionState.ExpRequiredForLevel(level);
        return total;
    }

    /// <summary>Các khoản tăng thêm tính tới <paramref name="after"/>; khoản giảm (nộp vật phẩm, trả tiền) bỏ qua.</summary>
    public List<RewardEntry> EntriesUntil(RewardLedger after, Func<string, string> itemName)
    {
        var gains = new List<RewardEntry>();
        void Add(long amount, string label) { if (amount > 0) gains.Add(new(label, label, amount, IsItem: false)); }

        Add(after._exp - _exp, "kinh nghiệm");
        long silver = after._silver - _silver;
        Add(silver / RepeatableQuestConst.Fh, "vàng");
        Add(silver % RepeatableQuestConst.Fh, "bạc");
        for (int i = 0; i < Points.Length; i++) Add(after._points[i] - _points[i], Points[i].Label);
        foreach (var (id, count) in after._items)
            if (count - _items.GetValueOrDefault(id) is > 0 and var more) gains.Add(new(id, itemName(id), more));
        return gains;
    }

    /// <summary>Như <see cref="EntriesUntil"/>, viết thành chữ cho khung chat.</summary>
    public List<string> GainsUntil(RewardLedger after, Func<string, string> itemName) => Texts(EntriesUntil(after, itemName));

    public static List<string> Texts(IReadOnlyCollection<RewardEntry> entries) =>
        entries.Where(e => !e.IsItem).Select(e => $"+{Number(e.Quantity)} {e.Name}")
            .Concat(ItemList(entries.Where(e => e.IsItem).Select(e => (e.Name, e.Quantity)))).ToList();

    /// <summary>Gộp các món trùng tên: "Thiên Thạch ×3".</summary>
    public static IEnumerable<string> ItemList(IEnumerable<(string Name, long Quantity)> items) => items
        .Where(x => x.Quantity > 0)
        .GroupBy(x => x.Name)
        .Select(g => (g.Key, Total: g.Sum(x => x.Quantity)))
        .Select(x => x.Total > 1 ? $"{x.Key} ×{Number(x.Total)}" : x.Key);

    /// <summary>Dòng báo trong khung chat; rỗng nếu không nhận được gì.</summary>
    public static string Describe(string source, IReadOnlyCollection<string> gains, IReadOnlyCollection<string> onGround)
    {
        if (gains.Count == 0 && onGround.Count == 0) return "";
        string received = gains.Count > 0 ? $"nhận {string.Join(", ", gains)}." : "";
        string dropped = onGround.Count > 0 ? $"Rơi dưới đất, hãy nhặt: {string.Join(", ", onGround)}." : "";
        return $"{source}: {string.Join(" ", new[] { received, dropped }.Where(x => x.Length > 0))}";
    }

    private static string Number(long n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
}

/// <summary>Thao tác nào trên giao diện là nhận thưởng, và gọi nguồn thưởng đó là gì.</summary>
public static class RewardActions
{
    public static string? SourceOf(string kind, string arg) => kind switch
    {
        "npc_talk" or "tanthu_skip" => "Nhiệm vụ",
        "shop_slot" when arg is "36" or "38" => "Nhiệm vụ Dã Tẩu",
        "shop_slot" when arg is "123" or "125" => "Nhiệm vụ Sư Môn",
        "guild_quest" => "Nhiệm vụ Bang Hội",
        "hkh" => "Hiệp Khách Hành",
        "phuc_loi" => "Phúc Lợi",
        "hoat_bat_chest" => "Rương Hoạt Bát",
        "event_npc" or "thanh_hoa" or "yen_tiec" or "tu_linh" => "Sự kiện",
        _ => null,
    };
}
