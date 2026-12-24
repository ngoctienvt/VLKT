namespace VLKT.Core;

/// <summary>Loại vũ khí của map gốc: hai chữ số sau của mã loại trong zpa (601..614), cùng số với CE của từng nhánh.</summary>
public enum WeaponType
{
    None, TrienThu, ThienTruong, Thuong, Cung, Kiem, Cam, But, AmKhi, Con, SongDao, SongTrao, DonDao, LinhChi, Tieu
}

/// <summary>Điều kiện môn phái khi mặc trang bị (zpg): món gắn nhánh phải đúng nhánh, vũ khí phải đúng loại của nhánh (zoU).</summary>
public static class GearWearRules
{
    public const string WrongSect = "Môn phái của bạn không thể sử dụng trang bị này!";

    private const int ThieuLamTucGia = 14;

    // CE[lk] đặt lúc chọn nhánh, theo B2 = 1..19.
    private static readonly WeaponType[] ByBranch =
    {
        WeaponType.TrienThu, WeaponType.ThienTruong, WeaponType.Thuong, WeaponType.Cung, WeaponType.Kiem, WeaponType.Cam,
        WeaponType.Kiem, WeaponType.But, WeaponType.AmKhi, WeaponType.TrienThu, WeaponType.Con, WeaponType.SongDao,
        WeaponType.SongTrao, WeaponType.DonDao, WeaponType.Kiem, WeaponType.LinhChi, WeaponType.Tieu, WeaponType.But, WeaponType.DonDao
    };

    public static WeaponType WeaponOf(int b2) => b2 >= 1 && b2 <= ByBranch.Length ? ByBranch[b2 - 1] : WeaponType.None;

    /// <summary>zoU: Thiếu Lâm Tục Gia dùng được cả đơn đao lẫn côn, các nhánh khác chỉ một loại.</summary>
    public static bool CanUse(int b2, WeaponType type) => type != WeaponType.None
        && (type == WeaponOf(b2) || (b2 == ThieuLamTucGia && type == WeaponType.Con));

    /// <summary>Trang bị không ghi loại vũ khí và không gắn nhánh thì ai cũng mặc được.</summary>
    public static bool Allows(ItemDefinition def, CombatEntity owner)
    {
        if (def.ReqBranch == 0 && def.WeaponType == WeaponType.None) return true;
        // Chưa vào phái thì B2 = 0, không khớp trang bị nào có điều kiện.
        int b2 = owner.SectId.Length == 0 ? 0 : KinhMachCatalog.ResolveWc3SectIndex(owner.SectId, owner.Branch);
        return (def.ReqBranch == 0 || def.ReqBranch == b2)
            && (def.WeaponType == WeaponType.None || CanUse(b2, def.WeaponType));
    }

    /// <summary>Tên hiển thị, trùng chữ với phần mô tả nhánh trong sects.json.</summary>
    public static string Name(WeaponType type) => type switch
    {
        WeaponType.TrienThu => "Triền Thủ", WeaponType.ThienTruong => "Thiền Trượng", WeaponType.Thuong => "Thương", WeaponType.Cung => "Cung",
        WeaponType.Kiem => "Kiếm", WeaponType.Cam => "Cầm", WeaponType.But => "Bút", WeaponType.AmKhi => "Ám Khí", WeaponType.Con => "Côn",
        WeaponType.SongDao => "Song Đao", WeaponType.SongTrao => "Trảo", WeaponType.DonDao => "Đao",
        WeaponType.LinhChi => "Quạt", WeaponType.Tieu => "Sáo", _ => ""
    };
}
