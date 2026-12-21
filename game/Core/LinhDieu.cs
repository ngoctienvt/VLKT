using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace VLKT.Core;

/// <summary>Linh Điêu của Thúy Yên Linh Nữ (JASS DM4 cấp, DMJ độ đói khát, QY ngũ hành). Lưu cùng tiến trình nhân vật.</summary>
public sealed class LinhDieuState
{
    /// <summary>Cấp Linh Điêu (DM4 − FD), bắt đầu 1 (VWi(lk,1,0) lúc nhập phái).</summary>
    public int Level { get; set; } = 1;
    /// <summary>Độ đói khát (DMJ − FD), bắt đầu 100, giảm 1 mỗi 180 giây, không chặn trên/dưới.</summary>
    public int Hunger { get; set; } = 100;
    /// <summary>Ngũ hành (QY): 0 Vô, 1 Kim, 2 Mộc, 3 Thủy, 4 Hỏa, 5 Thổ.</summary>
    public int Element { get; set; }
    /// <summary>Đếm giây tới lần giảm độ đói khát kế (DI6), bắt đầu lại mỗi trận như mquh.</summary>
    [JsonIgnore] public int Timer { get; set; }

    public ElementType ElementType => Element is >= 1 and <= 5 ? (ElementType)Element : ElementType.VoHe;
}

/// <summary>Luật Linh Điêu theo JASS: tW6z (tạo), mquh (đói, theo chủ), tjnaw (Mật Quả), eNh9r (quả ngũ hành), VWL, VWH, zw4.</summary>
public static class LinhDieuRules
{
    public const int HungerIntervalSeconds = 180;
    public const int HungerPerFeed = 20;
    /// <summary>Chỉ số JASS vật phẩm: 384..388 Mật Quả cấp 1..5, 389..393 quả ngũ hành Kim..Thổ.</summary>
    public const int MatQuaFirst = 0x180, MatQuaLast = 0x184, ElementFruitFirst = 0x185, ElementFruitLast = 0x189;
    /// <summary>Linh Điêu theo sau chủ, lệch trái 50 wc3 (mquh: facing + 90°); xa hơn 1000 wc3 thì dịch tới chỗ chủ.</summary>
    public const double FollowSide = 50.0 / 64, TeleportRange = 1000.0 / 64;

    /// <summary>DMT[cấp/10].</summary>
    public static readonly string[] UnitByStage =
        { "e00B", "e00B", "e00C", "e00C", "e00D", "e00E", "e00F", "e00G", "e00H", "e00I", "e00I" };

    private static readonly Dictionary<string, (string Name, int Model)> Units = new()
    {
        ["e00B"] = ("Linh Điêu", 0), ["e00C"] = ("Nhất Thải Linh Điêu", 1), ["e00D"] = ("Nhị Thải Linh Điêu", 2),
        ["e00E"] = ("Tam Thải Linh Điêu", 3), ["e00F"] = ("Tứ Thải Linh Điêu", 4), ["e00G"] = ("Ngũ Thải Linh Điêu", 5),
        ["e00H"] = ("Lục Thải Linh Điêu", 6), ["e00I"] = ("Thất Thải Linh Điêu", 7),
    };

    /// <summary>DMy[QY]: tiền tố tên theo ngũ hành.</summary>
    private static readonly string[] ElementPrefix = { "Bạch ", "Tử Kim ", "Thanh Mộc ", "Huyền Sương ", "Hỏa Diễm ", "Thiểm Điện " };
    /// <summary>DMU[QY].</summary>
    private static readonly string[] ElementLabel = { "[Vô]", "[Kim]", "[Mộc]", "[Thủy]", "[Hỏa]", "[Thổ]" };

    public static bool IsUnit(string unitId) => Units.ContainsKey(unitId);
    public static string? GlbFor(string unitId) => Units.TryGetValue(unitId, out var u) ? $"war3mapImported/Tiendieu{u.Model}.glb" : null;
    public const double ModelScale = 0.4;

    /// <summary>Linh tính (DM3 = cấp / 10).</summary>
    public static int Stage(LinhDieuState st) => Math.Clamp(st.Level / 10, 0, UnitByStage.Length - 1);
    public static string UnitId(LinhDieuState st) => UnitByStage[Stage(st)];
    public static string UnitName(LinhDieuState st) => Units[UnitId(st)].Name;
    public static string Title(LinhDieuState st) => ElementPrefix[Math.Clamp(st.Element, 0, 5)] + UnitName(st);

    /// <summary>VWL: công kích nội công và độc sát cộng thêm cho chiêu thức = cấp×30 + (cấp/10)×200, bằng 0 khi đói (≤ 0).</summary>
    public static double Bonus(LinhDieuState st) => st.Hunger <= 0 ? 0 : st.Level * 30 + st.Level / 10 * 200;

    /// <summary>mquh: gọi mỗi giây; đủ 180 giây thì độ đói khát −1. Trả true khi độ đói khát đổi.</summary>
    public static bool Second(LinhDieuState st)
    {
        st.Timer++;
        if (st.Timer < HungerIntervalSeconds) return false;
        st.Timer = 0;
        st.Hunger--;
        return true;
    }

    public static bool CanFeed(int jassItem) => jassItem is >= MatQuaFirst and <= ElementFruitLast;

    /// <summary>
    /// tjnaw / eNh9r: dùng Mật Quả hoặc quả ngũ hành. Luôn +20 độ đói khát. Mật Quả bậc n chỉ tăng cấp khi cấp hiện tại
    /// trong khoảng của bậc (≤20, 21–40, 41–60, 61–80, 81–99). Quả ngũ hành đổi ngũ hành Linh Điêu.
    /// evolved = true khi đổi hình (cấp mới 20, 40, 50, 60, 70, 80, 90).
    /// </summary>
    public static string? Feed(LinhDieuState st, int jassItem, out bool evolved)
    {
        evolved = false;
        if (jassItem is >= ElementFruitFirst and <= ElementFruitLast)
        {
            st.Hunger += HungerPerFeed;
            st.Element = jassItem - ElementFruitFirst + 1;
            return null;
        }
        if (jassItem is < MatQuaFirst or > MatQuaLast) return null;
        int tier = jassItem - MatQuaFirst + 1;
        int c2 = st.Level;
        st.Hunger += HungerPerFeed;
        (int lo, int hi) = tier switch { 1 => (int.MinValue, 20), 2 => (21, 40), 3 => (41, 60), 4 => (61, 80), _ => (81, 99) };
        if (c2 < lo || c2 > hi) return null;
        st.Level = c2 + 1;
        evolved = st.Level is 20 or 40 or 50 or 60 or 70 or 80 or 90;
        return $"Linh đã phục dụng Mật Quả tăng đến cấp độ: {st.Level}";
    }

    /// <summary>Bảng thông tin (zw4).</summary>
    public static string InfoText(LinhDieuState st) =>
        $"Độ đói khát: {st.Hunger}/100\nLinh tính: {st.Level / 10}\nCấp: {st.Level}\nNgũ hành: {ElementLabel[Math.Clamp(st.Element, 0, 5)]}\n\n" +
        $"Tăng thêm công kích nội công và độc sát của chiêu thức: {st.Level * 30 + st.Level / 10 * 200}";

    /// <summary>Nhánh có Linh Điêu: có kỹ năng mang tag "linh_dieu" cùng phái, nhánh (JASS B2 == 17).</summary>
    public static bool HasLinhDieu(CombatEntity e, IReadOnlyDictionary<string, SkillDefinition> skills)
        => skills.Values.Any(sk => sk.SectId == e.SectId && sk.Branch == e.Branch && sk.Tags.Contains("linh_dieu"));
}
