using System;
using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class MapPortalsTests
{
    private const string RawDir = "E:/VoLamKyTruyen/data/raw";

    [Fact]
    public void FindEntered_TriggersOnlyWhenSteppingIntoPortal()
    {
        var portals = new MapPortals(new[] { new MapPortal("A->B", 0, 0, 1.25, 1.25, 20, 0) });
        Assert.Null(portals.FindEntered(3, 0, ""));
        var entered = portals.FindEntered(1.0, 0.5, "");
        Assert.NotNull(entered);
        Assert.Equal(20, entered!.DstX);
        // Still standing in the same portal next tick: no re-trigger.
        Assert.Null(portals.FindEntered(0.5, 0.5, "A->B"));
    }

    [Fact]
    public void RealMap_BienKinhEastGate_IsPortalAcrossSolidWall()
    {
        if (!File.Exists(Path.Combine(RawDir, "map-portals.json")) || !File.Exists(Path.Combine(RawDir, "pathing-baked.bin"))) return;
        var portals = MapPortals.LoadFromRaw(RawDir);
        var map = PathingMap.LoadFromRaw(RawDir)!;

        var east = portals.All.Single(p => p.Id == "A->D7");
        // The town side of the gate is reachable on foot from the town spawn and lands in the gate tile.
        var toGate = Pathfinder.FindPath(map, -316.0, 328.0, east.SrcX, east.SrcZ, 12000);
        Assert.NotEmpty(toGate);
        Assert.True(east.Contains(toGate[^1].x, toGate[^1].z));
        // The gate destination is outside the wall: walking there directly is impossible, the portal is the way.
        Assert.True(map.IsWalkable(east.DstX, east.DstZ));
        var direct = Pathfinder.FindPath(map, east.SrcX, east.SrcZ, east.DstX, east.DstZ, 12000);
        Assert.True(direct.Count == 0 || double.Hypot(direct[^1].x - east.DstX, direct[^1].z - east.DstZ) > 1.5);
    }

    [Fact]
    public void RealMap_EveryPortalSourceAndDestinationIsStandable()
    {
        if (!File.Exists(Path.Combine(RawDir, "map-portals.json")) || !File.Exists(Path.Combine(RawDir, "pathing-baked.bin"))) return;
        var portals = MapPortals.LoadFromRaw(RawDir);
        var map = PathingMap.LoadFromRaw(RawDir)!;
        Assert.True(portals.All.Count >= 50);
        var bad = portals.All
            .Where(p => !Enumerable.Range(0, 25).Any(i =>
                map.IsWalkable(p.SrcX + (i % 5 - 2) * p.HalfW / 2, p.SrcZ + (i / 5 - 2) * p.HalfD / 2)))
            .Select(p => p.Id).ToList();
        Assert.True(bad.Count == 0, "portal tiles fully inside walls: " + string.Join(", ", bad));
    }
}
