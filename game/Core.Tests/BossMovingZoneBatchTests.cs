using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class BossMovingZoneBatchTests
{
    [Theory]
    [InlineData("n02K", 16)]
    [InlineData("n0C7", 24)]
    public void ZffMovesThirtyWc3PerTickAndHitsEachTargetOnce(string id, int fe)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * fe, effect.ScaleAt(1), 8);
        Assert.Equal((30d / 64) / .03125, effect.TravelSpeed, 8);
        Assert.Equal(900d / 64 + 100d / 64, effect.Length, 8);
        Assert.Equal(400d / 64, effect.LineWidth, 8);
        Assert.True(effect.SampleMissileDisc);
        Assert.Equal(SkillShape.Line, effect.Shape);
        Assert.True(effect.TravelSpeed > 0);
        Assert.Empty(effect.HitBuffs); // zzy là đẩy lùi, không phải Choáng
        Assert.Equal((200d / 64, .5), (effect.KnockbackDistance, effect.KnockbackSeconds));
        var extra = Assert.Single(effect.OnHit); // zFp: thêm 3 đòn, mỗi đòn cách 4 nhịp flaj
        Assert.Equal((3, .125, .125), (extra.Waves, extra.WaveInterval, extra.Delay));

        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 100d / 64 + 30d / 64;
        victim.Z = 0;
        world.EntitySource = () => new[] { boss, victim };
        Assert.True(victim.IsAlive);
        Assert.NotEqual(boss.Team, victim.Team);
        Assert.True(SkillHitShapeResolver.TeamMatches(boss, victim, effect.TargetTeam));
        Assert.True(Math.Sqrt(Math.Pow(victim.X - 2.03125, 2) + Math.Pow(victim.Z, 2)) <= effect.LineWidth / 2);
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(1d / 32);
        Assert.Single(strikes);
        var first = strikes[0];
        Assert.Single(first.Hits);
        Assert.Equal(130d / 64, first.X, 8);
        for (int i = 0; i < 30; i++) world.Tick(1d / 32);
        Assert.Equal(1 + 3, strikes.Sum(s => s.Hits.Count)); // một lần trúng đạn và 3 đòn zFp
        Assert.Equal(0, world.PendingCount);
    }
}
