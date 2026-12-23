using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Dẫn đường xa trong "thế giới liền mạch": A* trên lưới 0,5 m có ngân sách nút nên không đi hết các lối nối dài hàng trăm mét.
/// Khi đích ở vùng khác, chọn chuỗi đầu đường trên <see cref="WorldLayout.Roads"/> rồi nối các đoạn A* ngắn giữa chúng.
/// Host và dự đoán di chuyển trên máy khách dùng chung hàm này để đi cùng một đường.
/// </summary>
public static class SeamlessRoads
{
    /// <summary>Ngân sách A* của một lệnh đi bằng chuột.</summary>
    public const int MoveOrderNodes = 12000;
    /// <summary>Ngân sách A* cho chặng đầu và chặng cuối trong vùng: từ cổng tới môn phái có khi phải vòng quanh cả ngọn núi.</summary>
    public const int RegionLegNodes = 60000;
    /// <summary>Giữ chuột phải gửi lệnh liên tục tới chỗ trong tầm nhìn; chỉ đích xa hơn mức này (bấm bản đồ nhỏ) mới dùng ngân sách lớn.</summary>
    private const double FarMeters = 60;
    private const double ReachMeters = 1.5;
    /// <summary>Đi trong vùng phải vòng tránh nhà, sông; trên đường nối thì thẳng.</summary>
    private const double RegionDetour = 1.5;

    /// <summary>Đường đi tới đích; không tới được thì trả đoạn gần đích nhất như <see cref="Pathfinder.FindPath"/>.</summary>
    public static List<(double x, double z)> FindPath(PathingMap map, WorldLayout? layout, double x, double z, double goalX, double goalZ)
    {
        var direct = Pathfinder.FindPath(map, x, z, goalX, goalZ, MoveOrderNodes);
        if (layout == null || Reaches(map, direct, goalX, goalZ)) return direct;
        var stops = Stops(layout, (x, z), (goalX, goalZ));
        if (stops.Count == 0) return direct;

        var path = new List<(double x, double z)>();
        var at = (x, z);
        int regionNodes = double.Hypot(goalX - x, goalZ - z) > FarMeters ? RegionLegNodes : MoveOrderNodes;
        for (int i = 0; i <= stops.Count; i++)
        {
            bool last = i == stops.Count;
            var (toX, toZ) = last ? (goalX, goalZ) : map.SnapToWalkable(stops[i].x, stops[i].z, 8);
            var leg = Pathfinder.FindPath(map, at.x, at.z, toX, toZ, last || i == 0 ? regionNodes : MoveOrderNodes);
            if (leg.Count == 0) break;
            path.AddRange(leg);
            at = leg[^1];
            if (!Reaches(map, leg, toX, toZ)) break;
        }
        return path.Count > 0 ? path : direct;
    }

    public static bool Reaches(PathingMap map, List<(double x, double z)> path, double goalX, double goalZ)
    {
        if (path.Count == 0) return false;
        var (gx, gz) = map.SnapToWalkable(goalX, goalZ, 24);
        return double.Hypot(path[^1].x - gx, path[^1].z - gz) < ReachMeters;
    }

    /// <summary>Các đầu đường phải đi qua (mét); rỗng nếu hai điểm cùng vùng hoặc có điểm không thuộc phần đất đã nối.</summary>
    public static List<(double x, double z)> Stops(WorldLayout l, (double x, double z) from, (double x, double z) to)
    {
        var none = new List<(double x, double z)>();
        var nodes = new List<(double X, double Y)>();
        int Node(double tx, double ty)
        {
            int i = nodes.FindIndex(n => double.Hypot(n.X - tx, n.Y - ty) < .5);
            if (i >= 0) return i;
            nodes.Add((tx, ty));
            return nodes.Count - 1;
        }
        var edges = l.Roads.Select(r => (a: Node(r.X1, r.Y1), b: Node(r.X2, r.Y2), cost: double.Hypot(r.X2 - r.X1, r.Y2 - r.Y1))).ToList();
        foreach (var g in l.Guides) edges.Add((Node(g.X1, g.Y1), Node(g.X2, g.Y2), double.Hypot(g.X2 - g.X1, g.Y2 - g.Y1)));
        var guided = l.Guides.SelectMany(g => new[] { Node(g.X1, g.Y1), Node(g.X2, g.Y2) }).ToHashSet();
        // Nút cổng của mỗi vùng: trong vùng có chặng dẫn đường thì chỉ đi theo các chặng đó.
        var gates = l.Blocks.Select(b => Enumerable.Range(0, nodes.Count).Where(i => WorldLayout.RectDistance(b, nodes[i].X, nodes[i].Y) < 2).ToList()).ToList();
        foreach (var g in gates.Where(g => !g.Any(guided.Contains)))
            foreach (int a in g)
                foreach (int b in g.Where(b => b > a))
                    edges.Add((a, b, RegionDetour * Distance(nodes[a], nodes[b])));

        var (start, startBlock) = Attach(from);
        var (goal, goalBlock) = Attach(to);
        if (start.Count == 0 || goal.Count == 0 || (startBlock >= 0 && startBlock == goalBlock)) return none;

        var cost = Enumerable.Repeat(double.MaxValue, nodes.Count).ToArray();
        var previous = Enumerable.Repeat(-1, nodes.Count).ToArray();
        foreach (var (i, d) in start) cost[i] = d;
        for (bool changed = true; changed;)
        {
            changed = false;
            foreach (var (a, b, d) in edges)
                foreach (var (u, v) in new[] { (a, b), (b, a) })
                    if (cost[u] < double.MaxValue && cost[u] + d < cost[v] - 1e-9) { cost[v] = cost[u] + d; previous[v] = u; changed = true; }
        }
        int at = goal.MinBy(g => cost[g.node] == double.MaxValue ? double.MaxValue : cost[g.node] + g.cost).node;
        if (cost[at] == double.MaxValue) return none;
        var stops = new List<(double x, double z)>();
        for (; at >= 0; at = previous[at])
            stops.Add((nodes[at].X * WorldLayout.TileMeters - WorldLayout.HalfExtent, WorldLayout.HalfExtent - nodes[at].Y * WorldLayout.TileMeters));
        stops.Reverse();
        return stops;

        // Điểm trong vùng nối với mọi cổng của vùng đó, điểm trên đường nối với hai đầu đoạn đường gần nhất.
        (List<(int node, double cost)>, int block) Attach((double x, double z) p)
        {
            var t = (X: (p.x + WorldLayout.HalfExtent) / WorldLayout.TileMeters, Y: (WorldLayout.HalfExtent - p.z) / WorldLayout.TileMeters);
            for (int i = 0; i < l.Blocks.Count; i++)
                if (l.Blocks[i].ContainsDst(t.X, t.Y))
                    return (gates[i].Select(n => (n, RegionDetour * Distance(t, nodes[n]))).ToList(), i);
            var road = l.Roads.MinBy(r => r.Distance(t.X, t.Y) - r.HalfWidth)!;
            if (road.Distance(t.X, t.Y) > road.HalfWidth + 3) return (new(), -1);
            return (new[] { Node(road.X1, road.Y1), Node(road.X2, road.Y2) }.Select(n => (n, Distance(t, nodes[n]))).ToList(), -1);
        }
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b) => double.Hypot(a.X - b.X, a.Y - b.Y);
}
