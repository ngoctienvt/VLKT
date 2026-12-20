using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RockVolleyTests
{
    [Theory]
    [InlineData("n081")]
    [InlineData("n0DO")]
    [InlineData("n0E3")]
    public void RockVolleyLocksEachLaunchAndHitsOncePerStone(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)?.Instant;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(0.051 * 16, effect.ScaleAt(1), 8);
        Assert.Equal(1.5, Assert.Single(effect.HitBuffs).Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        CastEventDto? peer = null;
        world.OnCast += c => peer = JsonSerializer.Deserialize<CastEventDto>(JsonSerializer.Serialize(CombatNetEvents.ToDto(c)));
        Assert.True(world.TryMobCast(boss, skill, victim));
        var angles = peer!.Geometry!.Angles!;
        Assert.Equal(15, angles.Count);
        Assert.All(angles, a => Assert.InRange(a, 0, 180));
        boss.X = victim.X = 5;
        boss.Z = victim.Z = 0;
        world.Tick(.2);
        Assert.Empty(strikes);
        boss.X = 10;
        world.Tick(1d / 32);
        Assert.Equal(6, strikes.Count);
        foreach (var s in strikes)
        {
            double a = (angles[0] + s.Wave * 60) * Math.PI / 180;
            Assert.Equal(5 + Math.Cos(a) * 30 / 64, s.X, 8);
            Assert.Equal(-Math.Sin(a) * 30 / 64, s.Z, 8);
            Assert.Single(s.Hits);
        }
        for (int i = 0; i < 130; i++) world.Tick(1d / 32);
        Assert.Equal(6, world.PendingCount); // Sau bước 41 của đợt cuối.
        world.Tick(1d / 32);
        Assert.Equal(0, world.PendingCount);
        Assert.Equal(90, strikes.GroupBy(s => s.Wave).Count());
        foreach (var lane in strikes.GroupBy(s => s.Wave))
        {
            // OnStrike bỏ qua các bước không trúng sau bước đầu.
            Assert.True(lane.Sum(s => s.Hits.Count) <= 1);
        }
    }
}
