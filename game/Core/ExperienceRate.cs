using System.Globalization;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>
/// Hệ số chung cho mọi nguồn kinh nghiệm nhân vật, cố ý khác map gốc để lên cấp nhanh hơn.
/// <see cref="ProgressionState.AddExp"/> tự nhân; luật và dữ liệu vẫn giữ số gốc, chỗ hiển thị gọi <see cref="Of"/>.
/// </summary>
public static partial class ExperienceRate
{
    public const int Multiplier = 2;

    /// <summary>Kinh nghiệm thật sự nhận được từ một mức thưởng gốc.</summary>
    public static long Of(long baseAmount) => baseAmount * Multiplier;

    /// <summary>Nhân các con số "N kinh nghiệm", "N vạn kinh nghiệm", "A-B vạn kinh nghiệm" trong mô tả gốc. Phần trăm giữ nguyên.</summary>
    public static string InText(string text) => Amount().Replace(text, m =>
        Scale(m.Groups["low"].Value) + (m.Groups["high"].Success ? m.Groups["dash"].Value + Scale(m.Groups["high"].Value) : "") + m.Groups["unit"].Value);

    /// <summary>Sửa mô tả vật phẩm, lựa chọn NPC và ô cửa hàng một lần khi nạp dữ liệu.</summary>
    internal static void ApplyToDescriptions(ContentDatabase db)
    {
        foreach (var item in db.Items.Values.Distinct<ItemDefinition>(ReferenceEqualityComparer.Instance)) item.Description = InText(item.Description);
        foreach (var option in db.NpcCatalog.MenuOptions.Values) option.Description = InText(option.Description);
        foreach (var slot in db.NpcCatalog.ShopSlots.Values) slot.TooltipBbcode = InText(slot.TooltipBbcode);
    }

    private static string Scale(string number)
    {
        long value = Of(long.Parse(number.Replace(".", ""), CultureInfo.InvariantCulture));
        return number.Contains('.') ? value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') : value.ToString(CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"(?<![\d.,])(?<low>\d[\d.]*)(?:(?<dash>[-–])(?<high>\d[\d.]*))?(?<unit>( vạn)? kinh nghiệm)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Amount();
}
