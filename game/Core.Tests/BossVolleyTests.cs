using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossVolleyTests
{
    [Theory]
    [InlineData("n04D", 12, 16, true)]
    [InlineData("n0DQ", 12, 20, true)]
    [InlineData("n02Z", 8, 16, false)]
    [InlineData("n0FA", 9, 20, false)]
    public void VolleyFrameMatchesMap(string id, int count, int fe, bool absolute)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Instant!;
        var eff = Assert.Single(skill.Effects);
        var sweep = skill.Vfx.Steps.Single(s => s.Kind == "sweep");
        Assert.Equal(count, eff.BranchAnglesDeg.Count);
        Assert.Equal(eff.BranchAnglesDeg, sweep.Angles);
        Assert.Equal(!absolute, sweep.AnglesRelative);
        Assert.Equal(.051 * fe, eff.ScaleAt(1), 8);
        foreach (var facing in new[] { 0, 15 })
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill);
            boss.FacingDeg = facing;
            var victim = targets[0]; victim.X = count == 8 ? 9.5 : 9; // 9.5 sin(15°) > 150/64; 9 sin(15°) < 150/64.
            world.EntitySource = () => new[] { boss, victim };
            int hits = 0;
            world.OnStrike += s => hits += s.Hits.Count;
            Assert.True(world.TryMobCast(boss, skill, victim));
            for (int i = 0; i < 32; i++) world.Tick(1.0 / 32);
            Assert.Equal(absolute ? 1 : count == 8 ? (facing == 0 ? 1 : 0) : (facing == 0 ? 3 : 4), hits);
        }
    }

    [Fact]
    public void ParallelSwordsReachBothOuterLanes()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n07Q")!.Line!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(11, eff.LateralOffsets.Count);
        Assert.Equal(eff.LateralOffsets.Select(x => -x), skill.Vfx.Steps.Single(x => x.Kind == "sweep").Offsets);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var lanes = new[] { targets[0], targets[1], targets[2] };
        foreach (var v in lanes) v.X = 12;
        lanes[1].Z = -500.0 / 64; lanes[2].Z = 500.0 / 64;
        world.EntitySource = () => lanes.Append(boss).ToArray();
        var hits = new List<HitEntry>();
        world.OnStrike += s => hits.AddRange(s.Hits);
        Assert.True(world.TryMobCast(boss, skill, lanes[0]));
        for (int i = 0; i < 32; i++) world.Tick(1.0 / 32);
        Assert.All(lanes, v => Assert.Contains(hits, h => h.VictimId == v.Id));
    }
}
