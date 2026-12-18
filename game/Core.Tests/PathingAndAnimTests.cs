using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class PathingAndAnimTests
{
    private static PathingMap CreateTestGrid(int w = 40, int h = 40)
    {
        // Offset (-640, -640), cellWc3 = 32 (0.5m/cell) -> world [-10m..+10m]
        var flags = new byte[w * h];
        Array.Fill(flags, (byte)0x40); // walkable dry land
        return new PathingMap(w, h, -640, -640, 32.0, flags);
    }

    private static void BlockCell(PathingMap map, int cx, int cy)
    {
        map.Flags[cy * map.Width + cx] |= PathingMap.NoWalkBit;
    }

    [Fact]
    public void PathingMap_WallSliding_And_ClampDash()
    {
        var map = CreateTestGrid();
        // Vertical wall at cx = 20 (x = 0.25m)
        for (int y = 0; y < 40; y++) BlockCell(map, 20, y);

        Assert.True(map.IsWalkable(-2.0, 0.0));
        Assert.False(map.IsWalkable(0.25, 0.0));

        // Moving diagonally into the wall from a walkable point slides along Z without crossing X >= 0
        bool moved = map.TryResolveStep(-0.45, 0.0, 0.2, 0.5, PathingMap.DefaultActorRadius, out double rx, out double rz);
        Assert.True(moved);
        Assert.True(rx < 0.0);
        Assert.True(rz > 0.1);

        // Dash stops cleanly before the wall
        var (dx, dz) = map.ClampDash(-2.0, 0.0, 4.0, 0.0, maxDist: 6.0);
        Assert.True(dx < 0.0);
        Assert.True(map.IsWalkable(dx, dz));
    }

    [Fact]
    public void Pathfinder_RoutesAroundWall_ThroughDoorway()
    {
        var map = CreateTestGrid();
        // Wall at cx = 20 from cy = 0..39, with a 3-cell doorway at cy = 28..30
        for (int y = 0; y < 40; y++)
        {
            if (y >= 28 && y <= 30) continue;
            BlockCell(map, 20, y);
        }

        var (sx, sz) = map.CellToWorld(15, 20);
        var (gx, gz) = map.CellToWorld(25, 20);
        var path = Pathfinder.FindPath(map, sx, sz, gx, gz);

        Assert.NotEmpty(path);
        // Must end at goal
        var last = path[^1];
        Assert.True(double.Hypot(last.x - gx, last.z - gz) < 0.5);
        // Must have detoured up through the doorway (not straight across wall)
        Assert.True(path.Count >= 2);
        foreach (var pt in path)
        {
            var (cx, cy) = map.WorldToCell(pt.x, pt.z);
            Assert.True(map.IsCellWalkable(cx, cy));
        }
    }

    [Fact]
    public void PathingMap_RealBakedMap_BienKinhSpawnWalkable()
    {
        const string rawDir = "E:/VoLamKyTruyen/data/raw";
        if (!File.Exists(Path.Combine(rawDir, "pathing-baked.bin"))) return;

        var map = PathingMap.LoadFromRaw(rawDir);
        Assert.NotNull(map);
        Assert.Equal(1920, map!.Width);
        Assert.Equal(1920, map.Height);
        Assert.True(map.IsWalkable(-316.0, 328.0));

        // Short A* walk across Bien Kinh plaza
        var path = Pathfinder.FindPath(map, -316.0, 328.0, -310.0, 328.0);
        Assert.NotEmpty(path);
    }

    [Fact]
    public void PathingMap_RealBakedMap_HasMapPathingBlockers_AndPathsKeepBodyOffWalls()
    {
        const string rawDir = "E:/VoLamKyTruyen/data/raw";
        if (!File.Exists(Path.Combine(rawDir, "pathing-baked.bin"))) return;
        var map = PathingMap.LoadFromRaw(rawDir)!;

        // YTpc pathing blocker (lantern pillar) placed at (-323, 337) by the map author must be a wall.
        Assert.False(map.IsWalkable(-323.0, 337.0));
        // Flowerbed border blockers west of the spawn.
        Assert.False(map.IsWalkable(-326.0, 321.0));

        // Walk from the spawn to behind the lantern pillar: every step keeps the whole body off walls.
        var path = Pathfinder.FindPath(map, -316.0, 328.0, -323.0, 340.0);
        Assert.NotEmpty(path);
        // Smoothed segments between consecutive waypoints keep full body clearance.
        for (int i = 0; i + 1 < path.Count; i++)
            Assert.True(map.HasClearance(path[i].x, path[i].z, path[i + 1].x, path[i + 1].z));

        double x = -316.0, z = 328.0;
        foreach (var wp in path)
        {
            for (int i = 0; i < 400; i++)
            {
                double dx = wp.x - x, dz = wp.z - z, d = double.Hypot(dx, dz);
                if (d < 0.05) break;
                double mv = Math.Min(d, 0.15);
                Assert.True(map.TryResolveStep(x, z, x + dx / d * mv, z + dz / d * mv, PathingMap.DefaultActorRadius, out x, out z));
                Assert.True(map.IsWalkable(x, z));
            }
        }
        Assert.True(double.Hypot(x - path[^1].x, z - path[^1].z) < 0.3);
    }

    [Fact]
    public void TryResolveStep_NeverLetsBodyOverlapWall_WhenCentreCellIsWalkable()
    {
        var map = CreateTestGrid();
        for (int y = 0; y < 40; y++) BlockCell(map, 20, y); // wall x in [0, 0.5)
        // From a free spot, step so the centre stays in the free cell next to the wall but the body would overlap it.
        var (fx, _) = map.CellToWorld(19, 20);           // centre x = -0.25
        bool moved = map.TryResolveStep(fx - 0.3, 0.0, -0.02, 0.0, PathingMap.DefaultActorRadius, out double rx, out double rz);
        if (moved) Assert.True(map.IsWalkable(rx, rz));
        Assert.True(rx + PathingMap.DefaultActorRadius <= 0.0 + 1e-6);
    }

    [Fact]
    public void Pathfinder_SmoothedPath_HasBodyClearanceAroundCorner()
    {
        var map = CreateTestGrid();
        // L-shaped obstacle: block x cells 18..21, y cells 10..25 (a pillar the path must round).
        for (int cx = 18; cx <= 21; cx++)
            for (int cy = 10; cy <= 25; cy++) BlockCell(map, cx, cy);
        var (sx, sz) = map.CellToWorld(12, 18);
        var (gx, gz) = map.CellToWorld(28, 18);
        var path = Pathfinder.FindPath(map, sx, sz, gx, gz);
        Assert.NotEmpty(path);
        double px = sx, pz = sz;
        foreach (var wp in path)
        {
            Assert.True(map.HasClearance(px, pz, wp.x, wp.z), $"segment ({px:F2},{pz:F2})->({wp.x:F2},{wp.z:F2}) clips wall");
            (px, pz) = wp;
        }
    }

    [Fact]
    public void Pathfinder_And_TryResolveStep_WalkThroughNarrowOneCellGap()
    {
        var map = CreateTestGrid();
        // Wall at cx = 20 with only a 1-cell (0.5m) doorway at cy = 20
        for (int y = 0; y < 40; y++)
        {
            if (y == 20) continue;
            BlockCell(map, 20, y);
        }

        var (sx, sz) = map.CellToWorld(18, 20);
        var (gx, gz) = map.CellToWorld(22, 20);
        var path = Pathfinder.FindPath(map, sx, sz, gx, gz);
        Assert.NotEmpty(path);

        double x = sx, z = sz;
        foreach (var wp in path)
        {
            for (int step = 0; step < 60; step++)
            {
                double dx = wp.x - x, dz = wp.z - z;
                double d = double.Hypot(dx, dz);
                if (d < 0.05) break;
                double mv = Math.Min(d, 0.2);
                bool ok = map.TryResolveStep(x, z, x + dx / d * mv, z + dz / d * mv, PathingMap.DefaultActorRadius, out double nx, out double nz);
                Assert.True(ok);
                x = nx; z = nz;
            }
        }
        Assert.True(double.Hypot(x - gx, z - gz) < 0.25);
    }

    [Fact]
    public void MobAiController_TriggersAttackAnim_Facing_And_OnHit()
    {
        var hero = new CombatEntity
        {
            Id = "hero_1",
            IsPlayer = true,
            Team = 0,
            X = 0,
            Z = 0,
            CurrentHp = 1000,
            BaseStats = new CombatStats { MaxHp = 1000, NgoaiPhong = 10 }
        };
        var mob = new CombatEntity
        {
            Id = "mob_1",
            Team = 1,
            X = 0,
            Z = 1.8,
            HomeX = 0,
            HomeZ = 1.8,
            CurrentHp = 500,
            BaseStats = new CombatStats { MaxHp = 500, NgoaiCong = 80, TocChay = 240 }
        };

        var ai = new MobAiController { AggroRange = 10, AttackRange = 2.5 };
        bool hitFired = false;
        ai.Update(mob, new List<CombatEntity> { hero }, 0.05, new Random(42), onHit: (_, _) => hitFired = true);

        // Vung đòn ngay, nhưng sát thương chỉ tới ở damage point 0,3 s (UnitWeapons.slk dmgpt1).
        Assert.False(hitFired);
        Assert.Equal("Attack", mob.AnimState);
        Assert.Equal(1, mob.ActionSeq);
        Assert.True(mob.ActionLockTimer > 0);
        // Hero is at (0, 0), mob is at (0, 1.8) -> dx = 0, dz = -1.8 -> atan2(-dz, dx) = atan2(+1.8, 0) = +90 deg (North)
        Assert.True(Math.Abs(mob.FacingDeg - 90.0) < 1.0);

        for (int i = 0; i < 6 && !hitFired; i++)
            ai.Update(mob, new List<CombatEntity> { hero }, 0.05, new Random(42), onHit: (_, _) => hitFired = true);
        Assert.True(hitFired);
        Assert.Equal(1, mob.ActionSeq);

        // After lock expires, Tick returns AnimState to Stand
        mob.Tick(1.0);
        Assert.Equal("Stand", mob.AnimState);
    }
}
