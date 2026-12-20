using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// zgw (Boss_Instant of n0BH): 20 rocks every 0.1 s from the boss, absolute angle 24·n for
/// n = 20..1 (480° down to 24°), 25 wc3 per 0.03125 s for at most 1000 wc3, stop at the first
/// enemy within 80 wc3 and burst r=150 wc3 (FE, stun 1 s).
/// Same scenario as `jass-analyzer trace --call zgw`: targets 400 wc3 away at 0°, 120°, 240°
/// are hit at 1.006, 0.506 / 2.006 and 1.506 s.
/// </summary>
public sealed class BossRotatingRockVolleyTests
{
    private const double Wc3 = 1.0 / 64;

    private static CombatEntity HeroAt(string id, double wc3AngleDeg)
    {
        double rad = wc3AngleDeg * Math.PI / 180;
        // WC3 y grows north; Core z is flipped (a WC3 heading θ is (cos θ, -sin θ)).
        return new CombatEntity
        {
            Id = id, X = 400 * Wc3 * Math.Cos(rad), Z = -400 * Wc3 * Math.Sin(rad), IsPlayer = true,
            CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 }
        };
    }

    [Fact]
    public void RocksSweepClockwiseAndBurstOnTheFirstTargetTheyMeet()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For("n0BH")!;
        var skill = kit.Instant!;
        var rock = Assert.Single(skill.Effects);
        Assert.Equal(0.051 * 16, rock.StatScale, 9);
        Assert.Equal(Enumerable.Range(1, 20).Reverse().Select(n => 24.0 * n), rock.VolleyRotationsDeg);

        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var heroes = new[] { HeroAt("east", 0), HeroAt("north_west", 120), HeroAt("south_west", 240) };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1))
        {
            EntitySource = () => heroes.Prepend(boss)
        };
        var hits = new List<(string Id, double At)>();
        world.OnStrike += r => hits.AddRange(r.Hits.Select(h => (h.VictimId, world.Time)));

        Assert.True(world.TryMobCast(boss, skill, heroes[0]));
        CombatTestKit.Run(world, boss, heroes, 3.0, 1.0 / 32);

        var expected = new (string Id, double At)[] { ("north_west", 0.506), ("east", 1.006), ("south_west", 1.506), ("north_west", 2.006) };
        Assert.Equal(expected.Select(e => e.Id), hits.Select(h => h.Id));
        for (int k = 0; k < expected.Length; k++)
            Assert.InRange(hits[k].At, expected[k].At - 1.0 / 32 - 1e-6, expected[k].At + 1.0 / 32 + 1e-6);
        Assert.All(heroes, h => Assert.True(h.CurrentHp < 1e6));
    }
}
