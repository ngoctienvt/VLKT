using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Pha 5 lô 3: đạn đuổi ziS, vệt zLW / zLm, hút độc zHv.</summary>
public sealed class BossPhase5HomingTests
{
    private const double W = 1d / 64;

    [Fact]
    public void HomingMissileChasesTheTargetAndBurstsOnContact()
    {
        var burst = new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.TargetCircle, Radius = 250 * W, StatScale = 1, DamageKind = DamageKind.Internal };
        var e = new SkillEffectDef
        {
            Kind = SkillEffectKind.AoE, Shape = SkillShape.Single, StatScale = 0, Delay = .03125, HomingSpeed = 12 / .03125 * W,
            HomingSteps = 193, HomingContactRadius = 90 * W, HomingStartAngleDeg = 90, MissileStartOffset = 200 * W, OnEnd = { burst }
        };
        var skill = CombatTestKit.Skill("homing", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        hero.FacingDeg = 0;
        foreach (var d in dummies) d.X += 200;
        var foe = dummies[0];
        (foe.X, foe.Z) = (6, 0);
        double hitAt = -1;
        world.OnStrike += r => { if (hitAt < 0 && r.Hits.Any(h => h.VictimId == foe.Id)) hitAt = world.Time; };
        Assert.True(world.TryCast(hero, skill, foe, 6, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, 3, .03125);
        // Xuất phát (0, -200wc3) → mục tiêu (6, 0): quãng ~6.15m, dừng khi còn ≤ 90wc3, mỗi nhịp 12wc3.
        double start = Math.Sqrt(6 * 6 + Math.Pow(200 * W, 2));
        int steps = (int)Math.Ceiling((start - 90 * W) / (12 * W));
        Assert.InRange(hitAt, steps * .03125 - .001, steps * .03125 + .04);
        Assert.True(foe.CurrentHp < foe.GetEffectiveStats().MaxHp);
    }

    [Fact]
    public void HomingMissileExpiresAfterItsStepBudget()
    {
        var e = new SkillEffectDef
        {
            Kind = SkillEffectKind.AoE, Shape = SkillShape.Single, StatScale = 0, Delay = .03125, HomingSpeed = 1,
            HomingSteps = 10, HomingContactRadius = 90 * W, MissileStartOffset = 0,
            OnEnd = { new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.TargetCircle, Radius = 50, StatScale = 1 } }
        };
        var skill = CombatTestKit.Skill("homing2", e);
        var (world, hero, dummies) = CombatTestKit.Setup(skill);
        int strikes = 0;
        world.OnStrike += _ => strikes++;
        Assert.True(world.TryCast(hero, skill, dummies.First(d => d.Id == "far"), 40, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, 2, .03125);
        Assert.Equal(0, strikes);
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void Phase5BatchThreeSlotsMatchJass()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var ziS = MobSkillCatalog.For("n04J")!.Point!;
        Assert.Equal(new[] { 30d, -30, 90, -90 }, ziS.Effects.Select(e => e.HomingStartAngleDeg));
        Assert.All(ziS.Effects, e => { Assert.Equal(193, e.HomingSteps); Assert.Equal(12 / .03125 * W, e.HomingSpeed, 8); Assert.Equal(250 * W, Assert.Single(e.OnEnd).Radius, 8); });
        Assert.NotNull(MobSkillCatalog.For("n0DF")!.Point);

        var zLW = Assert.Single(MobSkillCatalog.For("n083")!.Line!.Effects);
        Assert.Equal(.2, zLW.MissileInterval, 8);
        Assert.Equal(150 / .2 * W, zLW.TravelSpeed, 8);
        Assert.Equal(1200 * W, zLW.Length, 8);

        var zLm = Assert.Single(MobSkillCatalog.For("n0DG")!.Line!.Effects);
        Assert.Equal(7, zLm.Waves);
        Assert.Equal(160 * W, zLm.WaveAdvance, 8);
        Assert.Equal(.3, zLm.PostDamageHpLossPct, 8);

        var zHv = MobSkillCatalog.For("n0E6")!.Instant!;
        Assert.Equal(8, Assert.Single(zHv.Effects[0].OnHit).Waves);
        Assert.Equal(500, Assert.Single(zHv.Effects[1].Buff!.Modifiers).Value);

        Assert.Equal(7, MobSkillCatalog.For("n07W")!.Line!.Effects.Count);
        Assert.Equal(9, Assert.Single(MobSkillCatalog.For("n0F0")!.Line!.Effects).BranchAnglesDeg.Count);
        Assert.Equal(2.5, Assert.Single(MobSkillCatalog.For("n08E")!.Instant!.Effects).WaveInterval, 8);
        Assert.Equal(15, Assert.Single(MobSkillCatalog.For("n0BE")!.Point!.Effects).Waves);
    }
}
