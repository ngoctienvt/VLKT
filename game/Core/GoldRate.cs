using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace VLKT.Core;

/// <summary>
/// Hệ số chung cho vàng và bạc kiếm được (nhiệm vụ, sự kiện, phụ bản, rương, quái rơi), cố ý khác map gốc để đỡ phải cày (người dùng duyệt).
/// <see cref="RepeatableQuestEnv.GiveBac"/>, <see cref="DropTable.RollDetailed"/> và <see cref="RebirthReward"/> tự nhân; luật và dữ liệu
/// vẫn giữ số gốc, chỗ hiển thị gọi <see cref="Of(long)"/>. Bán đồ, hoàn tiền và đổi vật phẩm lấy tiền là trao đổi nên không nhân
/// (<see cref="RepeatableQuestEnv.ReturnBac"/>).
/// </summary>
public static partial class GoldRate
{
    public const int Multiplier = 4;

    /// <summary>Số thật sự nhận được từ một mức thưởng gốc.</summary>
    public static long Of(long baseAmount) => baseAmount > long.MaxValue / Multiplier ? long.MaxValue : baseAmount * Multiplier;

    public static int Of(int baseAmount) => (int)Math.Min(int.MaxValue, (long)baseAmount * Multiplier);

    /// <summary>Nhân số vàng đứng đầu mục "Phần thưởng" trong mô tả ô nhận thưởng. Giá và yêu cầu giữ nguyên.</summary>
    public static string InText(string text) => RewardGold().Replace(text, m => Of(long.Parse(m.Value, CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture));

    /// <summary>Sửa mô tả một lần khi nạp dữ liệu.</summary>
    internal static void ApplyToDescriptions(ContentDatabase db)
    {
        foreach (var slot in db.NpcCatalog.ShopSlots.Values) slot.TooltipBbcode = InText(slot.TooltipBbcode);
    }

    [GeneratedRegex(@"(?<=Phần thưởng:\[/color\]\n- )\d+(?=\s+vàng)")]
    private static partial Regex RewardGold();
}
