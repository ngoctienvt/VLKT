using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5 lô 2: vệt lửa dò đường zlu (OnWave, StopAdvanceOnContact, OnEnd nhánh), góc tuyệt đối z2d, vùng chữ nhật zi3.</summary>
public sealed class BossPhase5TrailTests
{
    private const double W = 1d / 64;

    [Fact]
    public void ZluProbeStopsAtFirstContactAndSplitsIntoSixBranches()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04O")!.Line!;
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        foreach (var d in dummies) d.X += 100;
        var foe = dummies.First(d => d.Id == "front");
        (foe.X, foe.Z) = (6, 0);
        var strikes = new List<(double T, double X, double Z, int Hits)>();
        world.OnStrike += r => strikes.Add((world.Time, r.X, r.Z, r.Hits.Count));
        Assert.True(world.TryCast(hero, skill, null, 20, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, 4, .01);
        // Bước 3 (300wc3) cách địch 1.31m < r120wc3: dừng, không còn bước 4 tại 400wc3.
        Assert.Contains(strikes, s => Math.Abs(s.X - 300 * W) < 1e-6 && Math.Abs(s.Z) < 1e-6);
        Assert.DoesNotContain(strikes, s => Math.Abs(s.X - 400 * W) < 1e-6 && Math.Abs(s.Z) < 1e-6);
        // Nhánh 30°: bước đầu cách điểm dừng 30 + 100 wc3.
        double bx = 300 * W + 130 * W * Math.Cos(Math.PI / 6), bz = -130 * W * Math.Sin(Math.PI / 6);
        var first = strikes.Where(s => Math.Abs(s.X - bx) < 1e-6 && Math.Abs(s.Z - bz) < 1e-6).Select(s => s.T).ToList();
        Assert.Equal(4, first.Count); // bước dò + 3 nhịp lửa
        Assert.InRange(first.Min(), .89, .92);
        Assert.InRange(first.Max(), 2.39, 2.42);
        // Vùng lửa tại bước 1 đánh 3 nhịp, cách nhau 0.5s.
        var zone = strikes.Where(s => Math.Abs(s.X - 100 * W) < 1e-6 && Math.Abs(s.Z) < 1e-6).Select(s => s.T).OrderBy(t => t).ToList();
        Assert.Equal(4, zone.Count);
        Assert.InRange(zone[1] - zone[0], .49, .52);
        Assert.InRange(zone[3], 1.69, 1.72);
    }

    [Fact]
    public void Z2dTrailsUseWorldAngles()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0FE")!.Instant!;
        Assert.Equal(18, skill.Effects.Count);
        var e = skill.Effects[0];
        Assert.True(e.WaveAngleAbsolute);
        Assert.Equal(80, e.WaveAngleDeg);
        Assert.Equal(.8, e.Delay, 8);
        Assert.Equal(60, skill.Effects[9].WaveAngleDeg);
        Assert.Equal(1.3, skill.Effects[9].Delay, 8);
        var (x, z) = SkillHitShapeResolver.WaveCenter(e, 0, 0, 0, 0, 1);
        Assert.Equal(150 * W * Math.Cos(80 * Math.PI / 180), x, 8);
        Assert.Equal(-150 * W * Math.Sin(80 * Math.PI / 180), z, 8);
    }

    [Fact]
    public void Zi3PicksCentersInsideTheArenaRect()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0DT")!.Instant!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(new[] { -22d, -324.5, 5d, -298d }, e.ScatterRect);
        Assert.Equal(9, e.RepeatTicks);
        var (world, hero, _) = CombatTestKit.Setup(skill);
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out var res, out _));
        var pts = res!.Geometry!.Scatter!;
        Assert.Equal(15, pts.Count);
        Assert.All(pts, p => { Assert.InRange(p.X, -22, 5); Assert.InRange(p.Z, -324.5, -298); });
    }

    [Fact]
    public void Phase5BatchTwoSlotsMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var zia = Assert.Single(MobSkillCatalog.For("n06V")!.Instant!.Effects);
        Assert.Equal(32, zia.Waves);
        Assert.Equal(960, zia.VolleyRotationsDeg[0]);
        Assert.Equal(990 * W, zia.Length, 8);
        Assert.Equal(100 * W, zia.MissileStartOffset, 8);
        Assert.Equal(150 * W, zia.BurstRadius, 8);
        var zF2 = Assert.Single(MobSkillCatalog.For("n0F0")!.Point!.Effects);
        Assert.True(zF2.SpreadEven);
        Assert.Equal(12, zF2.Waves);
        Assert.Equal(360 * W, zF2.LineWidth, 8);
        Assert.True(zF2.Quang);
        var z22 = Assert.Single(MobSkillCatalog.For("n0FD")!.Point!.Effects);
        Assert.Equal(800 * W, z22.RingRadius, 8);
        Assert.Equal(15, z22.Waves);
        Assert.NotNull(MobSkillCatalog.For("n0BY")!.Line);
    }
}
