using System;
using System.Collections.Generic;
using System.Globalization;

namespace VLKT.Core;

/// <summary>
/// Nơi DUY NHẤT đổi id nội bộ (phái, nhánh, khu vực, phụ bản, hệ, ô trang bị) sang tên hiển thị tiếng Việt,
/// và định dạng số kiểu 1.234.567. UI không được in id thô.
/// </summary>
public static class UiTextFormatter
{
    private static readonly CultureInfo Vi = new("vi-VN");

    /// <summary>Tên hiển thị của khu vực (khớp WorldManager.Zones). Id lạ trả về "Vùng chưa rõ", không lộ id.</summary>
    public static readonly IReadOnlyDictionary<string, string> ZoneNames = new Dictionary<string, string>
    {
        ["bien_kinh"] = "Biện Kinh",
        ["ngoai_o_bien_kinh"] = "Ngoại Ô Biện Kinh",
        ["thieu_lam_son"] = "Núi Thiếu Lâm",
        ["mat_that_su_mon"] = "Mật Thất Sư Môn",
        ["tang_kiem_son_trang"] = "Tàng Kiếm Sơn Trang",
        ["thai_hu_huyen_canh"] = "Thái Hư Huyễn Cảnh",
        ["tu_quang_cac"] = "Tử Quang Các",
        ["sat_thu_duong"] = "Sát Thủ Đường",
        ["tan_lang"] = "Tần Lăng",
        ["yen_tiec_long_mon"] = "Yến Tiệc Long Môn",
        ["thien_mon_tran"] = "Thiên Môn Trận",
        ["thu_vien_thach_co"] = "Thư Viện Thạch Cổ",
        ["quy_mon_hoi_lang"] = "Quỷ Môn Hồi Lang",
        ["luong_son_bac"] = "Lương Sơn Bạc",
        ["nhat_pham_duong"] = "Tây Hạ Nhất Phẩm Đường",
        ["quang_minh_dinh"] = "Quang Minh Đỉnh",
        ["cuu_tang_yeu_thap"] = "Cửu Tầng Yêu Tháp",
        ["toan_map"] = "Toàn Bản Đồ",
        ["world"] = "Thế Giới Mở",
    };

    public static string Number(long value) => value.ToString("#,##0", Vi);

    public static string Percent(double fraction, int decimals = 1)
        => (fraction * 100.0).ToString("F" + decimals, Vi) + "%";

    public static string Zone(string id)
        => ZoneNames.TryGetValue(id ?? "", out var n) ? n : "Vùng chưa rõ";

    public static string Sect(ContentDatabase c, string id)
        => c.Sects.TryGetValue(id ?? "", out var s) && !string.IsNullOrWhiteSpace(s.Name) ? s.Name : "Môn phái chưa rõ";

    public static string Branch(ContentDatabase c, string sectId, string branchId)
    {
        if (c.Sects.TryGetValue(sectId ?? "", out var s))
        {
            var b = s.Branches.Find(x => x.Id == branchId);
            if (b != null && !string.IsNullOrWhiteSpace(b.Name)) return b.Name;
        }
        return "Nhánh chưa rõ";
    }

    public static string Dungeon(ContentDatabase c, string id)
        => c.Dungeons.TryGetValue(id ?? "", out var d) && !string.IsNullOrWhiteSpace(d.Name) ? d.Name : "Phụ bản chưa rõ";

    public static string Element(ElementType e) => e switch
    {
        ElementType.Kim => "Kim",
        ElementType.Moc => "Mộc",
        ElementType.Thuy => "Thủy",
        ElementType.Hoa => "Hỏa",
        ElementType.Tho => "Thổ",
        ElementType.AmHe => "Âm",
        ElementType.QuangHe => "Quang",
        _ => "Vô hệ",
    };

    public static string Slot(EquipSlot s) => s switch
    {
        EquipSlot.Weapon => "Vũ khí",
        EquipSlot.Helm => "Nón",
        EquipSlot.Armor => "Áo",
        EquipSlot.Pants => "Quần",
        EquipSlot.Ring1 => "Ngọc bội 1",
        EquipSlot.Ring2 => "Ngọc bội 2",
        EquipSlot.KimXaCloak => "Kim Xà Áo Choàng",
        EquipSlot.KimXaBoots => "Kim Xà Giày",
        EquipSlot.KimXaBadge => "Kim Xà Huy Chương",
        EquipSlot.Mount => "Thú cưỡi",
        EquipSlot.Book => "Mật tịch",
        _ => "Không mặc được",
    };

    public static string Rarity(ItemRarity r) => r switch
    {
        ItemRarity.Green => "Xanh lá",
        ItemRarity.Blue => "Xanh lam",
        ItemRarity.Purple => "Tím",
        ItemRarity.Gold => "Hoàng Kim",
        ItemRarity.Platinum => "Bạch Kim",
        _ => "Thường",
    };

    /// <summary>"Cấp 60" hoặc "Cấp 60 • CS2".</summary>
    public static string LevelReq(int level, int chuyenSinh)
        => chuyenSinh > 0 ? $"Cấp {level} • CS{chuyenSinh}" : $"Cấp {level}";

    public static string Duration(double seconds)
    {
        int s = (int)Math.Max(0, seconds);
        return $"{s / 60:D2}:{s % 60:D2}";
    }
}
