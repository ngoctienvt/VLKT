using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class BossGroundZoneTests
{
    private static SkillDefinition Point(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        return MobSkillCatalog.For(id)!.Point!;
    }

    [Theory]
    [InlineData("n04X", 16)]
    [InlineData("n0BH", 16)]
    [InlineData("n0BY", 20)]
    public void FallingRocksMatchTransmittedPointsAndFollowUp(string id, int coefficient)
    {
        var skill = Point(id);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * coefficient, effect.ScaleAt(1), 8);
        Assert.Equal(effect.ScaleAt(1), Assert.Single(effect.OnHit).ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var hero = targets[0];
        world.EntitySource = () => new[] { boss, hero };
        Assert.True(world.TryCast(boss, skill, hero, 4, 0, out var cast, out var error), error);
        var points = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(cast!)))!.Geometry!.Scatter!;
        Assert.Equal(20, points.Count);
        Assert.All(points, p => Assert.True(Math.Abs(p.X - 4) <= 3.125 && Math.Abs(p.Z) <= 3.125));
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        hero.X = points[0].X; hero.Z = points[0].Z;
        world.Tick(.2);
        Assert.Single(Assert.Single(strikes).Hits);
        hero.X = 50;
        world.Tick(.49);
        Assert.Single(strikes.SelectMany(s => s.Hits));
        int beforeFollowUp = strikes.Count;
        world.Tick(.01);
        Assert.Equal(2, strikes.SelectMany(s => s.Hits).Count());
        Assert.Equal(beforeFollowUp + 1, strikes.Count);
        Assert.Equal(hero.Id, Assert.Single(strikes[beforeFollowUp].Hits).VictimId);
        world.Tick(4);
        Assert.Equal(points, strikes.Where((_, index) => index != beforeFollowUp).Select(s => new ScatterPoint(s.X, s.Z)));
    }

    [Theory]
    [InlineData("n073", 10, .5, 250, 150)]
    [InlineData("n086", 5, 1, 300, -150)]
    [InlineData("n07N", 8, 1, 400, 0)]
    public void StationaryZoneTicksAtOriginalPoint(string id, int waves, double interval, int radius, int movement)
    {
        var skill = Point(id);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(radius / 64.0, effect.Radius);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var hero = targets[0];
        world.EntitySource = () => new[] { boss, hero };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, hero));
        hero.X = 7;
        world.Tick(interval);
        Assert.Single(Assert.Single(strikes).Hits);
        world.Tick(.3);
        Assert.Equal(7 + movement / 64.0, hero.X, 6);
        hero.X = 50;
        world.Tick(waves * interval);
        Assert.Equal(waves, strikes.Count);
        Assert.All(strikes, s => Assert.Equal(4, s.X, 6));
        Assert.Single(strikes.SelectMany(s => s.Hits));
    }
}
