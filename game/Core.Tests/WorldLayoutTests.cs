using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Bố cục "thế giới liền mạch". Gọi thẳng layout thay vì đặt WorldLayout.Active, vì các test chạy song song.</summary>
public class WorldLayoutTests
{
    private static readonly WorldLayout L = WorldLayout.Trial;
    private static readonly string RawDir = TestPaths.RawDir;

    [Fact]
    public void Default_IsOriginalMap()
    {
        Assert.Null(WorldLayout.Active);
        Assert.Equal((-316.0, 328.0), WorldLayout.Map(-316, 328));
        Assert.Equal((-316.0, 328.0), WorldLayout.ForSave(-316, 328));
    }

    [Theory]
    // Quảng trường Biện Kinh: dời 162 ô đông, 516 ô bắc. Thiếu Lâm: 101, 667. Nga My: -179, 585.
    [InlineData(-316, 328, 8, -704)]
    [InlineData(-71, 323, 131, -1011)]
    [InlineData(246, 238, -112, -932)]
    // Vùng không dời
    [InlineData(100, -72, 100, -72)]
    public void Forward_MovesPointsWithTheirRegion_AndBackwardReturns(double x, double z, double nx, double nz)
    {
        Assert.Equal((nx, nz), L.Forward(x, z));
        Assert.Equal((nx, nz), L.Forward(nx, nz));     // đổi hai lần vẫn vậy
        Assert.Equal((x, z), L.Backward(nx, nz));
        Assert.Equal((x, z), L.BackwardClamped(nx, nz));
    }

    [Fact]
    public void Save_OnJoiningLand_UsesNearestRegionOnOriginalMap()
    {
        // Ô (230, 656) nằm giữa Biện Kinh và Nga My.
        double x = 230 * 2 - 480, z = 480 - 656 * 2;
        Assert.Equal((x, z), L.Backward(x, z));
        var (sx, sz) = L.BackwardClamped(x, z);
        Assert.Equal((-344.0, 218.0), (sx, sz));
        Assert.Contains(L.Blocks, b => b.ContainsSrc((sx + 480) / 2, (480 - sz) / 2));
    }

    [Fact]
    public void Blocks_DoNotOverlapEachOtherOrTheOldMap()
    {
        foreach (var a in L.Blocks)
        {
            Assert.True(a.DstY > WorldLayout.SourceTiles && a.DstY + a.Height <= L.TilesY && a.DstX >= 0 && a.DstX + a.Width <= L.TilesX);
            foreach (var b in L.Blocks.Where(b => b != a))
                Assert.True(a.DstX + a.Width <= b.DstX || b.DstX + b.Width <= a.DstX || a.DstY + a.Height <= b.DstY || b.DstY + b.Height <= a.DstY);
        }
    }

    [Fact]
    public void RealMap_FourGatesBecomeRoads_OthersMoveWithTheirRegion()
    {
        var raw = MapPortals.LoadRawPoints(RawDir);
        if (raw.Count == 0) return;
        var moved = MapPortals.ForLayout(raw, L);
        Assert.Equal(raw.Count - 4, moved.All.Count);
        var east = moved.All.Single(p => p.Id == "A->D7");
        var before = raw.Single(p => p.Id == "A->D7");
        Assert.Equal((before.SrcX + 324, before.SrcZ - 1032), (east.SrcX, east.SrcZ));

        if (LoadMap() is not { } map) return;
        var bad = moved.All.Where(p => !map.IsWalkable(p.DstX, p.DstZ) && RawWalkable(raw, p.Id)).Select(p => p.Id).ToList();
        Assert.True(bad.Count == 0, "destinations inside walls: " + string.Join(", ", bad));
    }

    [Fact]
    public void RealMap_ThreeRegionsAreOneWalkableLand()
    {
        if (LoadMap() is not { } map) return;
        var raw = MapPortals.LoadRawPoints(RawDir);
        var region = Flood(map, raw, "P->D2");
        foreach (string gate in L.RemovedPortals)
        {
            var p = raw.Single(q => q.Id == gate);
            foreach (var (x, z) in new[] { L.Forward(p.SrcX, p.SrcZ), L.Forward(p.DstX, p.DstZ) })
            {
                var (sx, sz) = map.SnapToWalkable(x, z, 8);
                var (cx, cy) = map.WorldToCell(sx, sz);
                Assert.True(region[cy * map.Width + cx], $"{gate} ({x:0.0}, {z:0.0}) is cut off");
            }
        }
        // Lối đi không thông ra biên hay sang map cũ
        for (int i = 0; i < region.Length; i++)
        {
            if (!region[i]) continue;
            double tx = i % map.Width / 4.0, ty = i / map.Width / 4.0;
            double d = Math.Min(L.Blocks.Min(b => WorldLayout.RectDistance(b, tx, ty)),
                L.Roads.Min(r => SeamlessTerrain.SegmentDistance(tx, ty, r) - SeamlessTerrain.RoadHalfWidth - 2));
            Assert.True(d <= .5, $"walkable tile {tx}, {ty} outside the regions and roads");
        }
    }

    [Theory]
    [InlineData("P->D2")]
    [InlineData("w->Dg")]
    public void RealMap_PathfinderWalksFromOneRegionToTheOther(string gate)
    {
        if (LoadMap() is not { } map) return;
        var p = MapPortals.LoadRawPoints(RawDir).Single(q => q.Id == gate);
        var (ax, az) = L.Forward(p.SrcX, p.SrcZ);
        var (bx, bz) = L.Forward(p.DstX, p.DstZ);
        (ax, az) = map.SnapToWalkable(ax, az, 8);
        (bx, bz) = map.SnapToWalkable(bx, bz, 8);
        var path = Pathfinder.FindPath(map, ax, az, bx, bz, 12000);
        Assert.NotEmpty(path);
        Assert.True(double.Hypot(path[^1].x - bx, path[^1].z - bz) < 1.5);
    }

    [Fact]
    public void RealMap_JoiningLandMeetsRegionEdges_AndRegionsKeepTheirHeights()
    {
        if (LoadTerrain() is not { } src) return;
        var t = SeamlessTerrain.Build(src, L, new[] { "Adrg" });
        Assert.Equal((481, 801), (t.Width, t.Height));
        foreach (var b in L.Blocks)
            for (int y = 0; y <= b.Height; y += 7)
                for (int x = 0; x <= b.Width; x += 7)
                    Assert.Equal(src.GroundHeight[(b.SrcY + y) * src.Width + b.SrcX + x], t.GroundHeight[(b.DstY + y) * t.Width + b.DstX + x]);
        // Trên hai lối đi, độ dốc giữa hai đỉnh kề nhau luôn đi được (dưới 1 m trên 2 m).
        foreach (var r in L.Roads)
        {
            double prev = double.NaN, len = double.Hypot(r.X2 - r.X1, r.Y2 - r.Y1);
            for (double s = 0; s <= len; s += 1)
            {
                double h = SeamlessTerrain.SampleHeight(t, r.X1 + (r.X2 - r.X1) * s / len, r.Y1 + (r.Y2 - r.Y1) * s / len);
                if (!double.IsNaN(prev)) Assert.True(Math.Abs(h - prev) < 64, $"step {h - prev:0} at {s:0} of road {r}");
                prev = h;
            }
        }
    }

    private static bool RawWalkable(System.Collections.Generic.List<MapPortal> raw, string id)
    {
        var p = raw.Single(q => q.Id == id);
        return PathingMap.LoadFromRaw(RawDir)!.IsWalkable(p.DstX, p.DstZ);
    }

    private static PathingMap? LoadMap()
    {
        if (PathingMap.LoadFromRaw(RawDir) is not { } m) return null;
        return new PathingMap(L.TilesX * 4, L.TilesY * 4, m.OffsetX, m.OffsetY, m.CellWc3Size, SeamlessTerrain.BuildPathing(m.Flags, L));
    }

    [Theory]
    [InlineData("Sai phiên bản/giao thức/dữ liệu! Host=1.0/p9/lm1/ABCD, bạn=1.0/p9/ABCD", true)]
    [InlineData("Sai phiên bản/giao thức/dữ liệu! Host=1.0/p9/ABCD, bạn=1.0/p9/lm1/ABCD", false)]
    [InlineData("Phòng đã đủ người.", null)]
    public void HostUsesLayout_ReadsTheHostSideOfARejection(string message, bool? expected)
        => Assert.Equal(expected, WorldLayout.HostUsesLayout(message));

    private static bool[] Flood(PathingMap map, System.Collections.Generic.List<MapPortal> raw, string gate)
    {
        var p = raw.Single(q => q.Id == gate);
        var (x, z) = L.Forward(p.SrcX, p.SrcZ);
        (x, z) = map.SnapToWalkable(x, z, 8);
        var (cx, cy) = map.WorldToCell(x, z);
        var seen = new bool[map.Width * map.Height];
        var stack = new System.Collections.Generic.Stack<int>();
        stack.Push(cy * map.Width + cx);
        while (stack.Count > 0)
        {
            int i = stack.Pop();
            if (seen[i] || (map.Flags[i] & PathingMap.NoWalkBit) != 0) continue;
            seen[i] = true;
            int px = i % map.Width;
            if (px > 0) stack.Push(i - 1);
            if (px < map.Width - 1) stack.Push(i + 1);
            if (i >= map.Width) stack.Push(i - map.Width);
            if (i + map.Width < seen.Length) stack.Push(i + map.Width);
        }
        return seen;
    }

    private static TerrainLayers? LoadTerrain()
    {
        string json = Path.Combine(RawDir, "terrain.json"), bin = Path.Combine(RawDir, "terrain.bin");
        if (!File.Exists(json) || !File.Exists(bin)) return null;
        using var doc = JsonDocument.Parse(File.ReadAllText(json));
        var t = TerrainLayers.Allocate(doc.RootElement.GetProperty("cellsX").GetInt32(), doc.RootElement.GetProperty("cellsY").GetInt32(), false);
        byte[] raw = File.ReadAllBytes(bin);
        int n = t.Width * t.Height;
        Buffer.BlockCopy(raw, 0, t.GroundHeight, 0, n * 4);
        Buffer.BlockCopy(raw, n * 4, t.WaterLevel, 0, n * 4);
        int o = n * 8;
        foreach (var a in new[] { t.GroundTexture, t.GroundVariation, t.CliffTexture, t.LayerHeight, t.Flags }) { Array.Copy(raw, o, a, 0, n); o += n; }
        return t;
    }
}
