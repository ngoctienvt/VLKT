namespace VLKT.Core;

/// <summary>Loài đồng hành nở từ Trứng Linh Thú (bảng Ar 1..23 của map gốc); từ 24 trở đi là hình dạng trong <see cref="NgoaiHinhRules"/>.</summary>
public sealed record CompanionSpecies(int Type, string Name, int Attribute, string Model)
{
    /// <summary>Thứ tự căn cốt của bảng Ap: 1 Sức mạnh, 2 Gân cốt, 3 Nội công, 4 Thân pháp.</summary>
    public static readonly string[] AttributeNames = ["", "Sức mạnh", "Gân cốt", "Nội công", "Thân pháp"];

    // Căn cốt theo tooltip ability Brab (PET_STAT), model theo unit của từng loài.
    public static readonly IReadOnlyList<CompanionSpecies> All = new (string Name, int Attribute, string Model)[]
    {
        ("Nguyệt Lượng Thố", 4, "war3mapImported/Boss_nguyetluongbaotho"),
        ("Gấu Lớn", 1, "units/creeps/GrizzlyBear/GrizzlyBear"),
        ("Heo Rừng", 3, "units/creeps/QuillBeast/QuillBeast"),
        ("Ngọc Phong", 3, "war3mapImported/Creep_ngocphong"),
        ("Hổ Vàng", 1, "war3mapImported/Creep_hovang"),
        ("Thương Viên", 4, "war3mapImported/Creep_thuongvien"),
        ("Quạ Đen", 2, "war3mapImported/Creep_quaden"),
        ("Bạch Đầu Điêu", 3, "war3mapImported/Creep_bachdaudieu"),
        ("Hắc Tinh Tinh", 2, "war3mapImported/Creep_hactinhtinh"),
        ("Ngân Hồ", 4, "war3mapImported/cuongthi_mianhholy"),
        ("Tử Dạ Hổ", 1, "war3mapImported/Creep_tudaho"),
        ("Phụng Hoàng", 3, "war3mapImported/Boss_phuonghoang"),
        ("Cự Hống", 1, "war3mapImported/Boss_daongot"),
        ("Mãng Cổ Chu Cáp", 2, "war3mapImported/Boss_mangcochucap"),
        ("Kiếm Hồn", 4, "war3mapImported/Creep_kiemhon"),
        ("Bạch Viên Vương", 1, "war3mapImported/Boss_bachvienvuong"),
        ("Hắc Hùng Vương", 3, "war3mapImported/Boss_cuhungvuong"),
        ("Xích Luyện Xà", 4, "war3mapImported/Boss_huyetlandocxa"),
        ("Bạch Mao Ngưu Vương", 2, "war3mapImported/Boss_bachmaonguuvuong"),
        ("Thanh Long", 1, "war3mapImported/pet_thanhlong"),
        ("Bạch Hổ", 4, "war3mapImported/pet_bachho"),
        ("Huyền Vũ", 2, "war3mapImported/pet_huyenvu"),
        ("Chu Tước", 3, "war3mapImported/pet_chutuoc"),
    }.Select((s, i) => new CompanionSpecies(i + 1, s.Name, s.Attribute, s.Model + ".glb")).ToArray();

    public static CompanionSpecies? Get(int type) => type >= 1 && type <= All.Count ? All[type - 1] : null;
    public string Icon => $"icons/cosmetics/Pet_icon{Type}.png";

    /// <summary>Loài ứng với mã hình "look_N" trong snapshot; null nếu là hình dạng khác.</summary>
    public static CompanionSpecies? FromLook(string look) =>
        look.StartsWith(NgoaiHinhRules.PetUnitPrefix, StringComparison.Ordinal) && int.TryParse(look[NgoaiHinhRules.PetUnitPrefix.Length..], out int id) ? Get(id) : null;

    /// <summary>Kỹ năng đồng hành 1..14 (bảng A0 và zEi); từ 8 trở đi là cao cấp. Sách là vật phẩm 104 + số thứ tự.</summary>
    public static readonly IReadOnlyList<(string Name, string Effect)> Skills =
    [
        ("Phá Không Trảm Ảnh", "Sát thương nội ngoại công +15%"),
        ("Khinh Linh Tấn Tật", "Tốc độ xuất chiêu +10%"),
        ("Vô Hành Vô Tương", "Tất cả thuộc tính +40"),
        ("Ích Thọ Diên Dương", "Sinh lực và nội lực tối đa +20%"),
        ("Chân Khí Hộ Thể", "Nội ngoại phòng +20"),
        ("Cường Công", "Nội ngoại công +200"),
        ("Âm Phong Thực Cốt", "Độc sát +2.000"),
        ("Huyền Vũ Vô Song", "Miễn dịch sát thương 10%"),
        ("Vô Hình Chi Cổ", "Tỉ lệ độc sát +15%"),
        ("Linh Quang Nhất Thiểm", "Tỉ lệ phát động phụ hiệu +10%"),
        ("Ngưng Thần Quyết", "Bạo kích +150"),
        ("Kinh Đào Quyết", "Sát thương bạo kích +30%"),
        ("Nguyên Thủy Bạo Nộ", "Phá địch +20%"),
        ("Thiết Bố Sam", "Vô cụ +20%"),
    ];
    public const int FirstSkillBook = 105, FirstAdvancedSkill = 8;
    public static string SkillIcon(int skill) => $"icons/cosmetics/pet_skill_{skill}.png";
}
