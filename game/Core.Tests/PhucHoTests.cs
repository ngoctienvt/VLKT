using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class PhucHoTests
{
    [Theory]
    [InlineData("hero")]
    [InlineData("n04T")]
    [InlineData("n0C7")]
    [InlineData("n0BX")]
    public void EachWaveSamplesFortyDiscsAfterTenTickWindup(string id)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        bool hero = id == "hero";
        var skill = hero ? db.Skills["thieu_lam_tt_02"] : MobSkillCatalog.For(id)?.Attack;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(hero ? 3.5 : .255, effect.ScaleAt(1), 8);
        Assert.Equal(hero ? 1 : 0, Assert.Single(effect.Procs).ChancePerLevel);
        var step = Assert.Single(skill.Vfx.Steps.Where(s => s.Kind == "sweep"));
        Assert.Equal(10d / 32, step.At);
        Assert.Equal(10, step.Speed);
        Assert.True(step.RepeatFromCast);
        var seen = new HashSet<int>();
        for (int seed = 0; seed < 100 && seen.Count < 2; seed++)
        {
            var (world, caster, targets) = CombatTestKit.Setup(skill, seed: seed);
            var target = targets[0];
            target.X = 14; target.Z = 0;
            world.EntitySource = () => new[] { caster, target };
            CastEventDto? cast = null;
            world.OnCast += c => cast = CombatNetEvents.ToDto(c);
            var ticks = new List<int>();
            world.OnStrike += s => { if (s.Hits.Count > 0) ticks.Add((int)(world.Time * 32)); };
            Assert.True(hero ? world.TryHeroAttackProc(caster, skill, target) : world.TryMobAttackProc(caster, skill, target));
            int waves = world.PendingCount;
            Assert.InRange(waves, 1, 2);
            Assert.Equal(waves, cast?.Geometry?.ProjectileWaves);
            seen.Add(waves);
            for (int t = 1; t <= 60; t++) world.Tick(1d / 32);
            Assert.Equal(waves == 1 ? new[] { 50 } : new[] { 50, 60 }, ticks);
            Assert.Equal(0, world.PendingCount);
        }
        Assert.Equal(2, seen.Count);
    }
}
