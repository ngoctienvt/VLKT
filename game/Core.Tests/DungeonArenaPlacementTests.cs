using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DungeonArenaPlacementTests
{
    private static readonly string RawDir = TestPaths.RawDir;
    private static readonly string DungeonsJson = Path.Combine(TestPaths.ContentDir, "dungeons.json");

    private static PathingMap Grid()
    {
        var flags = new byte[40 * 40];
        return new PathingMap(40, 40, -640, -640, 32.0, flags);
    }

    [Fact]
    public void EnclosedPocket_IsSeparateRegion_AndSpawnInsideIsPulledOut()
    {
        var map = Grid();
        // Hollow 8x8 box of walls (cells 10..17) around a walkable pocket.
        for (int i = 10; i <= 17; i++)
        {
            map.Flags[10 * 40 + i] |= PathingMap.NoWalkBit;
            map.Flags[17 * 40 + i] |= PathingMap.NoWalkBit;
            map.Flags[i * 40 + 10] |= PathingMap.NoWalkBit;
            map.Flags[i * 40 + 17] |= PathingMap.NoWalkBit;
        }
        var (insideX, insideZ) = map.CellToWorld(13, 13);
        var (outsideX, outsideZ) = map.CellToWorld(25, 25);
        int pocket = map.RegionAt(insideX, insideZ);
        int open = map.RegionAt(outsideX, outsideZ);
        Assert.NotEqual(pocket, open);
        Assert.True(map.RegionSize(open) > map.RegionSize(pocket));

        // Mob centre inside the pocket, player outside: the arena is the big open region.
        int arena = DungeonArenaPlacement.ArenaRegion(map, outsideX, outsideZ, insideX, insideZ, null, null);
        Assert.Equal(open, arena);
        var (rx, rz) = DungeonArenaPlacement.Resolve(map, arena, insideX, insideZ);
        Assert.Equal(open, map.RegionAt(rx, rz));
        Assert.True(map.IsWalkable(rx, rz));
    }

    /// <summary>Mọi điểm sinh quái (vòng rải tới 10 m), boss và người chơi của mọi ải đều rơi vào đấu trường của ải.</summary>
    [Fact]
    public void RealMap_EveryDungeonStageSpawn_LandsInStageArena()
    {
        if (!File.Exists(Path.Combine(RawDir, "pathing-baked.bin")) || !File.Exists(DungeonsJson)) return;
        var map = PathingMap.LoadFromRaw(RawDir)!;
        var dungeons = JsonSerializer.Deserialize<List<DungeonDefinition>>(File.ReadAllText(DungeonsJson),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        var failures = new List<string>();
        foreach (var d in dungeons)
        for (int si = 0; si < d.Stages.Count; si++)
        {
            var s = d.Stages[si];
            double px = s.PlayerSpawnX ?? d.EntryX, pz = s.PlayerSpawnZ ?? d.EntryZ;
            int arena = DungeonArenaPlacement.ArenaRegion(map, px, pz, s.MobCenterX, s.MobCenterZ, s.BossSpawnX, s.BossSpawnZ);

            var points = new List<(string what, double x, double z)> { ("player", px, pz) };
            if (s.BossSpawnX is double bx && s.BossSpawnZ is double bz) points.Add(("boss", bx, bz));
            if (s.MobCenterX is double mx && s.MobCenterZ is double mz)
                for (int a = 0; a < 24; a++)
                for (double r = 0; r <= 10; r += 2.5)
                    points.Add(("mob", mx + Math.Cos(a * Math.PI / 12) * r, mz + Math.Sin(a * Math.PI / 12) * r));

            foreach (var (what, x, z) in points)
            {
                var (rx, rz) = DungeonArenaPlacement.Resolve(map, arena, x, z);
                if (!map.IsWalkable(rx, rz)) { failures.Add($"{d.Id}#{si} {what} ({x:F1},{z:F1}) not walkable"); continue; }
                int region = map.RegionAt(rx, rz);
                // Mê cung cố ý tách vùng: chấp nhận khi không có ô đấu trường trong 20 m (Resolve giữ nguyên điểm),
                // nhưng không bao giờ được rơi vào túi kín nhỏ hơn đấu trường.
                if (region != arena && map.RegionSize(region) < map.RegionSize(arena)
                    && map.NearestInRegion(x, z, arena, DungeonArenaPlacement.SnapRadiusCells) != null)
                    failures.Add($"{d.Id}#{si} {what} ({x:F1},{z:F1}) -> region size {map.RegionSize(region)} vs arena {map.RegionSize(arena)}");
            }
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }
}
