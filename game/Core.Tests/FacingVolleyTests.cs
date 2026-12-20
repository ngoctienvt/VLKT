using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class FacingVolleyTests
{
    [Theory]
    [InlineData("n06W")]
    [InlineData("n0DN")]
    public void BurstLocksFacingAtEachLaunchAndExplodesAtContactOrRange(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * 16, effect.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Physical, effect.DamageKind);
        Assert.Equal(2, Assert.Single(effect.HitBuffs).Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += dto => launches.Add(CombatNetEvents.Deserialize<MissileLaunchDto>(CombatNetEvents.Serialize(dto))!);
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        boss.FacingDeg = 90;
        victim.X = 0; victim.Z = -2;
        world.Tick(.1);
        Assert.Empty(strikes);
        boss.X = 20; boss.FacingDeg = 180;
        world.Tick(1d / 32);
        var hit = Assert.Single(strikes);
        Assert.Equal(victim.Id, Assert.Single(hit.Hits).VictimId);
        Assert.Equal(130d / 64, double.Hypot(hit.X, hit.Z), 8);
        victim.X = 100;
        world.Tick(1.5 + 32d / 32 - world.Time);
        Assert.Equal(14, strikes.Count);
        world.Tick(1d / 32);
        Assert.Equal(15, strikes.Count);
        Assert.Equal(0, world.PendingCount);
        Assert.Equal(15, launches.Count);
        Assert.InRange(launches[0].AngleDeg, 80, 100);
        Assert.All(launches.Skip(1), l => Assert.InRange(l.AngleDeg, 170, 190));
        foreach (var strike in strikes)
        {
            var launch = launches[strike.Wave];
            var angle = launch.AngleDeg * Math.PI / 180;
            double travel = (strike.Wave == 0 ? 30 : 990) / 64d;
            Assert.Equal(launch.X + Math.Cos(angle) * travel, strike.X, 8);
            Assert.Equal(launch.Z - Math.Sin(angle) * travel, strike.Z, 8);
        }
        foreach (var burst in strikes.Skip(1))
        {
            Assert.Empty(burst.Hits);
            Assert.Equal(1090d / 64, double.Hypot(burst.X - 20, burst.Z), 8);
        }
    }
}
