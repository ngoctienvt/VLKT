using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class TransverseWaveTests
{
    [Theory]
    [InlineData("n06I", 1)]
    [InlineData("n06J", 1)]
    [InlineData("vo_dang_03", 1)]
    [InlineData("vo_dang_03", 5)]
    [InlineData("vo_dang_03", 10)]
    public void SevenSwordWavesCrossTheLockedTarget(string id, int level)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        bool boss = id.StartsWith("n");
        var skill = boss ? MobSkillCatalog.For(id)!.Point! : db.Skills[id];
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(boss ? .051 * 16 : 5.6 + 2.4 * level, effect.ScaleAt(level), 8);
        var proc = Assert.Single(effect.Procs);
        Assert.Equal(2, proc.DamageMultiplier);
        Assert.Equal(boss ? 7 : 7 + level, proc.Chance(level));
        var slow = boss ? Assert.Single(effect.HitBuffs) : proc.TargetBuff!;
        Assert.Equal(ControlStatus.Slow, slow.Control);
        Assert.Equal(4, slow.Duration);
        if (boss) Assert.Null(proc.TargetBuff); else Assert.Empty(effect.HitBuffs);
        var fx = Assert.Single(skill.Vfx.Steps, s => s.Kind == "wave");
        Assert.Equal("VDK_thaithanhkiem.mdl", fx.Model);
        var (world, caster, targets) = CombatTestKit.Setup(skill, level);
        var target = targets[0];
        var outside = CombatTestKit.Dummy("outside", 4 + 121d / 64, 0);
        world.EntitySource = () => new[] { caster, target, outside };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        if (boss) Assert.True(world.TryMobCast(caster, skill, target));
        else Assert.True(world.TryCast(caster, skill, null, 4, 0, out _, out var error), error);
        caster.FacingDeg = 180;
        for (int i = 0; i < 7; i++)
        {
            world.Tick(3d / 32);
            Assert.Equal(i, strikes.Count);
            world.Tick(1d / 32);
            Assert.Equal(i + 1, strikes.Count);
            var hit = strikes[i];
            Assert.Equal(4, hit.X, 8);
            Assert.Equal((i - 3) * 100d / 64, hit.Z, 8);
            Assert.True(fx.MatchesWave(hit.EffectIndex, hit.Wave));
            if (i is >= 2 and <= 4) Assert.Equal(target.Id, Assert.Single(hit.Hits).VictimId);
            else Assert.Empty(hit.Hits);
        }
        Assert.Equal(0, world.PendingCount);
    }
}
