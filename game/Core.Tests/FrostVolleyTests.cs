using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class FrostVolleyTests
{
    [Theory]
    [InlineData("n04W", true)]
    [InlineData("n0BP", true)]
    [InlineData("n0BP", false)]
    public void FrostMissilesUseHostAnglesAndStopAfterSeventyOneSteps(string id, bool radial)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (radial ? kit.Instant : kit.Line)!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(DamageKind.Internal, effect.DamageKind);
        Assert.Equal(.051 * 16, effect.ScaleAt(1), 8);
        Assert.Equal(200d / 64, effect.LineWidth);
        var slow = Assert.Single(effect.HitBuffs);
        Assert.Equal(ControlStatus.Slow, slow.Control);
        Assert.Equal(4, slow.Duration);
        var sweep = Assert.Single(skill.Vfx.Steps, s => s.Kind == "sweep");
        Assert.Equal("FrostWyrmMissile.mdl", sweep.Model);
        Assert.Equal(1278d / 64, sweep.Distance);
        Assert.Equal(9, sweep.Speed);
        double[] angles = radial ? [0, 90, 180, 270] : [-8, -24, -40, -56, 8, 24, 40, 56];
        Assert.Equal(angles, effect.BranchAnglesDeg);
        if (!radial) Assert.Equal(angles, sweep.Angles);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        CastEventDto? peer = null;
        world.OnCast += c => peer = JsonSerializer.Deserialize<CastEventDto>(JsonSerializer.Serialize(CombatNetEvents.ToDto(c)));
        Assert.True(world.TryMobCast(boss, skill, victim));
        double origin = radial ? 5 : 0;
        boss.X = victim.X = origin;
        if (radial)
        {
            Assert.Equal(20, peer!.Geometry!.Angles!.Count);
            Assert.All(peer.Geometry.Angles, a => Assert.InRange(a, 0, 180));
            world.Tick(.3);
        }
        Assert.Empty(strikes);
        const double step = 1d / 32;
        world.Tick(step);
        Assert.Equal(angles.Length, strikes.Count);
        if (radial) world.Tick(19 * .3);
        for (int i = 1; i < 70; i++) world.Tick(step);
        Assert.Equal(angles.Length, world.PendingCount);
        world.Tick(step);
        Assert.Equal(0, world.PendingCount);
        var lanes = strikes.GroupBy(s => s.Wave).ToArray();
        Assert.Equal(radial ? 80 : 8, lanes.Length);
        foreach (var lane in lanes)
        {
            var first = lane.First();
            double rotation = radial ? peer!.Geometry!.Angles![lane.Key / 4] : 0;
            double a = (rotation + angles[lane.Key % angles.Length]) * Math.PI / 180;
            Assert.Equal(origin + Math.Cos(a) * 18 / 64, first.X, 8);
            Assert.Equal(-Math.Sin(a) * 18 / 64, first.Z, 8);
            Assert.Equal(victim.Id, Assert.Single(lane.SelectMany(s => s.Hits)).VictimId);
        }
    }
}
