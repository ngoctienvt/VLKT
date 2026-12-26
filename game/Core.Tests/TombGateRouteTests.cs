using System;
using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;
using Xunit.Abstractions;

namespace VLKT.Core.Tests;

/// <summary>Tần Lăng không có NPC đăng ký: phải đi bộ được từ cổng vào khu tới lối vào tầng 2.</summary>
public class TombGateRouteTests(ITestOutputHelper log)
{
    [Fact]
    public void TombGateIsReachableOnFootFromTheTombPortal()
    {
        if (!File.Exists(Path.Combine(TestPaths.RawDir, "pathing-baked.bin"))) return;
        var map = PathingMap.LoadFromRaw(TestPaths.RawDir)!;
        var stage = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Dungeons["tan_lang"].Stages[0];
        var arrive = XaPhuAreas.Find("tan_lang")!.Point;
        var from = map.SnapToWalkable(arrive.X, arrive.Z);
        var gate = map.SnapToWalkable(stage.BossSpawnX!.Value, stage.BossSpawnZ!.Value);

        Assert.True(double.Hypot(gate.x - stage.BossSpawnX.Value, gate.z - stage.BossSpawnZ.Value) < 2);
        log.WriteLine($"from {from} r{map.RegionAt(from.x, from.z)} gate {gate} r{map.RegionAt(gate.x, gate.z)}");
        Assert.Equal(map.RegionAt(from.x, from.z), map.RegionAt(gate.x, gate.z));
    }
}
