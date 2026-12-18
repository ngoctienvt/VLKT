namespace VLKT.Core;

/// <summary>
/// Đặt người chơi/quái/boss của ải phụ bản vào đúng "đấu trường" (vùng liên thông) của ải. Khối chặn đường tạo các túi kín
/// (lòng bệ tượng ở Tây Hạ Nhất Phẩm Đường...) và vài điểm gốc nằm ngay trên đường tường; điểm rơi vào túi hoặc phía sai
/// của tường được kéo về ô gần nhất của đấu trường.
/// </summary>
public static class DungeonArenaPlacement
{
    /// <summary>Chỉ kéo về đấu trường nếu có ô của nó trong bán kính này (40 ô = 20 m); mê cung cố ý tách vùng giữ nguyên.</summary>
    public const int SnapRadiusCells = 40;

    /// <summary>
    /// Vùng đấu trường: vùng lớn nhất trong các điểm người chơi / tâm quái / boss của ải. Túi kín luôn nhỏ hơn sân đấu chứa
    /// nó, nên điểm rơi vào túi không bao giờ được chọn làm đấu trường.
    /// </summary>
    public static int ArenaRegion(PathingMap map, double playerX, double playerZ,
        double? mobX, double? mobZ, double? bossX, double? bossZ)
    {
        int best = map.RegionAt(playerX, playerZ);
        foreach (var (x, z) in new[] { (mobX, mobZ), (bossX, bossZ) })
        {
            if (x is not double cx || z is not double cz) continue;
            int r = map.RegionAt(cx, cz);
            if (map.RegionSize(r) > map.RegionSize(best)) best = r;
        }
        return best;
    }

    /// <summary>Điểm đi được gần (x, z), ưu tiên trong đấu trường; không có ô đấu trường trong 20 m thì giữ điểm đi được gần nhất.</summary>
    public static (double x, double z) Resolve(PathingMap map, int arenaRegion, double x, double z)
    {
        var plain = map.SnapToWalkable(x, z, 28);
        if (arenaRegion < 0 || map.RegionAt(plain.x, plain.z) == arenaRegion) return plain;
        return map.NearestInRegion(x, z, arenaRegion, SnapRadiusCells) ?? plain;
    }
}
