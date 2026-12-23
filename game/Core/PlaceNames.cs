namespace VLKT.Core;

/// <summary>Gọi tên một toạ độ theo nơi Xa Phu tới được gần nhất, toạ độ mét Godot (+X đông, +Z nam).</summary>
public static class PlaceNames
{
    /// <summary>Đọc lại mỗi lần gọi vì toạ độ đổi theo cách xếp thế giới của phòng.</summary>
    public static IEnumerable<(string Name, double X, double Z)> All()
    {
        foreach (var a in XaPhuAreas.All) yield return (a.Name, a.Point.X, a.Point.Z);
        for (int f = 1; f <= 13; f++)
            if (XaPhuTeleport.ForJassIndex(f) is { } d)
                foreach (var p in d.Points) yield return (d.Name, p.X, p.Z);
    }

    /// <summary>Tên nơi gần nhất, kèm hướng và khoảng cách khi không đứng ngay đó. Rỗng khi xa hơn <paramref name="maxMeters"/>.</summary>
    public static string Describe(IEnumerable<(string Name, double X, double Z)> places, double x, double z, double maxMeters = double.PositiveInfinity)
    {
        var (name, px, pz) = places.MinBy(p => double.Hypot(p.X - x, p.Z - z));
        double dist = double.Hypot(px - x, pz - z);
        if (dist <= XaPhuAreas.HereRadius) return name;
        return dist > maxMeters ? "" : $"{Direction(x - px, z - pz)} {name}, cách khoảng {Math.Round(dist / 10) * 10:0} m";
    }

    /// <summary>Nơi thu thập nguyên liệu cấp này của một nghề (khóa như "Eitn").</summary>
    public static string GatherPlace(string skillKey, int tier) =>
        GatherNodes.Regions.FirstOrDefault(r => r.Skill.Key == skillKey && r.Tier == tier) is { } region
            ? Describe(All(), region.Center.X, region.Center.Z) : "";

    private static string Direction(double dx, double dz)
    {
        string[] dirs = { "phía đông", "phía đông nam", "phía nam", "phía tây nam", "phía tây", "phía tây bắc", "phía bắc", "phía đông bắc" };
        return dirs[((int)Math.Round(Math.Atan2(dz, dx) / (Math.PI / 4)) + 8) % 8];
    }
}
