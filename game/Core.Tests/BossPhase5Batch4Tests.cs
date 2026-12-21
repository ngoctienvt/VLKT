using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5 lô 4: vùng nổ lặp z2u/zHA, đạn đuổi zHX, hàm boss dùng lại chiêu phái (zmF, zFm, zBX) và zmk chỉ đánh địch hệ Âm.</summary>
public sealed class BossPhase5Batch4Tests
{
    private const double W = 1d / 64;

    [Fact]
    public void OnlyVsElementSkipsOtherElements()
    {
        var e = CombatTestKit.Dmg(SkillShape.SelfCircle, 10);
        e.OnlyVsElement = ElementType.AmHe;
        var skill = CombatTestKit.Skill("am", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        dummies[0].BaseStats.Element = ElementType.AmHe;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out var res, out _));
        var hits = res!.ImmediateStrikes.SelectMany(s => s.Hits).Select(h => h.VictimId).ToList();
        Assert.Equal(new[] { dummies[0].Id }, hits);
    }

    [Fact]
    public void Phase5BatchFourSlotsMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var z2u = Assert.Single(MobSkillCatalog.For("n0CO")!.Point!.Effects);
        Assert.Equal(33, z2u.Waves);
        Assert.Equal(.62, z2u.Delay, 8);
        Assert.Equal(1, z2u.RepeatTicks);
        Assert.Equal(220 * W, z2u.ScatterSquareHalf, 8);

        var zHA = MobSkillCatalog.For("n08G")!.Instant!;
        Assert.Equal(8, zHA.Effects.Count);
        var (x, z) = SkillHitShapeResolver.WaveCenter(zHA.Effects[0], 0, 0, 0, 0, 1);
        Assert.Equal(800 * W, x, 8);
        Assert.Equal(0, z, 8);
        (x, z) = SkillHitShapeResolver.WaveCenter(zHA.Effects[2], 3, 0, 0, 0, 1);
        Assert.Equal(0, x, 6);
        Assert.Equal(-200 * W, z, 8);
        Assert.Equal(3, zHA.Effects[0].RepeatTicks);

        var zHX = MobSkillCatalog.For("n0AT")!.Point!;
        Assert.Equal(new[] { 30d, 0, -30, -60 }, zHX.Effects.Select(e => e.HomingStartAngleDeg));
        Assert.Equal(.05 + .03125, zHX.Effects[0].Delay, 8);
        Assert.Equal(ElementType.Hoa, Assert.Single(zHX.Effects[0].OnEnd).Element);

        var zL9 = Assert.Single(MobSkillCatalog.For("n08A")!.Instant!.Effects);
        Assert.Equal(25, zL9.Waves);
        Assert.Equal(.5, zL9.ScatterImpactDelay, 8);

        Assert.Equal(.55, Assert.Single(MobSkillCatalog.For("n0DY")!.Point!.Effects).Delay, 8);
        var zg6 = Assert.Single(MobSkillCatalog.For("n081")!.Point!.Effects);
        Assert.Equal(0, zg6.PullStopDistance);
        Assert.Equal(6, zg6.Waves);

        var zmF = Assert.Single(MobSkillCatalog.For("n0CE")!.Point!.Effects);
        Assert.Equal(7, zmF.Waves);
        Assert.Equal(0, zmF.StatScalePerLevel);
        Assert.Equal(7, Assert.Single(zmF.Procs).ChanceBase);
        var zFm = Assert.Single(MobSkillCatalog.For("n0C7")!.Instant!.Effects);
        Assert.Equal(1.5, zFm.BonusVsElementMult, 8);
        Assert.Equal(3, zFm.Waves);

        var zmk = MobSkillCatalog.For("n0C9")!.Instant!;
        Assert.Equal(SkillEffectKind.Heal, zmk.Effects[0].Kind);
        Assert.Equal(.05, zmk.Effects[0].HealPctMaxHp, 8);
        Assert.Equal(ElementType.AmHe, zmk.Effects[1].OnlyVsElement);
        var zBX = MobSkillCatalog.For("n0C9")!.Point!;
        Assert.Equal(.5, zBX.Effects[0].HitBuffs.Single().Modifiers[0].Value, 8);
        Assert.Equal(5, Assert.Single(zBX.Effects[0].OnHit).Waves);
        Assert.Equal(0, zBX.Effects[1].CleanseDebuffChanceBase);
    }
}
