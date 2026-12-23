using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Cách tìm vũ khí của một nhánh trong dòng trang bị. Số nhánh b2 là KinhMachCatalog.ResolveWc3SectIndex (1..19).</summary>
public enum GearWeapons
{
    None,
    /// <summary>19 vũ khí liền nhau, mỗi nhánh một món.</summary>
    PerBranch,
    /// <summary>Tối đa 18 vũ khí, xếp như Tuyệt Thế: Côn Lôn dùng chung kiếm với Võ Đang Đạo Gia.</summary>
    Shared18,
    /// <summary>Bảng riêng của dòng Thiên Nghĩa.</summary>
    ThienNghia,
}

/// <summary>
/// Một bậc của dòng trang bị: các món mang mã Base + 1 .. Base + Count (map_equip_N). Vũ khí bắt đầu ở Base + WeaponOffset + 1.
/// Nâng cấp giữ nguyên độ lệch so với Base, nên món thứ k của bậc này thành món thứ k của bậc sau.
/// </summary>
public sealed record GearFamily(string Id, string Line, string Name, int Base, int Count, GearWeapons Weapons = GearWeapons.None, int WeaponOffset = 0)
{
    public bool Contains(int code) => code > Base && code <= Base + Count;

    /// <summary>Mã các món một nhánh dùng được: mọi món thường và vũ khí của nhánh.</summary>
    public IEnumerable<int> CodesFor(int b2)
    {
        int plain = Weapons == GearWeapons.None ? Count : WeaponOffset;
        for (int i = 1; i <= plain; i++) yield return Base + i;
        foreach (int w in WeaponIndexes(b2))
            if (WeaponOffset + w <= Count) yield return Base + WeaponOffset + w;
    }

    private IEnumerable<int> WeaponIndexes(int b2) => (Weapons, b2) switch
    {
        (GearWeapons.None, _) or (_, < 1 or > 19) => Array.Empty<int>(),
        (GearWeapons.PerBranch, _) => new[] { b2 },
        (GearWeapons.Shared18, _) => new[] { EventNpcRules.TuyetTheWeaponOf(b2) - 6100 },
        // Hai thanh kiếm nội công 7 và 8 dành cho Võ Đang Đạo Gia và Côn Lôn; dữ liệu không ghi thanh nào của ai nên nêu cả hai.
        (_, 7 or 15) => new[] { 7, 8 },
        _ => new[] { ThienNghiaWeapon[b2] },
    };

    // Thứ tự kho Thiên Nghĩa: triền thủ, hộ thủ, trượng, thương, cung, kiếm Nga My, hai kiếm, cầm, bút, châm, côn, song đao, trảo, giới đao, phiến, tiêu, bút, đồ đao.
    private static readonly int[] ThienNghiaWeapon = { 0, 1, 3, 4, 5, 6, 9, 7, 10, 11, 2, 12, 13, 14, 15, 8, 16, 17, 18, 19 };
}

/// <summary>Một dòng trang bị và những bậc nối tiếp nhau. Paths: mỗi chuỗi là một đường nâng cấp thật (giữ cường hóa và đá khảm).</summary>
public sealed record GearLine(string Id, string Name, string Intro, string[][] Paths);

/// <summary>
/// Trang bị cố định của map gốc xếp theo dòng. Chỉ khai tên dòng, khoảng mã và bậc nào nâng lên bậc nào; chỉ số, cấp, giá và nguyên liệu đều đọc từ dữ liệu.
/// </summary>
public static class GearFamilies
{
    public static readonly GearFamily[] All =
    {
        new("tien-phong", "chien-truong", "Tiên Phong", 4800, 2),
        new("do-thong", "chien-truong", "Đô Thống", 4802, 3),
        new("tuong-quan", "chien-truong", "Tướng Quân", 5600, 5),
        new("thien-chi-tuong-quan", "chien-truong", "Thiên Chi Tướng Quân", 5800, 5),
        new("loi-ho-tuong-quan", "chien-truong", "Lôi Hổ Tướng Quân", 6500, 5),
        new("thanh-long-tuong-quan", "chien-truong", "Thanh Long Tướng Quân", 7600, 5),
        new("nguyen-soai", "chien-truong", "Nguyên Soái", 5700, 5),
        new("thien-chi-nguyen-soai", "chien-truong", "Thiên Chi Nguyên Soái", 5900, 5),
        new("loi-ho-nguyen-soai", "chien-truong", "Lôi Hổ Nguyên Soái", 6600, 5),
        new("thanh-long-nguyen-soai", "chien-truong", "Thanh Long Nguyên Soái", 7700, 5),

        new("tu-quang", "tu-quang", "Tử Quang", 5400, 31, GearWeapons.PerBranch, 12),
        new("viem-de", "tu-quang", "Tử Quang Viêm Đế", 6300, 31, GearWeapons.PerBranch, 12),
        new("long-dang", "tu-quang", "Long Đằng", 7100, 31, GearWeapons.PerBranch, 12),
        new("phung-vu", "tu-quang", "Phụng Vũ", 7800, 31, GearWeapons.PerBranch, 12),

        new("thien-nghia", "thien-nghia", "Diệu Dương, Thiên Nghĩa", 6700, 29, GearWeapons.ThienNghia, 10),
        new("cuu-chau", "thien-nghia", "Cửu Châu", 6800, 29, GearWeapons.ThienNghia, 10),
        new("thong-thien", "thien-nghia", "Thông Thiên", 6900, 29, GearWeapons.ThienNghia, 10),
        new("huyet-sat", "thien-nghia", "Huyết Sát", 8500, 29, GearWeapons.ThienNghia, 10),

        new("tang-kiem", "tang-kiem", "Tàng Kiếm Cao Cấp", 5300, 6),
        new("thien-chi-tang-kiem", "tang-kiem", "Thiên Chi Tàng Kiếm", 6000, 6),
        new("bach-kim", "tang-kiem", "Bạch Kim Viêm Đế", 8700, 3),

        new("sat-thu", "vu-khi", "Vũ khí Sát Thủ", 4900, 18, GearWeapons.Shared18),
        new("sat-tinh", "vu-khi", "Vũ khí Sát Tinh", 8100, 18, GearWeapons.Shared18),
        new("sat-than", "vu-khi", "Vũ khí Sát Thần", 8200, 18, GearWeapons.Shared18),
        new("tuyet-the", "vu-khi", "Vũ khí Tuyệt Thế", 6100, 18, GearWeapons.Shared18),
        new("pha-quan", "vu-khi", "Vũ khí Phá Quân", 6200, 18, GearWeapons.Shared18),
        new("chien-cuong", "vu-khi", "Vũ khí Chiến Cuồng", 7500, 18, GearWeapons.Shared18),
        new("tu-kim", "vu-khi", "Vũ khí Tử Kim", 8300, 16, GearWeapons.Shared18),

        new("dong-phuong", "nhan", "Đông Phương Long Châu", 6400, 3),
        new("thien-dia", "nhan", "Thiên Địa Giới Chỉ", 7200, 3),
        new("nhat-nguyet", "nhan", "Nhật Nguyệt Giới Chỉ", 7203, 3),
        new("vo-cuc", "nhan", "Vô Cực Giới Chỉ", 8400, 3),
        new("minh-tinh", "nhan", "Minh Tinh Giới Chỉ", 8403, 3),

        new("thai-hu", "thai-hu", "Trang sức Thái Hư", 4500, 6),
        new("cuu-thien", "thai-hu", "Trang sức Cửu Thiên", 5200, 6),
        new("huyen-hoang", "thai-hu", "Trang sức Huyền Hoàng", 8800, 6),
        new("hao-nguyet", "thai-hu", "Trang sức Hạo Nguyệt", 8900, 6),

        new("vo-song", "vo-song", "Vô Song Chiến Thần", 9000, 3),
    };

    public static readonly GearLine[] Lines =
    {
        new("chien-truong", "Chiến Trường", "Đổi bằng công trạng, đủ nón, áo, quần, nhẫn và ngọc bội. Dòng này trâu nhất và chống trạng thái bất lợi tốt, hợp người đứng trước. " +
            "Tướng Quân và Nguyên Soái là hai chuỗi riêng, không nâng qua lại. Cuối chuỗi phải chọn Lôi Hổ hoặc Thanh Long.",
            new[] { new[] { "tuong-quan", "thien-chi-tuong-quan", "loi-ho-tuong-quan" }, new[] { "thien-chi-tuong-quan", "thanh-long-tuong-quan" },
                new[] { "nguyen-soai", "thien-chi-nguyen-soai", "loi-ho-nguyen-soai" }, new[] { "thien-chi-nguyen-soai", "thanh-long-nguyen-soai" } }),
        new("tu-quang", "Tử Quang Các", "Mỗi món chỉ dồn vào một tiềm năng nên chọn được đúng thứ nhánh cần. Bù lại, áo làm bạn chịu thêm sát thương cùng loại. " +
            "Từ Viêm Đế có thể lên Long Đằng, hoặc đợi chuyển sinh cao hơn để lên thẳng Phụng Vũ.",
            new[] { new[] { "tu-quang", "viem-de", "long-dang" }, new[] { "viem-de", "phung-vu" } }),
        new("thien-nghia", "Thiên Nghĩa", "Dòng đầy đủ nhất, có cả vũ khí và trang sức, thiên về bạo kích và công kích. Một bộ dùng từ chuyển sinh 2 tới chuyển sinh 10 mà không phải bỏ món nào.",
            new[] { new[] { "thien-nghia", "cuu-chau", "thong-thien", "huyet-sat" } }),
        new("tang-kiem", "Tàng Kiếm Sơn Trang", "Đổi bằng tích lũy Tàng Kiếm, cộng đều mọi tiềm năng nên nhánh nào mặc cũng hợp. Bậc cuối chỉ có nón, áo và quần.",
            new[] { new[] { "tang-kiem", "thien-chi-tang-kiem", "bach-kim" } }),
        new("vu-khi", "Vũ khí ngoài môn phái", "Hai chuỗi vũ khí và dòng Tử Kim đứng riêng. Vũ khí của nhánh nào thì chỉ số nghiêng về nhánh đó.",
            new[] { new[] { "sat-thu", "sat-tinh", "sat-than" }, new[] { "tuyet-the", "pha-quan", "chien-cuong" } }),
        new("nhan", "Nhẫn Đông Phương", "Từ một viên Long Châu tách làm hai hướng: Thiên Địa rồi Vô Cực để tăng sát thương, Nhật Nguyệt rồi Minh Tinh để chịu đòn.",
            new[] { new[] { "dong-phuong", "thien-dia", "vo-cuc" }, new[] { "dong-phuong", "nhat-nguyet", "minh-tinh" } }),
        new("thai-hu", "Trang sức Thái Hư", "Trang sức có sớm nhất trong các chuỗi nâng cấp, mỗi bậc chỉ cần một nguyên liệu nên dễ theo.",
            new[] { new[] { "thai-hu", "cuu-thien", "huyen-hoang", "hao-nguyet" } }),
        new("vo-song", "Vô Song Chiến Thần", "Bộ cao nhất trong game, nhận ở mốc cuối của Hiệp Khách Hành. Không nâng từ bộ nào lên.", Array.Empty<string[]>()),
    };

    private static readonly Dictionary<string, GearFamily> ById = All.ToDictionary(f => f.Id);

    public static GearFamily Get(string id) => ById[id];
    public static GearFamily? Of(int code) => All.FirstOrDefault(f => f.Contains(code));
    public static GearLine LineOf(GearFamily f) => Lines.First(l => l.Id == f.Line);

    /// <summary>Bậc này nâng thẳng từ bậc nào; null khi là bậc đầu.</summary>
    public static GearFamily? PreviousOf(GearFamily f)
    {
        foreach (var path in Lines.SelectMany(l => l.Paths))
            for (int i = 1; i < path.Length; i++)
                if (path[i] == f.Id) return ById[path[i - 1]];
        return null;
    }
}

/// <summary>Một bậc trang bị môn phái của một nhánh.</summary>
public sealed record SectGearTier(string Id, string Name, int[] Codes);

public static class SectGear
{
    /// <summary>Bốn bộ môn phái và vũ khí Trấn Phái của nhánh b2 (1..19), theo thứ tự chuyển sinh.</summary>
    public static IReadOnlyList<SectGearTier> TiersOf(int b2)
    {
        if (b2 is < 1 or > 19) return Array.Empty<SectGearTier>();
        int i = b2 - 1;
        return new SectGearTier[]
        {
            new("so-cap", "Bộ sơ cấp", Enumerable.Range(4201 + 4 * i, 4).ToArray()),
            new("trung-cap", "Bộ trung cấp", Enumerable.Range(4701 + 5 * i, 5).ToArray()),
            new("cao-cap", "Bộ cao cấp", Enumerable.Range(5501 + 5 * i, 5).ToArray()),
            new("hoang-kim", "Bộ Hoàng Kim", Enumerable.Range(7901 + 5 * i, 5).Append(7400 + b2).ToArray()),
            new("tran-phai", "Vũ khí Trấn Phái", new[] { 8600 + b2 }),
        };
    }
}
