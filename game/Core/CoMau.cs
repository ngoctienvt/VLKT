using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace VLKT.Core;

/// <summary>Các loại Cổ do Cổ Mẫu sinh ra (JASS DIZ[lk*9+i], i = giá trị enum).</summary>
public enum CoKind { Doc = 1, Huong = 2, Thi = 3, Yeu = 4, Tam = 5, Huyen = 6, Co = 7, Linh = 8, VoAnh = 9 }

/// <summary>Cổ Mẫu của Ngũ Độc Cổ Sư: 4 hệ (0..100), độ đói khát và số Cổ đang có. Lưu cùng tiến trình nhân vật.</summary>
public sealed class CoMauState
{
    /// <summary>Độc hệ (DIJ).</summary>
    public int Doc { get; set; }
    /// <summary>Huyết hệ (DIt).</summary>
    public int Huyet { get; set; }
    /// <summary>Linh hệ (DIk).</summary>
    public int Linh { get; set; }
    /// <summary>Sa hệ (DIY).</summary>
    public int Sa { get; set; }
    /// <summary>Độ đói khát (DII), mặc định 100.</summary>
    public int Hunger { get; set; } = CoMauRules.LineageMax;
    /// <summary>Số Cổ theo loại, chỉ số = (int)CoKind (ô 0 bỏ trống).</summary>
    public int[] Counts { get; set; } = new int[10];
    /// <summary>Đếm giây tới lần sinh sản kế (DIv); bắt đầu lại từ 0 mỗi trận như JASS rFmo.</summary>
    [JsonIgnore] public int Timer { get; set; }

    public int Count(CoKind k) => (int)k < Counts.Length ? Counts[(int)k] : 0;

    public void Add(CoKind k, int n)
    {
        if (Counts.Length < 10) { var c = new int[10]; Array.Copy(Counts, c, Counts.Length); Counts = c; }
        Counts[(int)k] = Math.Max(0, Counts[(int)k] + n);
    }

    public int LineageSum => Doc + Huyet + Linh + Sa;
}

/// <summary>Chiêu Cổ Sư tiêu hao Cổ; số lượng theo cấp chính chiêu đó (bqtf/gXj0/...: cấp ≥5 → 2, ≥9 → 3).</summary>
public sealed class CoCostDef
{
    public CoKind Kind { get; set; } = CoKind.Co;
    public int Count { get; set; } = 1;
    /// <summary>Bậc theo cấp chiêu: cấp ≥ MinLevel dùng Count của bậc cao nhất thỏa.</summary>
    public List<CoCostTier> Tiers { get; set; } = new();

    public int CountAt(int level)
    {
        int n = Count;
        foreach (var t in Tiers) if (level >= t.MinLevel) n = t.Count;
        return n;
    }
}

public sealed class CoCostTier
{
    public int MinLevel { get; set; }
    public int Count { get; set; }
}

/// <summary>Bị động nuôi Cổ Mẫu (NDCS ô 2 Dưỡng Cổ Bí Thuật): sinh sản mỗi BaseSeconds + PerLevelSeconds × cấp giây (zwd: 70 − 3L).</summary>
public sealed class CoMauBreederDef
{
    public int BaseSeconds { get; set; } = 70;
    public int PerLevelSeconds { get; set; } = -3;
    public int IntervalAt(int level) => Math.Max(1, BaseSeconds + PerLevelSeconds * level);
}

/// <summary>Luật Cổ Mẫu theo JASS iIu9 (sinh sản), zF4 (cho ăn), zFP (bảng thông tin).</summary>
public static class CoMauRules
{
    public const int LineageMax = 100;
    public const int MinHungerToBreed = 30;
    public const int FeedSlots = 8;
    public const int TramHuyetLien = 216, TieuNhanSamQua = 151, DaiNhanSamQua = 152;

    public static string Name(CoKind k) => k switch
    {
        CoKind.Doc => "Độc Cổ", CoKind.Huong => "Hương Cổ", CoKind.Thi => "Thi Cổ", CoKind.Yeu => "Yêu Cổ",
        CoKind.Tam => "Tàm Cổ", CoKind.Huyen => "Huyễn Cổ", CoKind.Linh => "Linh Cổ", CoKind.VoAnh => "Vô Ảnh Cổ",
        _ => "Cổ",
    };

    public static string NotEnoughMessage(CoKind k) => $"Số lượng {Name(k)} không đủ!";

    /// <summary>Gọi mỗi giây (bộ đếm 1s của rFmo). Đủ chu kỳ thì sinh sản nếu độ đói khát ≥ 30.</summary>
    public static void Second(CoMauState st, int intervalSeconds, Random rng, List<string> say, bool kingBreed = false)
    {
        st.Timer++;
        if (st.Timer < intervalSeconds) return;
        st.Timer = 0;
        if (st.Hunger < MinHungerToBreed) { say.Add("Độ đói khát của Cổ Mẫu thấp hơn 30, không thể sinh sản!"); return; }
        Breed(st, rng, say, kingBreed);
    }

    /// <summary>Một lần sinh sản (iIu9). kingBreed = yếu quyết Dưỡng Cổ cao cấp (uO ô 2): tổng 4 hệ 400 → Cổ Thần
    /// (+4 mỗi loại trong 6 loại, +4 Cổ), ≥ 300 → Kim Cổ Vương (+5 cho 3 loại ngẫu nhiên, +2 Cổ), thay cho phần sinh theo hệ.</summary>
    public static void Breed(CoMauState st, Random rng, List<string> say, bool kingBreed = false)
    {
        st.Hunger--;
        int sum = st.LineageSum;
        int q9 = sum / 32 + 4;
        bool king = false;
        if (kingBreed && sum == 4 * LineageMax)
        {
            q9 += 4; king = true;
            for (var k = CoKind.Doc; k <= CoKind.Huyen; k++) st.Add(k, 4);
            say.Add("Cổ Mẫu đã sinh ra 4 Độc Cổ, Hương Cổ, Thi Cổ, Yêu Cổ, Tàm Cổ, Huyễn Cổ");
        }
        else if (kingBreed && sum >= 300)
        {
            q9 += 2; king = true;
            var a = (CoKind)rng.Next(1, 3); var b = (CoKind)rng.Next(3, 5); var c = (CoKind)rng.Next(5, 7);
            st.Add(a, 5); st.Add(b, 5); st.Add(c, 5);
            say.Add($"Cổ Mẫu đã sinh ra 5 {Name(a)}, {Name(b)}, {Name(c)}");
        }
        st.Add(CoKind.Co, q9);
        say.Add($"Cổ Mẫu đã sinh ra {q9} Cổ");

        void Give(CoKind k, int n) { st.Add(k, n); say.Add($"Cổ Mẫu đã sinh ra {n} {Name(k)}"); }
        CoKind Pick(CoKind a, CoKind b) => rng.Next(1, 3) == 1 ? a : b;
        if (king) { Specials(); return; }

        int max = Math.Max(Math.Max(st.Doc, st.Huyet), Math.Max(st.Linh, st.Sa));
        if (max != 0 && max == st.Doc && st.Doc >= 20) Give(CoKind.Doc, st.Doc / 20);
        else if (max != 0 && max == st.Huyet && st.Huyet >= 20) Give(CoKind.Thi, st.Huyet / 20);
        else if (max != 0 && max == st.Linh && st.Linh >= 20) Give(CoKind.Huong, st.Linh / 20);
        else if (max != 0 && max == st.Sa && st.Sa >= 20) Give(CoKind.Yeu, st.Sa / 20);

        if (st.Doc == st.Huyet && st.Doc >= 20) Give(CoKind.Tam, st.Doc / 20);
        else if (st.Linh == st.Sa && st.Linh >= 20) Give(CoKind.Huyen, st.Linh / 20);
        else if (st.Linh == st.Doc && st.Linh >= 20) Give(Pick(CoKind.Doc, CoKind.Huong), st.Linh / 20);
        else if (st.Doc == st.Sa && st.Doc >= 20) Give(Pick(CoKind.Doc, CoKind.Yeu), st.Doc / 20);
        else if (st.Huyet == st.Sa && st.Sa >= 20) Give(Pick(CoKind.Thi, CoKind.Yeu), st.Sa / 20);

        Specials();

        void Specials()
        {
            if (st.Linh == LineageMax) Give(CoKind.Linh, 1);
            if (st.Sa == LineageMax) Give(CoKind.VoAnh, 1);
        }
    }

    public static bool CanFeed(int jassItem) => CoMauData.Feed.ContainsKey(jassItem);

    /// <summary>Cho Cổ Mẫu ăn một vật phẩm (một lượt của zF4).</summary>
    /// <param name="keepLossChancePct">zFI (uO Dưỡng Cổ ô 2): mỗi hệ bị giảm lăn (0–100) &lt; tỉ lệ này thì không giảm.</param>
    public static void FeedOne(CoMauState st, int jassItem, double keepLossChancePct = 0, Random? rng = null)
    {
        if (!CoMauData.Feed.TryGetValue(jassItem, out var d)) return;
        int Keep(int delta) => delta < 0 && keepLossChancePct > 0 && (rng ?? Random.Shared).NextDouble() * 100 < keepLossChancePct ? 0 : delta;
        int dd = Keep(d.Doc), dh = Keep(d.Huyet), dl = Keep(d.Linh), ds = Keep(d.Sa);
        st.Doc = Shift(st.Doc, dd);
        st.Huyet = Shift(st.Huyet, dh);
        st.Linh = Shift(st.Linh, dl);
        st.Sa = Shift(st.Sa, ds);
        int gain = HungerGain(jassItem);
        if (st.Hunger + gain > LineageMax) gain = LineageMax - st.Hunger;
        if (st.Hunger < LineageMax) st.Hunger += gain;
    }

    public static int HungerGain(int jassItem) => jassItem switch { TramHuyetLien => 12, TieuNhanSamQua => 3, DaiNhanSamQua => 5, _ => 1 };

    // zF4: âm quá 0 thì bỏ cả lượng đổi; vượt 100 thì chặn ở 100.
    private static int Shift(int cur, int delta) => Math.Min(LineageMax, cur + delta < 0 ? cur : cur + delta);

    public static string LineageText(CoMauState st) =>
        $"Độc hệ: {st.Doc}/100\nHuyết hệ: {st.Huyet}/100\nLinh hệ: {st.Linh}/100\nSa hệ: {st.Sa}/100";

    /// <summary>Thông báo sau khi cho ăn (cuối zF4).</summary>
    public static string FeedReport(CoMauState st) => $"[ Cổ Hệ ] {LineageText(st)}\nĐộ đói khát: {st.Hunger}";

    /// <summary>Tên Cổ Mẫu theo hệ (zFP oK).</summary>
    public static string Title(CoMauState st, bool uo2 = false) => Look(st, uo2).Title;

    /// <summary>
    /// zFP: tên (oK) và chân dung (pM = VLKT_Data\\CoMau_*.blp → khóa không đuôi). uO ô 2: tổng hệ 400 → Cổ Thần, ≥ 300 → Kim Cổ Vương.
    /// </summary>
    public static (string Title, string Portrait) Look(CoMauState st, bool uo2 = false)
    {
        if (uo2 && st.LineageSum == 400) return ("Cổ Thần", "CoMau_cothan");
        if (uo2 && st.LineageSum >= 300) return ("Kim Cổ Vương", "CoMau_kimcovuong");
        (string, string) r = ("Cổ Mẫu", "CoMau_0");
        int max = Math.Max(Math.Max(st.Doc, st.Huyet), Math.Max(st.Linh, st.Sa));
        static (string, string) Tier(int lu, string key, string a, string b, string c) =>
            lu >= 4 ? (a, $"CoMau_{key}3") : lu >= 2 ? (b, $"CoMau_{key}2") : (c, $"CoMau_{key}1");
        if (max != 0 && max == st.Doc && st.Doc >= 20) r = Tier(st.Doc / 20, "doc", "Độc Thanh Cổ Mẫu", "Trạm Thanh Cổ Mẫu", "Thanh Cổ Mẫu");
        else if (max != 0 && max == st.Huyet && st.Huyet >= 20) r = Tier(st.Huyet / 20, "huyet", "Dương Xích Cổ Mẫu", "Chu Xích Cổ Mẫu", "Xích Cổ Mẫu");
        else if (max != 0 && max == st.Linh && st.Linh >= 20) r = Tier(st.Linh / 20, "linh", "Âm Tử Cổ Mẫu", "Linh Tử Cổ Mẫu", "Tử Cổ Mẫu");
        else if (max != 0 && max == st.Sa && st.Sa >= 20) r = Tier(st.Sa / 20, "ma", "Cực Bạch Cổ Mẫu", "Ma Bạch Cổ Mẫu", "Bạch Cổ Mẫu");

        static (string, string)? Pair(int lu, string key, string big, string small) =>
            lu >= 5 ? (big, $"CoMau_{key}2") : lu >= 3 ? (small, $"CoMau_{key}1") : null;
        (string, string)? p = null;
        if (st.Doc == st.Huyet && st.Doc >= 20) p = Pair(st.Doc / 20, "huyetdoc", "Đại Huyết Tôn Cổ Mẫu", "Tiểu Huyết Vương Cổ Mẫu");
        else if (st.Linh == st.Sa && st.Linh >= 20) p = Pair(st.Linh / 20, "linhma", "Đại Ma Tôn Cổ Mẫu", "Tiểu Ma Vương Cổ Mẫu");
        else if (st.Linh == st.Doc && st.Linh >= 20) p = Pair(st.Linh / 20, "doclinh", "Đại Linh Tôn Cổ Mẫu", "Tiểu Linh Vương Cổ Mẫu");
        else if (st.Doc == st.Sa && st.Doc >= 20) p = Pair(st.Doc / 20, "madoc", "Đại Độc Tôn Cổ Mẫu", "Tiểu Độc Vương Cổ Mẫu");
        else if (st.Huyet == st.Sa && st.Sa >= 20) p = Pair(st.Sa / 20, "huyetma", "Hắc Cổ Ma Cổ Mẫu", "Địa Ma Sát Cổ Mẫu");
        return p ?? r;
    }

    /// <summary>Dòng "Mỗi N giây sinh sản: ..." của zFP.</summary>
    public static string BreedLine(CoMauState st, int intervalSeconds, bool uo2 = false)
    {
        int sum = st.LineageSum;
        if (uo2 && sum >= 300)
        {
            // zFP: Dưỡng Cổ cao cấp thay phần sinh theo hệ bằng Cổ Thần / Kim Cổ Vương.
            var king = new List<string> { sum == 4 * LineageMax
                ? $"{sum / 32 + 8} Cổ, 4 cổ tất cả loại Độc, Hương, Thi, Yêu, Tàm, Huyễn"
                : $"{sum / 32 + 6} Cổ, 5 cổ ngẫu nhiên 3 loại Độc, Hương, Thi, Yêu, Tàm, Huyễn" };
            if (st.Linh == LineageMax) king.Add("1 Linh Cổ");
            if (st.Sa == LineageMax) king.Add("1 Vô Ảnh Cổ");
            return $"Mỗi {intervalSeconds} giây sinh sản: {string.Join(", ", king)}";
        }
        var parts = new List<string> { $"{sum / 32 + 4} Cổ" };
        int max = Math.Max(Math.Max(st.Doc, st.Huyet), Math.Max(st.Linh, st.Sa));
        if (max != 0 && max == st.Doc && st.Doc >= 20) parts.Add($"{st.Doc / 20} Độc Cổ");
        else if (max != 0 && max == st.Huyet && st.Huyet >= 20) parts.Add($"{st.Huyet / 20} Thi Cổ");
        else if (max != 0 && max == st.Linh && st.Linh >= 20) parts.Add($"{st.Linh / 20} Hương Cổ");
        else if (max != 0 && max == st.Sa && st.Sa >= 20) parts.Add($"{st.Sa / 20} Yêu Cổ");
        if (st.Doc == st.Huyet && st.Doc >= 20) parts.Add($"{st.Doc / 20} Tàm Cổ");
        else if (st.Linh == st.Sa && st.Linh >= 20) parts.Add($"{st.Linh / 20} Huyễn Cổ");
        else if (st.Linh == st.Doc && st.Linh >= 20) parts.Add($"{st.Linh / 20} Độc Cổ hoặc Hương Cổ");
        else if (st.Doc == st.Sa && st.Doc >= 20) parts.Add($"{st.Doc / 20} Độc Cổ hoặc Yêu Cổ");
        else if (st.Huyet == st.Sa && st.Sa >= 20) parts.Add($"{st.Sa / 20} Thi Cổ hoặc Yêu Cổ");
        if (st.Linh == LineageMax) parts.Add("1 Linh Cổ");
        if (st.Sa == LineageMax) parts.Add("1 Vô Ảnh Cổ");
        return $"Mỗi {intervalSeconds} giây sinh sản: {string.Join(", ", parts)}";
    }

    public static readonly CoKind[] DisplayOrder =
        { CoKind.Co, CoKind.Doc, CoKind.Huong, CoKind.Thi, CoKind.Yeu, CoKind.Tam, CoKind.Huyen, CoKind.Linh, CoKind.VoAnh };

    public static string CountsText(CoMauState st) => string.Join("\n", DisplayOrder.Select(k => $"- {Name(k)}: {st.Count(k)}"));

    /// <summary>Nhánh có Cổ Mẫu (bảng cho ăn z_r chỉ mở cho nhánh này): có kỹ năng CoMauBreeder cùng phái, nhánh.</summary>
    public static bool HasCoMau(CombatEntity e, IReadOnlyDictionary<string, SkillDefinition> skills)
        => skills.Values.Any(sk => sk.CoMauBreeder != null && sk.SectId == e.SectId && sk.Branch == e.Branch);

    /// <summary>Cho ăn tối đa 8 vật phẩm (mỗi mục 1 cái). itemToJass: id runtime → chỉ số JASS; take: bỏ 1 cái khỏi túi.</summary>
    public static string FeedMany(CoMauState st, IReadOnlyList<string> itemIds, Func<string, int?> itemToJass, Func<string, bool> take,
        double keepLossChancePct = 0, Random? rng = null)
    {
        int fed = 0;
        foreach (var id in itemIds.Take(FeedSlots))
        {
            if (itemToJass(id) is not { } j || !CanFeed(j)) continue;
            if (!take(id)) continue;
            FeedOne(st, j, keepLossChancePct, rng);
            fed++;
        }
        return fed == 0 ? "Không có vật phẩm nào Cổ Mẫu ăn được." : FeedReport(st);
    }

    /// <summary>Chu kỳ sinh sản của nhân vật: kỹ năng đã học có CoMauBreeder (null nếu không có). iIu9 so DIv với DIM − qd ô 3
    /// (map gốc đọc qd ô 3, không phải ô 2 như mô tả "Rút ngắn thời gian sinh sản").</summary>
    public static int? IntervalFor(CombatEntity e, IReadOnlyDictionary<string, SkillDefinition> skills)
    {
        foreach (var (id, lv) in e.SkillLevels)
            if (lv > 0 && skills.TryGetValue(id, out var sk) && sk.CoMauBreeder is { } b) return Math.Max(1, b.IntervalAt(lv) - e.MatTich.Qd(3));
        return null;
    }

    /// <summary>Dưỡng Cổ cao cấp (uO ô 2): sinh Cổ Thần / Kim Cổ Vương.</summary>
    public static bool KingBreed(CombatEntity e) => e.MatTich.UO(2);

    /// <summary>zFI: tỉ lệ (0–100) giữ hệ không giảm khi cho ăn = qo ô 2 nếu uO ô 2.</summary>
    public static double KeepLossChancePct(CombatEntity e) => e.MatTich.UO(2) ? e.MatTich.Qo(2) : 0;
}
