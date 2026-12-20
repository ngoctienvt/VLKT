using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class CatapultFanTests
{
    [Theory]
    [InlineData("n07X", 16)]
    [InlineData("n0E3", 20)]
    public void FanBurstsAtProjectileNotVictimAndMissesExpireSilently(string id, int coefficient)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * coefficient, effect.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Physical, effect.DamageKind);
        Assert.Equal(2, Assert.Single(effect.HitBuffs).Duration);
        double[] angles = [8, 24, 40, 56, -8, -24, -40, -56];
        Assert.Equal(angles, effect.BranchAnglesDeg);
        Assert.Equal(angles, Assert.Single(skill.Vfx.Steps, s => s.Kind == "sweep").Angles);
        Assert.Contains(skill.Vfx.Steps, s => s.Kind == "hit" && s.Anchor == "origin");
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var target = targets[0];
        var splash = CombatTestKit.Dummy("splash", 40, 0);
        world.EntitySource = () => new[] { boss, target, splash };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, target));
        double a = 8 * Math.PI / 180;
        target.X = 8 * Math.Cos(a); target.Z = -8 * Math.Sin(a);
        // 512 - 35*12 = 92 outside detection. Step 36 first sees the target.
        splash.X = 240d / 64 * Math.Cos(a); splash.Z = -240d / 64 * Math.Sin(a);
        splash.CurrentHp = 0;
        world.Tick(35d / 32);
        Assert.Empty(strikes);
        splash.CurrentHp = 10000;
        world.Tick(1d / 32);
        var contact = Assert.Single(strikes);
        Assert.Equal(0, contact.Wave);
        Assert.Equal(432d / 64 * Math.Cos(a), contact.X, 8);
        Assert.Equal(-432d / 64 * Math.Sin(a), contact.Z, 8);
        Assert.Equal(2, contact.Hits.Count);
        target.X = splash.X = 50;
        world.Tick(129d / 32);
        Assert.Equal(7, world.PendingCount);
        world.Tick(1d / 32);
        Assert.Equal(0, world.PendingCount);
        Assert.Single(strikes);
    }
}
