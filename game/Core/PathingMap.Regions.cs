using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Vùng liên thông của lưới đi bộ (8 hướng, không cắt góc — cùng luật với Pathfinder). Khối chặn đường của map tạo ra
/// các "túi" kín (lòng bệ tượng, bồn hoa, sân trong): unit sinh vào đó không bao giờ ra được. Dùng vùng để đặt quái/boss/
/// người chơi vào đúng đấu trường.
/// </summary>
public sealed partial class PathingMap
{
    private int[]? _regionOf;
    private List<int>? _regionSizes;

    /// <summary>Nhãn vùng của ô (cx, cy); -1 nếu ô không đi được hoặc ngoài lưới.</summary>
    public int RegionOfCell(int cx, int cy)
    {
        if (!IsCellWalkable(cx, cy)) return -1;
        EnsureRegions();
        return _regionOf![cy * Width + cx];
    }

    /// <summary>Nhãn vùng tại điểm (đã kéo về ô đi được gần nhất nếu điểm nằm trong tường).</summary>
    public int RegionAt(double x, double z)
    {
        var (sx, sz) = SnapToWalkable(x, z);
        var (cx, cy) = WorldToCell(sx, sz);
        return RegionOfCell(cx, cy);
    }

    public int RegionSize(int region)
    {
        EnsureRegions();
        return region >= 0 && region < _regionSizes!.Count ? _regionSizes[region] : 0;
    }

    /// <summary>
    /// Tâm ô gần (x, z) nhất thuộc vùng <paramref name="region"/> trong bán kính <paramref name="maxRadiusCells"/> ô,
    /// hoặc null nếu không có.
    /// </summary>
    public (double x, double z)? NearestInRegion(double x, double z, int region, int maxRadiusCells)
    {
        if (region < 0) return null;
        EnsureRegions();
        var (scx, scy) = WorldToCell(x, z);
        for (int r = 0; r <= maxRadiusCells; r++)
        {
            int bestCx = -1, bestCy = -1;
            int bestD = int.MaxValue;
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                int cx = scx + dx, cy = scy + dy;
                if (!InBounds(cx, cy) || _regionOf![cy * Width + cx] != region) continue;
                int d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; bestCx = cx; bestCy = cy; }
            }
            if (bestCx >= 0) return CellToWorld(bestCx, bestCy);
        }
        return null;
    }

    private void EnsureRegions()
    {
        if (_regionOf != null) return;
        var regionOf = new int[Width * Height];
        Array.Fill(regionOf, -1);
        var sizes = new List<int>();
        var queue = new int[Width * Height];
        for (int start = 0; start < regionOf.Length; start++)
        {
            if (regionOf[start] >= 0 || (Flags[start] & NoWalkBit) != 0) continue;
            int id = sizes.Count;
            int head = 0, tail = 0;
            queue[tail++] = start;
            regionOf[start] = id;
            while (head < tail)
            {
                int cur = queue[head++];
                int x = cur % Width, y = cur / Width;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!IsCellWalkable(nx, ny)) continue;
                    int n = ny * Width + nx;
                    if (regionOf[n] >= 0) continue;
                    if (dx != 0 && dy != 0 && (!IsCellWalkable(nx, y) || !IsCellWalkable(x, ny))) continue;
                    regionOf[n] = id;
                    queue[tail++] = n;
                }
            }
            sizes.Add(tail);
        }
        _regionSizes = sizes;
        _regionOf = regionOf;
    }
}
