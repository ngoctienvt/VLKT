using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

public enum KinhMachBranch
{
    Nham = 1, // Nhâm Mạch (top-left)
    Doc = 2,  // Đốc Mạch (top-right)
    Doi = 3,  // Đới Mạch (bottom-left)
    Xung = 4  // Xung Mạch (bottom-right)
}

public sealed record AcupointDefinition(
    int GlobalId,
    string Id,
    KinhMachBranch Branch,
    int Slot,
    string Name,
    string DescPrefix,
    int ValuePerLevel,
    string DescSuffix,
    int Prereq1Slot,
    int Prereq2Slot,
    float Wc3X,
    float Wc3Y)
{
    public bool IsBranchRoot => Slot == 1;

    public string BranchKey => Branch switch
    {
        KinhMachBranch.Nham => "nham",
        KinhMachBranch.Doc => "doc",
        KinhMachBranch.Doi => "doi",
        KinhMachBranch.Xung => "xung",
        _ => "nham"
    };

    public string BranchDisplayName => Branch switch
    {
        KinhMachBranch.Nham => "Nhâm Mạch",
        KinhMachBranch.Doc => "Đốc Mạch",
        KinhMachBranch.Doi => "Đới Mạch",
        KinhMachBranch.Xung => "Xung Mạch",
        _ => "Kinh Mạch"
    };

    public string IconInactiveRelPath => $"ui/meridian/KM0_{BranchKey}{Slot - 1}.png";
    public string IconActiveRelPath => $"ui/meridian/KM1_{BranchKey}{Slot - 1}.png";

    /// <summary>Pixel position on the 1024x576 FrameUI_KinhMach.png canvas (top-left origin), derived from WC3 zx485 + gmdhh.</summary>
    public (float x, float y, float size) CanvasRect
    {
        get
        {
            float size = IsBranchRoot ? 48f : 36f;
            float px = (Wc3X - 0.1f) * 1800f;
            float pyBottom = 576f - ((Wc3Y + 0.03f) - 0.23f) * 1800f;
            return (px, pyBottom - size, size);
        }
    }
}

public sealed record DanDienRealmDef(int Realm, string Name, long RequiredChanKhi);

public sealed record SectMeridianSkillInfo(int Wc3SectIndex, string Prefix, int ValuePerLevel, string Suffix);

/// <summary>
/// Hệ thống Kinh Mạch chuẩn theo mã nguồn gốc VLKT v2.396 (war3map.deob.j + CampaignAbilityStrings.txt):
/// - 4 đại mạch (Nhâm, Đốc, Đới, Xung) × 15 huyệt vị = 60 huyệt vị, mỗi huyệt tối đa tầng 6.
/// - Đồ thị điều kiện tiền đề [R5vX] (chỉ cần 1 trong 2 huyệt tiền đề đạt tầng kế tiếp).
/// - Đan Điền gồm 6 cảnh giới (Võ Giả → Võ Thánh), dung nạp 50.000 chân khí/lần (Shift: 250.000),
///   khí hải khởi đầu 500.000 và tối đa 20.000.000 (mở rộng bằng Đồng Nhân / Ngân Nhân / Kim Nhân).
/// </summary>
public static class KinhMachCatalog
{
    public const long ChanKhiUnit = 10_000L;               // FZ = Fh(1000) * SDa(10)
    public const long AbsorbStepNormal = 2 * ChanKhiUnit;  // 20,000 chân khí / click
    public const long AbsorbStepBulk = 10 * ChanKhiUnit;   // 100,000 chân khí / Shift+click
    public const long InitialKhiHaiCap = 20 * ChanKhiUnit; // 200,000 chân khí
    public const long MaxKhiHaiCap = 800 * ChanKhiUnit;    // 8,000,000 chân khí
    public const int MaxAcupointLevel = 6;
    public const int MaxTotalKinhMachPoints = 201;         // 0xC9
    public const int PointsPerChuyenSinh = 8;
    public const int PointsPerGoldenQuest = 3;
    public const int PointsPerItem = 3;

    public const long DongNhanBonus = 2 * ChanKhiUnit;     // +20,000 Khí Hải
    public const long NganNhanBonus = 4 * ChanKhiUnit;     // +40,000 Khí Hải
    public const long KimNhanBonus = 6 * ChanKhiUnit;      // +60,000 Khí Hải

    /// <summary>Vị trí nút Đan Điền trên canvas 1024x576 (Vfm(N0, 48, 48, 0.372, 0.375)).</summary>
    public static (float x, float y, float size) DanDienCanvasRect =>
        ((0.372f - 0.1f) * 1800f, 576f - (0.375f - 0.23f) * 1800f - 48f, 48f);

    public static readonly DanDienRealmDef[] Realms =
    {
        new(1, "Võ Giả",   0L),
        new(2, "Võ Tướng", 50L  * ChanKhiUnit), // 500,000
        new(3, "Võ Vương", 150L * ChanKhiUnit), // 1,500,000
        new(4, "Võ Tôn",   300L * ChanKhiUnit), // 3,000,000
        new(5, "Võ Hoàng", 500L * ChanKhiUnit), // 5,000,000
        new(6, "Võ Thánh", 800L * ChanKhiUnit), // 8,000,000
    };

    public static int ComputeDanDienRealm(long danDienChanKhi)
    {
        for (int i = Realms.Length - 1; i >= 0; i--)
        {
            if (danDienChanKhi >= Realms[i].RequiredChanKhi)
                return Realms[i].Realm;
        }
        return 1;
    }

    public static DanDienRealmDef GetRealmDef(int realm)
    {
        int idx = Math.Clamp(realm - 1, 0, Realms.Length - 1);
        return Realms[idx];
    }

    public static readonly IReadOnlyList<AcupointDefinition> All = BuildAll();
    public static readonly IReadOnlyDictionary<string, AcupointDefinition> ById = All.ToDictionary(a => a.Id);
    public static readonly IReadOnlyDictionary<int, AcupointDefinition> ByGlobalId = All.ToDictionary(a => a.GlobalId);

    public static AcupointDefinition? GetByBranchSlot(KinhMachBranch branch, int slot)
    {
        if (slot < 1 || slot > 15) return null;
        int gid = ((int)branch - 1) * 15 + slot;
        return ByGlobalId.GetValueOrDefault(gid);
    }

    private static List<AcupointDefinition> BuildAll() => new()
    {
        // ===================== 1. NHÂM MẠCH (GlCB, 1..15) =====================
        new( 1, "nham_1",  KinhMachBranch.Nham,  1, "Nhâm Mạch",              "- Mở huyệt vị Nhâm Mạch đến tầng ",                     1,   "",                       0,  0, 0.113f, 0.415f),
        new( 2, "nham_2",  KinhMachBranch.Nham,  2, "Nhâm Mạch - Khúc Cốt",   "- Nội ngoại phòng ngự tăng ",                           4,   " điểm",                  1,  0, 0.154f, 0.419f),
        new( 3, "nham_3",  KinhMachBranch.Nham,  3, "Nhâm Mạch - Trung Cực",  "- Hiệu quả thương dược tăng ",                          6,   "%",                      2,  0, 0.193f, 0.419f),
        new( 4, "nham_4",  KinhMachBranch.Nham,  4, "Nhâm Mạch - Quan Nguyên","- Kinh nghiệm nhận được khi tiêu diệt kẻ địch tăng ",   5,   "%",                      2,  0, 0.193f, 0.397f),
        new( 5, "nham_5",  KinhMachBranch.Nham,  5, "Nhâm Mạch - Kiến Li",    "- Mỗi 5 giây hồi phục ",                                120, " sinh lực nội lực",      4,  0, 0.232f, 0.397f),
        new( 6, "nham_6",  KinhMachBranch.Nham,  6, "Nhâm Mạch - Cưu Vĩ",     "- Thời gian hỗ trợ tấn công tăng ",                     6,   "%",                      3,  0, 0.271f, 0.441f),
        new( 7, "nham_7",  KinhMachBranch.Nham,  7, "Nhâm Mạch - Thiên Trung","- Thời gian hỗ trợ phòng thủ tăng ",                    6,   "%",                      3,  0, 0.271f, 0.419f),
        new( 8, "nham_8",  KinhMachBranch.Nham,  8, "Nhâm Mạch - Phong Trì",  "- Tốc độ di chuyển tăng ",                              20,  " điểm",                  6,  7, 0.310f, 0.441f),
        new( 9, "nham_9",  KinhMachBranch.Nham,  9, "Nhâm Mạch - Ngọc Đường", "- Gân cốt tăng ",                                       20,  " điểm",                  8,  0, 0.310f, 0.463f),
        new(10, "nham_10", KinhMachBranch.Nham, 10, "Nhâm Mạch - Thiên Đột",  "- Thân pháp tăng ",                                     20,  " điểm",                  9,  0, 0.232f, 0.485f),
        new(11, "nham_11", KinhMachBranch.Nham, 11, "Nhâm Mạch - Tử Cung",    "- Sức mạnh tăng ",                                      20,  " điểm",                 10,  0, 0.193f, 0.485f),
        new(12, "nham_12", KinhMachBranch.Nham, 12, "Nhâm Mạch - Tuyền Ky",   "- Chính xác tăng ",                                     75,  " điểm",                  9,  0, 0.232f, 0.463f),
        new(13, "nham_13", KinhMachBranch.Nham, 13, "Nhâm Mạch - Liêm Tuyền", "- Nội công tăng ",                                      20,  " điểm",                 12,  0, 0.193f, 0.463f),
        new(14, "nham_14", KinhMachBranch.Nham, 14, "Nhâm Mạch - Hòa Cái",    "- Sinh lực tối đa tăng ",                               8,   "%",                     11, 13, 0.154f, 0.463f),
        new(15, "nham_15", KinhMachBranch.Nham, 15, "Nhâm Mạch - Bách Li",    "- Kỹ năng kinh mạch môn phái (Nhâm) ",                  1,   "",                      14,  0, 0.115f, 0.463f),

        // ===================== 2. ĐỐC MẠCH (CT7p, 16..30) =====================
        new(16, "doc_1",   KinhMachBranch.Doc,   1, "Đốc Mạch",               "- Mở huyệt vị Đốc Mạch đến tầng ",                      1,   "",                       0,  0, 0.632f, 0.415f),
        new(17, "doc_2",   KinhMachBranch.Doc,   2, "Đốc Mạch - Chí Dương",   "- Công kích nội ngoại công tăng ",                      100, " điểm",                  1,  0, 0.595f, 0.419f),
        new(18, "doc_3",   KinhMachBranch.Doc,   3, "Đốc Mạch - Bách Hội",    "- Bạo kích tăng ",                                      30,  " điểm",                  2,  0, 0.556f, 0.419f),
        new(19, "doc_4",   KinhMachBranch.Doc,   4, "Đốc Mạch - Trung Khu",   "- Kháng bạo kích tăng ",                                20,  " điểm",                  3,  0, 0.517f, 0.419f),
        new(20, "doc_5",   KinhMachBranch.Doc,   5, "Đốc Mạch - Á Môn",       "- Sát thương ngoại công tăng ",                         5,   "%",                      4,  0, 0.478f, 0.441f),
        new(21, "doc_6",   KinhMachBranch.Doc,   6, "Đốc Mạch - Thần Đạo",    "- Sát thương nội công tăng ",                           5,   "%",                      4,  0, 0.478f, 0.397f),
        new(22, "doc_7",   KinhMachBranch.Doc,   7, "Đốc Mạch - Mệnh Môn",    "- Thân pháp tăng ",                                     20,  " điểm",                  5,  6, 0.439f, 0.441f),
        new(23, "doc_8",   KinhMachBranch.Doc,   8, "Đốc Mạch - Yếu Du",      "- Độc sát gây ra tăng ",                                6,   "%",                      7,  0, 0.439f, 0.485f),
        new(24, "doc_9",   KinhMachBranch.Doc,   9, "Đốc Mạch - Cân Túc",     "- Sát thương bạo kích tăng ",                           6,   "%",                      7,  0, 0.478f, 0.463f),
        new(25, "doc_10",  KinhMachBranch.Doc,  10, "Đốc Mạch - Tích Trung",  "- Tốc độ tấn công tăng ",                               10,  " điểm",                  8,  9, 0.478f, 0.485f),
        new(26, "doc_11",  KinhMachBranch.Doc,  11, "Đốc Mạch - Linh Đài",    "- Né tránh tăng ",                                      60,  " điểm",                 10,  0, 0.517f, 0.485f),
        new(27, "doc_12",  KinhMachBranch.Doc,  12, "Đốc Mạch - Đại Trùy",    "- Sinh lực tối đa tăng ",                               8,   "%",                     11,  0, 0.556f, 0.485f),
        new(28, "doc_13",  KinhMachBranch.Doc,  13, "Đốc Mạch - Âm Lăng",     "- Tỉ lệ ",                                              1,   "% né tránh công kích nội công",   12,  0, 0.595f, 0.485f),
        new(29, "doc_14",  KinhMachBranch.Doc,  14, "Đốc Mạch - Não Hộ",      "- Tỉ lệ ",                                              1,   "% né tránh công kích ngoại công", 12,  0, 0.595f, 0.463f),
        new(30, "doc_15",  KinhMachBranch.Doc,  15, "Đốc Mạch - Tinh Minh",   "- Kỹ năng kinh mạch môn phái (Đốc) ",                   1,   "",                      13, 14, 0.634f, 0.463f),

        // ===================== 3. ĐỚI MẠCH (Ja5y, 31..45) =====================
        new(31, "doi_1",   KinhMachBranch.Doi,   1, "Đới Mạch",               "- Mở huyệt vị Đới Mạch đến tầng ",                      1,   "",                       0,  0, 0.113f, 0.236f),
        new(32, "doi_2",   KinhMachBranch.Doi,   2, "Đới Mạch - Ngoại Khâu",  "- Công kích ngoại công tăng ",                          100, " điểm",                  1,  0, 0.154f, 0.240f),
        new(33, "doi_3",   KinhMachBranch.Doi,   3, "Đới Mạch - Thiên Tông",  "- Khi tấn công có tỉ lệ 10% tăng ",                     5,   "% công kích ngoại công", 2,  0, 0.193f, 0.240f),
        new(34, "doi_4",   KinhMachBranch.Doi,   4, "Đới Mạch - Kiên Tĩnh",   "- Gân cốt tăng ",                                       20,  " điểm",                  3,  0, 0.232f, 0.263f),
        new(35, "doi_5",   KinhMachBranch.Doi,   5, "Đới Mạch - Hoàn Cốt",    "- Mỗi điểm gân cốt tăng thêm ",                         2,   " sinh lực tối đa",       4,  0, 0.271f, 0.263f),
        new(36, "doi_6",   KinhMachBranch.Doi,   6, "Đới Mạch - Chính Doanh", "- Sức mạnh tăng ",                                      20,  " điểm",                  3,  0, 0.232f, 0.217f),
        new(37, "doi_7",   KinhMachBranch.Doi,   7, "Đới Mạch - Vi Đạo",      "- Mỗi 150 điểm sức mạnh tăng thêm ",                    1,   "% sát thương ngoại công",6,  0, 0.271f, 0.217f),
        new(38, "doi_8",   KinhMachBranch.Doi,   8, "Đới Mạch - Bổn Thần",    "- Thân pháp tăng ",                                     20,  " điểm",                  5,  7, 0.310f, 0.217f),
        new(39, "doi_9",   KinhMachBranch.Doi,   9, "Đới Mạch - Thiên Xung",  "- Tỉ lệ chính xác tăng ",                               6,   "%",                      8,  0, 0.310f, 0.263f),
        new(40, "doi_10",  KinhMachBranch.Doi,  10, "Đới Mạch - Thừa Linh",   "- Thời gian bị thọ thương giảm ",                       6,   "%",                      9,  0, 0.271f, 0.307f),
        new(41, "doi_11",  KinhMachBranch.Doi,  11, "Đới Mạch - Mục Song",    "- Tỉ lệ ",                                              2,   "% hóa giải trạng thái đẩy lùi, kéo lại", 9, 0, 0.271f, 0.285f),
        new(42, "doi_12",  KinhMachBranch.Doi,  12, "Đới Mạch - Quang Minh",  "- Sinh lực tối đa tăng ",                               1000," điểm",                 10, 11, 0.232f, 0.307f),
        new(43, "doi_13",  KinhMachBranch.Doi,  13, "Đới Mạch - Huyền Chung", "- Phòng ngự ngoại công tăng ",                          6,   " điểm",                 12,  0, 0.193f, 0.307f),
        new(44, "doi_14",  KinhMachBranch.Doi,  14, "Đới Mạch - Ngũ Khưu",    "- Phòng ngự nội công tăng ",                            4,   " điểm",                 12,  0, 0.193f, 0.285f),
        new(45, "doi_15",  KinhMachBranch.Doi,  15, "Đới Mạch - Thiếu Xung",  "- Sát thương ngoại công gây ra tăng ",                  10,  "%",                     13, 14, 0.115f, 0.307f),

        // ===================== 4. XUNG MẠCH (QKDk, 46..60) =====================
        new(46, "xung_1",  KinhMachBranch.Xung,  1, "Xung Mạch",              "- Mở huyệt vị Xung Mạch đến tầng ",                     1,   "",                       0,  0, 0.632f, 0.236f),
        new(47, "xung_2",  KinhMachBranch.Xung,  2, "Xung Mạch - Đại Hách",   "- Công kích nội công tăng ",                            100, " điểm",                  1,  0, 0.595f, 0.240f),
        new(48, "xung_3",  KinhMachBranch.Xung,  3, "Xung Mạch - Thương Khúc","- Khi tấn công có tỉ lệ 10% tăng ",                     5,   "% công kích nội công",   2,  0, 0.556f, 0.240f),
        new(49, "xung_4",  KinhMachBranch.Xung,  4, "Xung Mạch - Âm Đô",      "- Mỗi 150 điểm nội công tăng thêm ",                    1,   "% sát thương nội công",  3,  0, 0.517f, 0.240f),
        new(50, "xung_5",  KinhMachBranch.Xung,  5, "Xung Mạch - Huyền Môn",  "- Nội công tăng ",                                      20,  " điểm",                  4,  0, 0.478f, 0.263f),
        new(51, "xung_6",  KinhMachBranch.Xung,  6, "Xung Mạch - Manh Du",    "- Thân pháp tăng ",                                     20,  " điểm",                  5,  0, 0.439f, 0.263f),
        new(52, "xung_7",  KinhMachBranch.Xung,  7, "Xung Mạch - Thái Ất",    "- Nội công tăng ",                                      20,  " điểm",                  4,  0, 0.478f, 0.217f),
        new(53, "xung_8",  KinhMachBranch.Xung,  8, "Xung Mạch - Hoành Cốt",  "- Gân cốt tăng ",                                       20,  " điểm",                  7,  0, 0.439f, 0.217f),
        new(54, "xung_9",  KinhMachBranch.Xung,  9, "Xung Mạch - Trung Chú",  "- Tốc độ xuất chiêu tăng ",                             6,   "%",                      6,  0, 0.478f, 0.285f),
        new(55, "xung_10", KinhMachBranch.Xung, 10, "Xung Mạch - Tứ Mãn",     "- Hiệu quả thương dược tăng ",                          8,   "%",                      9,  0, 0.478f, 0.307f),
        new(56, "xung_11", KinhMachBranch.Xung, 11, "Xung Mạch - Khí Huyệt",  "- Nội lực tối đa tăng ",                                8,   "%",                      9,  0, 0.517f, 0.285f),
        new(57, "xung_12", KinhMachBranch.Xung, 12, "Xung Mạch - Thạch Quang","- Sinh lực tối đa tăng ",                               1000," điểm",                 11,  0, 0.517f, 0.307f),
        new(58, "xung_13", KinhMachBranch.Xung, 13, "Xung Mạch - Thông Cốc",  "- Phòng ngự ngoại công tăng ",                          4,   " điểm",                 12,  0, 0.595f, 0.307f),
        new(59, "xung_14", KinhMachBranch.Xung, 14, "Xung Mạch - Quan Môn",   "- Phòng ngự nội công tăng ",                            6,   " điểm",                 12,  0, 0.595f, 0.285f),
        new(60, "xung_15", KinhMachBranch.Xung, 15, "Xung Mạch - Khí Xung",   "- Sát thương nội công gây ra tăng ",                    10,  "%",                     13, 14, 0.634f, 0.307f),
    };

    // EsB7 (Nhâm #15 Bách Li) & HEZa (Đốc #15 Tinh Minh) theo 19 hệ phái bản gốc (B2[lk] = 1..19)
    private static readonly SectMeridianSkillInfo[] NhamSkill1 =
    {
        new( 1, "- Thiếu Lâm Long Trảo Thủ: trạng thái tăng sát thương bạo kích ", 10, "%"),
        new( 2, "- Vô Tướng Thần Công: trạng thái giảm sát thương chí mạng phải chịu ", 5, "%"),
        new( 3, "- Dương Gia Xảo Chiến Quyết: trạng thái tăng sát thương bạo kích ", 10, "%"),
        new( 4, "- Huyễn Thần Quyết: bạo kích tối đa tăng 10%. Mỗi 60 điểm thân pháp tăng sát thương ngoại công ", 1, "%"),
        new( 5, "- Liên Hoa Tâm Kinh: tỉ lệ phát động chiêu thức phụ tăng ", 4, "% (tối đa 100%)"),
        new( 6, "- Dư Âm Nhiễu Lương Công: tỉ lệ bạo kích tăng ", 5, "%"),
        new( 7, "- Bát Quái Kiếm Khí: tỉ lệ ", 15, "% bỏ qua né tránh kẻ địch và thức thứ 3 gây ra bạo kích tuyệt đối"),
        new( 8, "- Thế Vân Tung: khi bị tấn công tăng ", 1, "% điểm né tránh trong 5 giây"),
        new( 9, "- Tôi Độc Bí Thuật: bị động tăng ", 10, "% độc sát gây ra"),
        new(10, "- Tỏa Hầu Cầm Nã Thủ: làm giảm tỉ lệ phòng ngự ngoại công kẻ địch ", 4, "%"),
        new(11, "- Thiên Cân Hạp: bị động tăng sinh lực tối đa ", 6000, " điểm"),
        new(12, "- Thôi Thi Tà Khí: tăng tất cả sát thương của Cương Thi ", 5, "%"),
        new(13, "- Huyết Đỉnh Công: bị động tăng độc sát ", 1000, " điểm"),
        new(14, "- Vô Thường Côn Pháp: sát thương gây ra tăng ", 15, "%"),
        new(15, "- Dương Sa Quyết: tỉ lệ ", 8, "% bỏ qua trạng thái choáng, phong bế"),
        new(16, "- Thiên Hỏa Diễm Hương: trạng thái tăng sát thương bạo kích ", 6, "%"),
        new(17, "- Bách Hoa Tâm Kinh: bị động tăng độc sát ", 1000, " điểm"),
        new(18, "- Sát thương của tất cả trận pháp tăng ", 7, "%"),
        new(19, "- Thánh Hỏa Đao Pháp: khi nộ khí đạt mức 3 ô tăng sát thương bạo kích bản thân ", 6, "%"),
    };

    private static readonly SectMeridianSkillInfo[] DocSkill2 =
    {
        new( 1, "- Đại Tu Di Chưởng: lực công kích tăng ", 12, "%"),
        new( 2, "- Đại Lực Kim Cang Chỉ: gây thêm một lần sát thương ", 20, "%"),
        new( 3, "- Bích Nguyệt Phi Tinh Thương: thức cuối cùng chắc chắn gây ra bạo kích, bỏ qua phòng ngự ngoại công kẻ địch ", 15, "%"),
        new( 4, "- Lưu Quang Tuyệt Ảnh Tiễn: bắn trúng kẻ địch chuyển hóa ", 12, "% sát thương thành sinh lực phục hồi cho bản thân"),
        new( 5, "- Ngọc Nữ Kiếm Pháp: tỉ lệ ", 12, "% phát động chiêu thức thứ 3"),
        new( 6, "- Phúc Thủy Tâm Pháp: lực tấn công của tất cả cầm khúc tăng ", 6, "%"),
        new( 7, "- Thái Ất Tam Thanh Kiếm: tỉ lệ phát động chiêu thức phụ tối đa 100%, lực tấn công tăng ", 10, "%"),
        new( 8, "- Thượng Thanh Vô Cực Công: trong 5 giây làm giảm tỉ lệ phòng ngự ngoại công kẻ địch ", 5, "%"),
        new( 9, "- Hàm Sa Xạ Ảnh: sát thương của chiêu thức hệ ám khí tăng thêm ", 10, "%"),
        new(10, "- Thiên Cân Hạp: khi sinh lực dưới 50% hóa giải ", 9, "% sát thương nhận vào"),
        new(11, "- Bá Vương Tạ Giáp: làm giảm phòng ngự sát thương bạo kích của kẻ địch ", 8, "%"),
        new(12, "- Vạn Độc Đoạt Mệnh Đao: tỉ lệ phát động chiêu thức phụ tối đa 100%, lực tấn công tăng ", 10, "%"),
        new(13, "- Tàm Cổ: tăng ", 4, "% uy lực của Độc Cổ (khi độc phát tác) và Thi Cổ (trúng Tàm Cổ trước đó)"),
        new(14, "- Xá Thân Quyết: khi lao vào kẻ địch phát động kèm Đạt Ma Võ Kinh ", 3, " cấp độ"),
        new(15, "- Lôi Tế: sát thương lôi hệ tăng ", 5, "%"),
        new(16, "- Mộng Xà: lực tấn công tăng ", 10, "% (Kẻ địch trúng trạng thái Mộng Xà phải chịu thêm 10% tỉ lệ bạo kích)"),
        new(17, "- Bách Điệp Nghênh Hương: tỉ lệ ", 15, "% gây ra liên kích tối đa 6 lần (sau mỗi lần tỉ lệ giảm 10%)"),
        new(18, "- Ngũ Linh Tán Nguyên: lực tấn công kỹ năng tăng ", 9, "%"),
        new(19, "- Dương Viêm Bạo: lực tấn công kỹ năng tăng ", 13, "%"),
    };

    /// <summary>
    /// B2 của map gốc (set B2[lk]=… khi chọn nhánh): 10 = Cái Bang Tịnh Y, 14 = Thiếu Lâm Tục Gia, 16 = Thúy Yên Vũ Tiên, 17 = Thúy Yên Linh Nữ
    /// (khớp qO/qK yeuquyet10_caibangtinhy, yeuquyet14_thieulamtucgia, yeuquyet16_thuyyenvutien, yeuquyet17_thuyyenlinhnu).
    /// </summary>
    public static int ResolveWc3SectIndex(string? sectId, string? branchId)
    {
        string s = (sectId ?? "").ToLowerInvariant();
        string b = (branchId ?? "").ToLowerInvariant();
        return (s, b) switch
        {
            ("thieu_lam", "vo_tong") => 1,
            ("thieu_lam", "thien_tong") => 2,
            ("duong_gia", "thuong_ky") => 3,
            ("duong_gia", "cung_ky") => 4,
            ("nga_my", "phat_gia") => 5,
            ("nga_my", "tuc_gia") => 6,
            ("vo_dang", "dao_gia") => 7,
            ("vo_dang", "tuc_gia") => 8,
            ("duong_mon", _) => 9,
            ("thieu_lam", "tuc_gia") => 14,
            ("cai_bang", "o_y") => 11,
            ("ngu_doc", "ta_hiep") => 12,
            ("ngu_doc", "co_su") => 13,
            ("cai_bang", "tinh_y") => 10,
            ("con_lon", _) => 15,
            ("thuy_yen", "linh_nu") => 17,
            ("thuy_yen", "vu_tien") => 16,
            ("minh_giao", "tran_binh") => 18,
            ("minh_giao", _) => 19,
            ("thieu_lam", _) => 14,
            ("duong_gia", _) => 3,
            ("nga_my", _) => 5,
            ("vo_dang", _) => 7,
            ("cai_bang", _) => 10,
            ("ngu_doc", _) => 12,
            ("thuy_yen", _) => 16,
            _ => 1
        };
    }

    public static SectMeridianSkillInfo GetSectUltimateInfo(string? sectId, string? branchId, bool isNham)
    {
        int idx = ResolveWc3SectIndex(sectId, branchId);
        var arr = isNham ? NhamSkill1 : DocSkill2;
        return arr[Math.Clamp(idx - 1, 0, arr.Length - 1)];
    }

    public static string FormatEffectLine(AcupointDefinition def, int level, string? sectId, string? branchId)
    {
        int mult = Math.Max(1, level);
        if (def.Slot == 15 && def.Branch == KinhMachBranch.Nham)
        {
            var info = GetSectUltimateInfo(sectId, branchId, true);
            return $"{info.Prefix}{info.ValuePerLevel * mult}{info.Suffix}";
        }
        if (def.Slot == 15 && def.Branch == KinhMachBranch.Doc)
        {
            var info = GetSectUltimateInfo(sectId, branchId, false);
            return $"{info.Prefix}{info.ValuePerLevel * mult}{info.Suffix}";
        }
        return $"{def.DescPrefix}{def.ValuePerLevel * mult}{def.DescSuffix}";
    }

    /// <summary>Kiểm tra điều kiện huyệt tiền đề theo bảng [R5vX] (chỉ cần 1 trong 2 tiền đề đạt >= targetLevel).</summary>
    public static bool MeetsPrerequisites(AcupointDefinition def, IReadOnlyDictionary<string, int> acupoints, int targetLevel)
    {
        if (def.Prereq1Slot == 0 && def.Prereq2Slot == 0)
            return true;

        if (def.Prereq1Slot != 0)
        {
            var p1 = GetByBranchSlot(def.Branch, def.Prereq1Slot);
            if (p1 != null && acupoints.GetValueOrDefault(p1.Id, 0) >= targetLevel)
                return true;
        }
        if (def.Prereq2Slot != 0)
        {
            var p2 = GetByBranchSlot(def.Branch, def.Prereq2Slot);
            if (p2 != null && acupoints.GetValueOrDefault(p2.Id, 0) >= targetLevel)
                return true;
        }
        return false;
    }

    public static string FormatPrereqHint(AcupointDefinition def, int targetLevel)
    {
        if (def.IsBranchRoot)
            return $"Yêu cầu cảnh giới {GetRealmDef(targetLevel).Name}";

        var p1 = def.Prereq1Slot > 0 ? GetByBranchSlot(def.Branch, def.Prereq1Slot) : null;
        var p2 = def.Prereq2Slot > 0 ? GetByBranchSlot(def.Branch, def.Prereq2Slot) : null;
        if (p1 != null && p2 != null)
            return $"{p1.Name} hoặc {p2.Name} tầng {targetLevel}";
        if (p1 != null)
            return $"{p1.Name} tầng {targetLevel}";
        return $"Huyệt vị trước đó tầng {targetLevel}";
    }

    /// <summary>
    /// Tính toàn bộ StatModifier từ 60 huyệt vị Kinh Mạch theo đúng hàm kccz4 / zq3 trong war3map.deob.j.
    /// </summary>
    public static List<StatModifier> BuildModifiers(
        IReadOnlyDictionary<string, int> acupoints,
        string? sectId = null,
        string? branchId = null)
    {
        var mods = new List<StatModifier>();
        int Lv(string id) => Math.Clamp(acupoints.GetValueOrDefault(id, 0), 0, MaxAcupointLevel);

        void Add(string src, StatKey key, double val)
        {
            if (Math.Abs(val) > 1e-9) mods.Add(new StatModifier(src, key, val));
        }

        // ---- 1. NHÂM MẠCH (1..15) ----
        int lv;
        if ((lv = Lv("nham_2")) > 0) { Add("km:nham_2", StatKey.NgoaiPhong, 4 * lv); Add("km:nham_2", StatKey.NoiPhong, 4 * lv); }
        if ((lv = Lv("nham_3")) > 0) Add("km:nham_3", StatKey.HieuLucThuocPct, 0.06 * lv);
        if ((lv = Lv("nham_4")) > 0) Add("km:nham_4", StatKey.ExpBonusPct, 0.05 * lv);
        if ((lv = Lv("nham_5")) > 0) { Add("km:nham_5", StatKey.HpRegenPer5s, 120 * lv); Add("km:nham_5", StatKey.MpRegenPer5s, 120 * lv); }
        if ((lv = Lv("nham_6")) > 0) Add("km:nham_6", StatKey.AttackBuffDurationPct, 0.06 * lv);
        if ((lv = Lv("nham_7")) > 0) Add("km:nham_7", StatKey.DefenseBuffDurationPct, 0.06 * lv);
        if ((lv = Lv("nham_8")) > 0) Add("km:nham_8", StatKey.TocChay, 20 * lv);
        if ((lv = Lv("nham_9")) > 0) Add("km:nham_9", StatKey.GanCot, 20 * lv);
        if ((lv = Lv("nham_10")) > 0) Add("km:nham_10", StatKey.ThanPhap, 20 * lv);
        if ((lv = Lv("nham_11")) > 0) Add("km:nham_11", StatKey.SucManh, 20 * lv);
        if ((lv = Lv("nham_12")) > 0) Add("km:nham_12", StatKey.ChinhXac, 75 * lv); // JASS Fg==12: E6 +75
        if ((lv = Lv("nham_13")) > 0) Add("km:nham_13", StatKey.NoiCong, 20 * lv);
        if ((lv = Lv("nham_14")) > 0) Add("km:nham_14", StatKey.MaxHpPct, 0.08 * lv);
        if ((lv = Lv("nham_15")) > 0)
        {
            int b2 = ResolveWc3SectIndex(sectId, branchId);
            switch (b2)
            {
                case 6: Add("km:nham_15", StatKey.BaoKichPct, 0.05 * lv); break; // JASS: On +0,05
                // phái 8: JASS thêm ability XQX4 (Thể Vân Tung): không phải chỉ số, xử lý khi nhận sát thương (TheVanTungRules).
                case 9: Add("km:nham_15", StatKey.TiLeDocSatPct, 0.10 * lv); break;
                case 11: Add("km:nham_15", StatKey.MaxHp, 6000 * lv); break;
                case 12: case 13: case 17: Add("km:nham_15", StatKey.DocSat, 1000 * lv); break;
                case 1: case 3: Add("km:nham_15", StatKey.StBaoKichPct, 0.10 * lv); break;
                case 2: Add("km:nham_15", StatKey.GiamStBaoKichPct, 0.05 * lv); break;
                case 4: Add("km:nham_15", StatKey.TangStNgoaiPct, 0.03 * lv); break;
                case 5: Add("km:nham_15", StatKey.TiLePhatDongPhuPct, 0.04 * lv); break;
                // phái 7: nhánh Fg==15 của JASS không có; wg của map là chỉ số bên bị đánh nên không gán ở đây.
                case 10: Add("km:nham_15", StatKey.PhaDichPct, 0.04 * lv); break;
                case 14: Add("km:nham_15", StatKey.TangStNgoaiPct, 0.05 * lv); break;
                case 16: case 19: Add("km:nham_15", StatKey.StBaoKichPct, 0.06 * lv); break;
                case 18: Add("km:nham_15", StatKey.TangStNoiPct, 0.07 * lv); break;
            }
        }

        // ---- 2. ĐỐC MẠCH (16..30) ----
        if ((lv = Lv("doc_2")) > 0) { Add("km:doc_2", StatKey.NgoaiCong, 100 * lv); Add("km:doc_2", StatKey.NoiKich, 100 * lv); }
        if ((lv = Lv("doc_3")) > 0) Add("km:doc_3", StatKey.BaoKich, 30 * lv); // JASS Fg==18: ES +30
        if ((lv = Lv("doc_4")) > 0) Add("km:doc_4", StatKey.PhongThuBaoKich, 20 * lv); // JASS Fg==19: E8 +20
        if ((lv = Lv("doc_5")) > 0) Add("km:doc_5", StatKey.TangStNgoaiPct, 0.05 * lv);
        if ((lv = Lv("doc_6")) > 0) Add("km:doc_6", StatKey.TangStNoiPct, 0.05 * lv);
        if ((lv = Lv("doc_7")) > 0) Add("km:doc_7", StatKey.ThanPhap, 20 * lv);
        if ((lv = Lv("doc_8")) > 0) Add("km:doc_8", StatKey.TiLeDocSatPct, 0.06 * lv);
        if ((lv = Lv("doc_9")) > 0) Add("km:doc_9", StatKey.StBaoKichPct, 0.06 * lv);
        if ((lv = Lv("doc_10")) > 0) Add("km:doc_10", StatKey.TocDanh, 10 * lv);
        if ((lv = Lv("doc_11")) > 0) Add("km:doc_11", StatKey.NeTranh, 60 * lv); // JASS Fg==26: ED +60
        if ((lv = Lv("doc_12")) > 0) Add("km:doc_12", StatKey.MaxHpPct, 0.08 * lv);
        if ((lv = Lv("doc_13")) > 0) Add("km:doc_13", StatKey.TrietTieuNoiPct, 0.01 * lv);
        if ((lv = Lv("doc_14")) > 0) Add("km:doc_14", StatKey.TrietTieuNgoaiPct, 0.01 * lv);
        if ((lv = Lv("doc_15")) > 0)
        {
            int b2 = ResolveWc3SectIndex(sectId, branchId);
            switch (b2)
            {
                case 10: Add("km:doc_15", StatKey.GiamStPhaiChiuPct, 0.09 * lv); break;
                // phái 11: nhánh Fg==30 của JASS chỉ có phái 10; zql không có xuyên phòng bạo.
                case 1: case 2: case 6: case 7: case 15: case 16: case 18:
                    Add("km:doc_15", StatKey.TangStNoiPct, 0.05 * lv); break;
                case 3: case 4: case 8: case 9: case 12: case 14: case 19:
                    Add("km:doc_15", StatKey.TangStNgoaiPct, 0.05 * lv); break;
                case 5: case 17: Add("km:doc_15", StatKey.TiLePhatDongPhuPct, 0.05 * lv); break;
                case 13: Add("km:doc_15", StatKey.TiLeDocSatPct, 0.04 * lv); break;
            }
        }

        // ---- 3. ĐỚI MẠCH (31..45) ----
        if ((lv = Lv("doi_2")) > 0) Add("km:doi_2", StatKey.NgoaiCong, 100 * lv);
        // JASS Fg==33: U7 +.05 → z8U có 10% nhân phần công kích ngoại công của chiêu ×(1 + U7) (DamageCalculator).
        if ((lv = Lv("doi_3")) > 0) Add("km:doi_3", StatKey.NgoaiCongProcPct, 0.05 * lv);
        if ((lv = Lv("doi_4")) > 0) Add("km:doi_4", StatKey.GanCot, 20 * lv);
        if ((lv = Lv("doi_5")) > 0) Add("km:doi_5", StatKey.HpPerGanCotBonus, 2 * lv);
        if ((lv = Lv("doi_6")) > 0) Add("km:doi_6", StatKey.SucManh, 20 * lv);
        if ((lv = Lv("doi_7")) > 0) Add("km:doi_7", StatKey.NgoaiDmgPer150SucManhPct, 0.01 * lv);
        if ((lv = Lv("doi_8")) > 0) Add("km:doi_8", StatKey.ThanPhap, 20 * lv);
        if ((lv = Lv("doi_9")) > 0) Add("km:doi_9", StatKey.ChinhXacPct, 0.06 * lv); // JASS: Od +0,06
        if ((lv = Lv("doi_10")) > 0) Add("km:doi_10", StatKey.WoundDurationReducePct, 0.06 * lv);
        if ((lv = Lv("doi_11")) > 0) Add("km:doi_11", StatKey.KnockbackResistPct, 0.02 * lv);
        if ((lv = Lv("doi_12")) > 0) Add("km:doi_12", StatKey.MaxHp, 1000 * lv);
        if ((lv = Lv("doi_13")) > 0) Add("km:doi_13", StatKey.NgoaiPhong, 6 * lv);
        if ((lv = Lv("doi_14")) > 0) Add("km:doi_14", StatKey.NoiPhong, 4 * lv);
        if ((lv = Lv("doi_15")) > 0) Add("km:doi_15", StatKey.TangStNgoaiPct, 0.10 * lv);

        // ---- 4. XUNG MẠCH (46..60) ----
        if ((lv = Lv("xung_2")) > 0) Add("km:xung_2", StatKey.NoiKich, 100 * lv);
        // JASS Fg==48: DZ0 +.05 → z8y có 10% nhân phần công kích nội công của chiêu ×(1 + DZ0) (DamageCalculator).
        if ((lv = Lv("xung_3")) > 0) Add("km:xung_3", StatKey.NoiCongProcPct, 0.05 * lv);
        if ((lv = Lv("xung_4")) > 0) Add("km:xung_4", StatKey.NoiDmgPer150NoiCongPct, 0.01 * lv);
        if ((lv = Lv("xung_5")) > 0) Add("km:xung_5", StatKey.NoiCong, 20 * lv);
        if ((lv = Lv("xung_6")) > 0) Add("km:xung_6", StatKey.ThanPhap, 20 * lv);
        if ((lv = Lv("xung_7")) > 0) Add("km:xung_7", StatKey.NoiCong, 20 * lv);
        if ((lv = Lv("xung_8")) > 0) Add("km:xung_8", StatKey.GanCot, 20 * lv);
        if ((lv = Lv("xung_9")) > 0) Add("km:xung_9", StatKey.TocDoXuatChieuPct, 0.06 * lv);
        if ((lv = Lv("xung_10")) > 0) Add("km:xung_10", StatKey.HieuLucThuocPct, 0.08 * lv);
        if ((lv = Lv("xung_11")) > 0) Add("km:xung_11", StatKey.MaxMpPct, 0.08 * lv);
        if ((lv = Lv("xung_12")) > 0) Add("km:xung_12", StatKey.MaxHp, 1000 * lv);
        if ((lv = Lv("xung_13")) > 0) Add("km:xung_13", StatKey.NgoaiPhong, 4 * lv);
        if ((lv = Lv("xung_14")) > 0) Add("km:xung_14", StatKey.NoiPhong, 6 * lv);
        if ((lv = Lv("xung_15")) > 0) Add("km:xung_15", StatKey.TangStNoiPct, 0.10 * lv);

        return mods;
    }
}
