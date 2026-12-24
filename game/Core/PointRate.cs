using System.Globalization;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>
/// Hệ số chung cho chân khí, danh vọng và các loại điểm tích lũy, cố ý khác map gốc để đỡ phải cày (người dùng duyệt).
/// Mốc, giá đổi và trần giữ nguyên. <see cref="EventItemRules.GiveChanKhi"/>, <see cref="RepeatableQuestEnv.GiveDanhVong"/> và
/// <see cref="ProgressionState.EarnPoint"/> tự nhân; luật và dữ liệu vẫn giữ số gốc, chỗ hiển thị gọi <see cref="Of(long)"/>.
/// Dùng điểm này đổi điểm khác là trả giá, không phải kiếm, nên không nhân.
/// </summary>
public static partial class PointRate
{
    public const int Multiplier = 2;

    /// <summary>Số thật sự nhận được từ một mức thưởng gốc.</summary>
    public static long Of(long baseAmount) => baseAmount > long.MaxValue / Multiplier ? long.MaxValue : baseAmount * Multiplier;

    public static int Of(int baseAmount) => (int)Math.Min(int.MaxValue, (long)baseAmount * Multiplier);

    /// <summary>
    /// Hệ số của một loại điểm theo khóa của <see cref="ProgressionState.AddPoint"/>. Điểm Mộc Nhân không nhân vì giá đổi
    /// của nó đã giảm một nửa; hoạt bát, ngân quỹ và các loại đếm như vật phẩm cũng giữ nguyên.
    /// </summary>
    public static int For(string key) => key switch
    {
        "su_mon" => SuMonRules.EarnRate,
        "tang_kiem" or "tu_quang" or "cong_trang" or "quan_cong" or "hiep_nghia" or "su_kien" => Multiplier,
        _ => 1,
    };

    /// <summary>Nhân các con số đứng trước tên điểm trong mô tả gốc, kể cả khoảng "A-B". Mức mở rộng Khí Hải và Hiệp Nghĩa Chi Chứng giữ nguyên.</summary>
    public static string InText(string text) => EnergyFormula().Replace(Amount().Replace(text, m =>
        Scale(m.Groups["low"].Value) + (m.Groups["high"].Success ? m.Groups["dash"].Value + Scale(m.Groups["high"].Value) : "") + m.Groups["unit"].Value),
        m => $"{m.Groups["head"].Value}{Scale(m.Groups["low"].Value)} + {Scale(m.Groups["high"].Value)}");

    /// <summary>Sửa mô tả một lần khi nạp dữ liệu. Ô cửa hàng chỉ sửa khi ô đó phát điểm, vì các ô khác ghi giá.</summary>
    internal static void ApplyToDescriptions(ContentDatabase db)
    {
        foreach (var item in db.Items.Values.Distinct<ItemDefinition>(ReferenceEqualityComparer.Instance)) item.Description = InText(item.Description);
        foreach (var option in db.NpcCatalog.MenuOptions.Values) option.Description = InText(option.Description);
        foreach (var slot in db.NpcCatalog.ShopSlots.Values)
            if (GivesPoints(slot)) slot.TooltipBbcode = InText(slot.TooltipBbcode);
    }

    private static bool GivesPoints(NpcShopSlotDef slot) => slot.MatchReward != null || slot.ActivityFlower.Length > 0
        || slot.ActionKind == "military_exchange" || NpcServiceExchange.IsRing(slot.Id) || NpcServiceExchange.IsGift(slot.Id);

    private static string Scale(string number)
    {
        long value = Of(long.Parse(number.Replace(".", ""), CultureInfo.InvariantCulture));
        return number.Contains('.') ? value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') : value.ToString(CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"(?<![\d.,])(?<!Khí Hải thêm )(?<low>\d[\d.]*)(?:(?<dash>[-–])(?<high>\d[\d.]*))?(?<unit>(?: điểm)?(?: tích lũy)? (?:chân khí|danh vọng|công trạng|quân công|hiệp nghĩa(?! chi chứng)|cống hiến bang|sư môn|sự kiện|tử quang|tàng kiếm))", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Amount();

    [GeneratedRegex(@"(?<head>tăng thêm chân khí: )(?<low>\d+) \+ (?<high>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EnergyFormula();
}
