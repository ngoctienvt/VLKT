using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class ReturningVolleyTests
{
    [Theory]
    [InlineData("n04U", 16)]
    [InlineData("n0DG", 24)]
    public void FireRingsTrackLaunchOriginAndHitOnceEachWay(string id, int coefficient)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Instant!;
        var outward = Assert.Single(skill.Effects);
        var inward = Assert.Single(outward.OnEnd);
        Assert.Equal(.051 * coefficient, outward.ScaleAt(1), 8);
        Assert.Equal(outward.ScaleAt(1), inward.ScaleAt(1));
        Assert.Equal(ControlStatus.Seal, Assert.Single(outward.HitBuffs).Control);
        Assert.Equal(ControlStatus.Wounded, Assert.Single(inward.HitBuffs).Control);
        Assert.Equal(300d / 64, outward.LineWidth);
        Assert.Equal(320d / 64, inward.LineWidth);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var first = targets[0]; first.X = 0;
        var second = CombatTestKit.Dummy("second", 40, 0);
        world.EntitySource = () => new[] { boss, first, second };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        CastEventDto? peer = null;
        world.OnCast += c => peer = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(c)));
        Assert.True(world.TryMobCast(boss, skill, first));
        Assert.Equal(new double[] { 30, 15 }, peer!.Geometry!.Angles!);
        world.Tick(.5);
        Assert.Empty(strikes);
        boss.X = 40;
        for (int tick = 1; tick <= 76; tick++)
        {
            world.Tick(1d / 32);
            if (tick == 16) boss.X = 80;
            if (tick is 1 or 17 or 31 or 47)
            {
                bool back = tick >= 31;
                bool later = tick is 17 or 47;
                double origin = later ? 40 : 0;
                double r = (back ? 978 : 82) / 64d;
                var group = strikes.TakeLast(9).OrderBy(s => s.Wave).ToArray();
                Assert.Equal(9, group.Length);
                for (int i = 0; i < 9; i++)
                {
                    double a = (40 * (i + 1) + (later ? 15 : 30)) * Math.PI / 180;
                    Assert.Equal(origin + Math.Cos(a) * r, group[i].X, 7);
                    Assert.Equal(-Math.Sin(a) * r, group[i].Z, 7);
                }
            }
        }
        Assert.Equal(0, world.PendingCount);
        foreach (var victim in new[] { first, second })
            Assert.Equal(18, strikes.SelectMany(s => s.Hits).Count(h => h.VictimId == victim.Id));
    }

    [Fact]
    public void ReturningFanKeepsCastHeadingAndIndependentHitGroups()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04U")!.Line!;
        var outward = Assert.Single(skill.Effects);
        var back = Assert.Single(outward.OnEnd);
        Assert.Equal(.051 * 16, outward.ScaleAt(1), 8);
        Assert.Equal(outward.ScaleAt(1), back.ScaleAt(1));
        Assert.Equal(300d / 64, outward.LineWidth);
        Assert.Equal(320d / 64, back.LineWidth);
        Assert.Equal(ControlStatus.Seal, Assert.Single(outward.HitBuffs).Control);
        Assert.Equal(ControlStatus.Wounded, Assert.Single(back.HitBuffs).Control);
        var sweep = Assert.Single(skill.Vfx.Steps, step => step.Kind == "sweep");
        Assert.True(sweep.AnglesRelative);
        Assert.Equal(new double[] { 0, -20, 20, -40, 40 }, sweep.Angles);
        Assert.Equal(180d, Assert.Single(sweep.BranchAngles));
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var aim = targets[0];
        (aim.X, aim.Z) = (0, -1);
        world.EntitySource = () => new[] { boss, aim };
        var records = new List<StrikeRecord>();
        world.OnStrike += r => { if (r.Hits.Count > 0) records.Add(r); };
        Assert.True(world.TryMobCast(boss, skill, aim));
        Assert.Empty(records);
        boss.X = 40;
        for (int tick = 1; tick <= 60; tick++)
        {
            world.Tick(1d / 32);
            if (tick == 1)
            {
                Assert.Equal(5, records.Count);
                foreach (var r in records)
                {
                    double rad = (90 + sweep.Angles[r.Wave]) * System.Math.PI / 180;
                    Assert.Equal(82d / 64 * System.Math.Cos(rad), r.X, 7);
                    Assert.Equal(-82d / 64 * System.Math.Sin(rad), r.Z, 7);
                }
            }
            if (tick == 54) Assert.Equal(5, records.Count);
        }
        Assert.Equal(10, records.Count);
        Assert.Equal(0, world.PendingCount);
    }
}
