using System.Text.Json;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class WanderingMissileTests
{
    [Theory]
    [InlineData("n04J", 16)]
    [InlineData("n0E2", 20)]
    public void PossessionFiresTwelveIndependentMissiles(string id, int coefficient)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)?.Instant;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(0.051 * coefficient, effect.ScaleAt(1), 8);
        Assert.Equal(1, Assert.Single(effect.HitBuffs).Duration);
        Assert.Equal(Enumerable.Range(0, 12).Select(i => i * 30d), effect.BranchAnglesDeg);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 2; victim.Z = 0;
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        CastEventDto? peer = null;
        world.OnCast += c => peer = JsonSerializer.Deserialize<CastEventDto>(JsonSerializer.Serialize(CombatNetEvents.ToDto(c)));
        Assert.True(world.TryMobCast(boss, skill, victim));
        Assert.Empty(strikes);
        world.Tick(1d / 32);
        Assert.Equal(12, strikes.Count);
        Assert.Equal(12, world.PendingCount);
        Assert.NotNull(peer?.Geometry);
        Assert.Equal(12, peer.Geometry.MissileSeeds!.Count);
        foreach (var strike in strikes)
        {
            double angle = Math.Atan2(-peer.Dz, peer.Dx) + strike.Wave * Math.PI / 6;
            var path = new WanderingMissile(effect, peer.Geometry.MissileSeeds[strike.Wave], peer.Ox, peer.Oz, angle);
            Assert.Equal(200, path.Total);
            path.Advance();
            Assert.Equal(path.X, strike.X, 9);
            Assert.Equal(path.Z, strike.Z, 9);
            Assert.InRange(Math.Abs(path.Angle - angle), 0, Math.PI / 4);
        }
        world.Tick(198d / 32);
        Assert.Equal(12, world.PendingCount);
        world.Tick(1d / 32);
        Assert.Equal(0, world.PendingCount);
        Assert.Contains(strikes, s => s.Hits.Count > 0);
        foreach (var lane in strikes.GroupBy(s => s.Wave))
            Assert.True(lane.SelectMany(s => s.Hits).Count(h => h.VictimId == victim.Id) <= 1);
    }
}
