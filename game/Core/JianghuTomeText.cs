using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VLKT.Core;

/// <summary>Mô tả công năng Mật Tịch Giang Hồ theo đúng cấp, tính từ chính các hàm hiệu lực (tooltip map gốc chỉ ghi số cố định).</summary>
public static class JianghuTomeText
{
    private const string Marker = "Kỹ năng:";

    private static readonly string[] Skills =
    {
        "", "Thái Tổ Trường Quyền", "Thái Tổ Trường Quyền", "Trung Bình Kiếm Pháp", "Khai Sơn Côn Pháp", "Khí Liệu Thuật",
        "Tụ Nguyên Công", "Huyền Thạch Công", "Kim Thiền Công", "Tu La Công", "Ngũ Quỷ Ban Vận Thuật",
        "Thiên Hà Thần Công", "Tử Hà Thần Công", "Triêm Y Thập Bát Điệt", "Bách Thảo Hoàn Thần Thuật", "Ngũ Hành Tụ Thủ Tâm Pháp",
    };

    /// <summary>Phần "Kỹ năng" của tooltip cuốn <paramref name="c8"/> ở cấp <paramref name="level"/>.</summary>
    public static string Body(int c8, int level)
    {
        bool active = JianghuTomeRules.Cooldown(c8) > 0;
        string title = c8 < Skills.Length ? Skills[c8] : JianghuTomeRules.Name(c8);
        string lines = string.Join("\n", Lines(c8, level).Select(l => "- " + l));
        return $"{Marker} [color=#ffff00]{title}[/color]\n\n[color=#ffcc00]{(active ? "Chủ động" : "Hỗ trợ bị động")} (cấp {level})[/color]\n{lines}"
            + (active ? "\n\n[color=#7fff00][ Bấm phím V để thi triển kỹ năng ][/color]" : "");
    }

    public static IReadOnlyList<string> Lines(int c8, int level)
    {
        if (c8 is >= 1 and <= 4)
        {
            var (kind, mult) = JianghuTomeRules.BasicAttackBonus(c8, level, c8 <= 2 ? 1 : 2)!.Value;
            return
            [
                $"Đòn đánh thường gây thêm {Num(mult * 100)}% công kích {(kind == DamageKind.Physical ? "ngoại công" : "nội công")} lên mục tiêu đơn lẻ",
                $"Chỉ tác dụng với tấn công {(c8 <= 2 ? "cận chiến" : "tầm xa")}",
            ];
        }
        var lines = JianghuTomeRules.EquippedModifiers(c8, level).Select(StatLabels.Line).ToList();
        if (JianghuTomeRules.Activate(c8, level, new CombatStats { MaxHp = 100 }, false) is not { } use) return lines;
        if (use.Heal > 0) lines.Add($"Hồi phục {Num(use.Heal)}% sinh lực bản thân");
        if (use.Buff is { } b)
        {
            lines.AddRange(b.Modifiers.Select(StatLabels.Line));
            if (b.DamageNegateChancePct > 0) lines.Add($"Xác suất {Num(b.DamageNegateChancePct)}% hóa giải sát thương nhận vào");
            if (b.TickPaidStat is { } paid)
                lines.Add($"Mỗi {Num(b.TickInterval)} giây tiêu hao {Num(b.TickMpCost)} nội lực để tăng thêm {Num(b.TickPaidStatGain)} {StatLabels.Name(paid).ToLowerInvariant()}");
            lines.Add($"Hiệu quả duy trì {Num(b.Duration)} giây" + (c8 == JianghuTomeRules.LangBaVuBo ? ", thi triển lại để tắt" : ""));
        }
        lines.Add($"Giãn cách {Num(JianghuTomeRules.Cooldown(c8))} giây");
        return lines;
    }

    /// <summary>Tooltip cửa hàng của cuốn cấp 1: giữ phần yêu cầu, thay phần kỹ năng bằng số thật.</summary>
    public static void ApplyToShop(NpcCatalogData catalog)
    {
        for (int c8 = 1; c8 <= 15; c8++)
            if (catalog.GetShopSlot(ShopSlot(c8)) is { } slot && slot.TooltipBbcode.IndexOf(Marker, System.StringComparison.Ordinal) is >= 0 and var cut)
                slot.TooltipBbcode = slot.TooltipBbcode[..cut] + Body(c8, 1);
    }

    public static int ShopSlot(int c8) => c8 <= 5 ? 496 + c8 : c8 <= 15 ? 539 + c8 : 678 + c8;

    private static string Num(double v) => v.ToString("#,##0.##", new CultureInfo("vi-VN"));
}
