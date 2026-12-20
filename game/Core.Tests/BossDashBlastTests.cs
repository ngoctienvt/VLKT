using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// zOf (Boss_Point of n03A Bắc Lục Lâm Minh Chủ and n0DO Kim Tượng): the boss slides 50 wc3 per
/// 0.03125 s to the target point, blasts r=300 wc3 on landing (stun 1 s, pull 150 wc3 toward the
/// landing point in 0.3 s), then blasts 4 more times every 0.3 s at the landing point.
/// The timings match `jass-analyzer trace --call zOf` (400 wc3: hits at 0.25/0.55/0.85/1.15/1.45 s).
/// </summary>
public sealed class BossDashBlastTests
{
    private const double Wc3 = 1.0 / 64;

    /// <summary>A victim exactly on the blast centre: the map's angle is Atan2(0, 0) = 0, so both a push
    /// and a pull move it the full distance toward WC3 angle 0 (+X), not along the cast direction.</summary>
    [Theory]
    [InlineData(2.0)]
    [InlineData(-2.0)]
    public void VictimOnTheCentreMovesTowardWc3AngleZero(double knockback)
    {
        var eff = CombatTestKit.Dmg(SkillShape.TargetCircle, 3);
        eff.KnockbackDistance = knockback;
        eff.KnockbackSeconds = 0.3;
        var skill = CombatTestKit.Skill("centre_push", eff);
        var (world, hero, _) = CombatTestKit.Setup(skill);
        var victim = new CombatEntity { Id = "victim", Team = 1, X = 0, Z = -5, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6, NeTranh = 0 } };
        world.EntitySource = () => new[] { hero, victim };
        world.Register(victim);

        Assert.True(world.TryCast(hero, skill, victim, 0, -5, out _, out _));
        CombatTestKit.Run(world, hero, new[] { victim }, 0.5);

        Assert.Equal(Math.Abs(knockback), victim.X, 6);
        Assert.Equal(-5, victim.Z, 6);
    }

    [Theory]
    [InlineData("n03A")]
    [InlineData("n0DO")]
    public void DashThenFiveBlastsAtTheLandingPoint(string unitId)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(unitId)!;
        var skill = kit.Point!;
        Assert.All(skill.Effects.Skip(1), e => Assert.Equal(0.051 * 16, e.StatScale, 9));

        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", X = 400 * Wc3, IsPlayer = true, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 } };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero } };
        var hits = new List<double>();
        world.OnStrike += r => { if (r.Hits.Any(h => h.VictimId == "hero")) hits.Add(world.Time); };

        Assert.True(world.TryMobCast(boss, skill, hero));
        hero.X = 500 * Wc3; // 100 wc3 past the landing point when the first blast lands
        CombatTestKit.Run(world, boss, new[] { hero }, 2.0, 1.0 / 32);

        Assert.Equal(400 * Wc3, boss.X, 6);
        double[] expected = { 0.25, 0.55, 0.85, 1.15, 1.45 };
        Assert.Equal(expected.Length, hits.Count);
        for (int k = 0; k < expected.Length; k++) Assert.InRange(hits[k], expected[k] - 1e-6, expected[k] + 1.0 / 32 + 1e-6);
        // Pulled the full 150 wc3 toward the landing point: 500 → 350 wc3.
        Assert.Equal(350 * Wc3, hero.X, 3);
    }
}
