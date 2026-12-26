namespace VLKT.Core;

/// <summary>Gọi tên một toạ độ theo nơi Xa Phu tới được gần nhất, toạ độ mét Godot (+X đông, +Z nam).</summary>
public static class PlaceNames
{
    /// <summary>Đọc lại mỗi lần gọi vì toạ độ đổi theo cách xếp thế giới của phòng.</summary>
    public static IEnumerable<(string Name, double X, double Z)> All() => All(WorldLayout.Active);

    /// <summary>XaPhuAreas ghi toạ độ map gốc nên phải đổi sang bố cục đang dùng, như điểm thu thập và quái.</summary>
    public static IEnumerable<(string Name, double X, double Z)> All(WorldLayout? layout)
    {
        (double X, double Z) At(double x, double z) => layout?.Forward(x, z) ?? (x, z);
        foreach (var a in XaPhuAreas.All)
        {
            var p = At(a.Point.X, a.Point.Z);
            yield return (a.Name, p.X, p.Z);
        }
        for (int f = 1; f <= 13; f++)
            if (XaPhuTeleport.ForJassIndex(f) is { } d)
                foreach (var raw in d.Points)
                {
                    var p = At(raw.X, raw.Z);
                    yield return (d.Name, p.X, p.Z);
                }
    }

    /// <summary>Tên nơi gần nhất, kèm hướng và khoảng cách khi không đứng ngay đó. Rỗng khi xa hơn <paramref name="maxMeters"/>.</summary>
    public static string Describe(IEnumerable<(string Name, double X, double Z)> places, double x, double z, double maxMeters = double.PositiveInfinity)
    {
        var (name, px, pz) = places.MinBy(p => double.Hypot(p.X - x, p.Z - z));
        double dist = double.Hypot(px - x, pz - z);
        if (dist <= XaPhuAreas.HereRadius) return name;
        return dist > maxMeters ? "" : $"{Direction(x - px, z - pz)} {name}, cách khoảng {Math.Round(dist / 10) * 10:0} m";
    }

    /// <summary>Chỗ đứng của NPC / quái: ngay nơi đó thì chỉ tên, xa hơn thì kèm hướng, ví dụ "phía bắc Biện Kinh".</summary>
    public static string Around(IEnumerable<(string Name, double X, double Z)> places, double x, double z)
    {
        var (name, px, pz) = places.MinBy(p => double.Hypot(p.X - x, p.Z - z));
        return double.Hypot(px - x, pz - z) <= XaPhuAreas.HereRadius ? name : $"{Direction(x - px, z - pz)} {name}";
    }

    /// <summary>
    /// Vị trí nguyên liệu cấp 1..10 theo bảng của map gốc (reference/wiki/tinhnang__kynangsong.txt).
    /// Không suy từ nơi gần nhất: hai vùng cạnh nhau có thể cách nhau một vách núi nên tên suy ra dễ sai.
    /// </summary>
    private static readonly Dictionary<string, string[]> GatherPlaces = new()
    {
        ["Eitn"] = new[] { "Nam Biện Kinh", "Dã Trư Lâm - Cái Bang", "Linh Bảo Sơn", "Đào Hoa Đảo", "Giang Tân Thôn",
            "Tây Bắc Biện Kinh", "Đại Thảo Nguyên", "Phong Ma Động", "Miêu Lĩnh", "Phong Đô Quỷ Thành" },
        ["KW7k"] = new[] { "Đông Biện Kinh", "Điểm Thương Sơn - Đường Môn", "Vũ Lăng Sơn - Nga My", "Tây Biện Kinh", "Võ Đang",
            "Vân Mộng Trạch - Ngũ Độc", "Thiếu Lâm", "Trúc Ty Động", "Long Nhãn Động", "Tây Song Bản Nạp Nam" },
        ["Hz6S"] = new[] { "Nam Biện Kinh", "Dã Trư Lâm - Cái Bang", "Vũ Lăng Sơn - Nga My", "Hạnh Hoa Thôn", "Giang Tân Thôn",
            "Phục Ngưu Sơn", "Thiếu Lâm", "Ngũ Độc Mê Cung", "Tây Song Bản Nạp Bắc", "Phong Đô Quỷ Thành" },
        ["D2NK"] = new[] { "Đông Biện Kinh", "Điểm Thương Sơn - Đường Môn", "Linh Bảo Sơn", "Vũ Lăng Sơn", "Võ Đang",
            "Nhị Long Sơn", "Bắc Biện Kinh", "Mật Thất Thiếu Lâm", "Phụng Nhãn Động", "Tây Song Bản Nạp Nam" },
        ["KjFc"] = new[] { "Tây Biện Kinh", "Hạnh Hoa Thôn", "Vân Mộng Trạch", "Nhị Long Sơn", "Phục Ngưu Sơn",
            "Trúc Ty Động", "Tây Song Bản Nạp Bắc", "Phụng Nhãn Động", "Long Nhãn Động", "Ngũ Độc Mê Cung" },
    };

    /// <summary>Nơi thu thập nguyên liệu cấp này của một nghề (khóa như "Eitn"); rỗng nếu không có.</summary>
    public static string GatherPlace(string skillKey, int tier) =>
        GatherPlaces.TryGetValue(skillKey, out var places) && tier >= 1 && tier <= places.Length ? places[tier - 1] : "";

    private static string Direction(double dx, double dz)
    {
        string[] dirs = { "phía đông", "phía đông nam", "phía nam", "phía tây nam", "phía tây", "phía tây bắc", "phía bắc", "phía đông bắc" };
        return dirs[((int)Math.Round(Math.Atan2(dz, dx) / (Math.PI / 4)) + 8) % 8];
    }
}
