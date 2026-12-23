using System;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class FollowMoverTests
{
    private const double Dt = 1.0 / 60, Distance = 1.5625;

    private static CombatEntity Actor(double speed, double x = 0) => new()
    {
        X = x, BaseStats = new CombatStats { TocChay = speed, MaxHp = 100 }, CurrentHp = 100,
    };

    /// <summary>Chủ chạy thẳng theo +X; trả số lần đổi đi/đứng của người theo.</summary>
    private static int Run(FollowMover mover, CombatEntity pet, CombatEntity owner, double ownerMps, double seconds)
    {
        int flips = 0;
        for (double t = 0; t < seconds; t += Dt)
        {
            owner.X += ownerMps * Dt;
            string before = pet.AnimState;
            mover.Update(pet, owner, Distance, FollowMover.SpeedMps(pet, owner), Dt, null);
            if (pet.AnimState != before) flips++;
        }
        return flips;
    }

    [Theory]
    [InlineData(320, 520, 520)]
    [InlineData(400, 280, 400)]
    public void Speed_IsAtLeastTheOwners(double pet, double owner, double expected)
        => Assert.Equal(expected / 64, FollowMover.SpeedMps(Actor(pet), Actor(owner)), 6);

    [Fact]
    public void Speed_KeepsTheSlowRatioOfTheFollower()
    {
        var pet = Actor(320);
        pet.ExternalModifiers.Add(new StatModifier("slow", StatKey.TocChay, -160));
        Assert.Equal(520 * 0.5 / 64, FollowMover.SpeedMps(pet, Actor(520)), 6);
    }

    [Theory]
    [InlineData(280)]
    [InlineData(520)]
    public void RunningOwner_IsTrailedClosely_WithoutWalkStandFlicker(double ownerSpeed)
    {
        var (pet, owner, mover) = (Actor(320, -Distance), Actor(ownerSpeed), new FollowMover());
        Assert.Equal(1, Run(mover, pet, owner, ownerSpeed / 64, 20));
        Assert.Equal("Walk", pet.AnimState);
        Assert.InRange(owner.X - pet.X, Distance - 0.01, Distance + 0.1);
    }

    [Fact]
    public void StoppedOwner_FollowerStandsAtDistance_AndIgnoresSmallSteps()
    {
        var (pet, owner, mover) = (Actor(320, -Distance), Actor(320), new FollowMover());
        Run(mover, pet, owner, 5, 5);
        Assert.Equal(1, Run(mover, pet, owner, 0, 2));
        Assert.Equal("Stand", pet.AnimState);
        Assert.False(mover.Following);
        Assert.Equal(Distance, owner.X - pet.X, 2);

        double x = pet.X;
        owner.X += FollowMover.StartSlack - 0.05;
        Assert.Equal(0, Run(mover, pet, owner, 0, 1));
        Assert.Equal(x, pet.X, 6);
    }

    [Fact]
    public void Attacking_FinishesTheSwing_UnlessLeftFarBehind()
    {
        var (pet, owner, mover) = (Actor(320, -4), Actor(320), new FollowMover());
        pet.TriggerAction("Attack", 0.55);
        mover.Update(pet, owner, Distance, 5, Dt, null);
        Assert.Equal(-4, pet.X, 6);
        Assert.Equal("Attack", pet.AnimState);

        owner.X = 2;
        mover.Update(pet, owner, Distance, 5, Dt, null);
        Assert.True(pet.X > -4);
        Assert.Equal("Walk", pet.AnimState);
    }

    [Fact]
    public void FollowsAroundAHouseCorner_WithoutGettingStuck()
    {
        const int n = 80;
        var flags = new byte[n * n];
        var probe = new PathingMap(n, n, -1280, -1280, 32.0, flags);
        for (int cy = 0; cy < n; cy++)
        for (int cx = 0; cx < n; cx++)
        {
            var (x, z) = probe.CellToWorld(cx, cy);
            if (Math.Abs(x) < 4 && Math.Abs(z) < 4) flags[cy * n + cx] = PathingMap.NoWalkBit;
        }
        var map = new PathingMap(n, n, -1280, -1280, 32.0, flags);
        var (pet, owner, mover) = (Actor(320, -8), Actor(320, -6), new FollowMover());
        bool stuck = false;
        double worst = 0;
        foreach (var (gx, gz) in new[] { (-6.0, -6.0), (6.0, -6.0), (6.0, 6.0), (-6.0, 6.0), (-6.0, 0.0) })
            while (double.Hypot(gx - owner.X, gz - owner.Z) is > 0.05 and var d)
            {
                double step = Math.Min(d, 5 * Dt);
                owner.X += (gx - owner.X) / d * step;
                owner.Z += (gz - owner.Z) / d * step;
                mover.Update(pet, owner, Distance, FollowMover.SpeedMps(pet, owner), Dt, map);
                stuck |= mover.IsStuck;
                worst = Math.Max(worst, double.Hypot(owner.X - pet.X, owner.Z - pet.Z));
            }
        Assert.False(stuck);
        Assert.InRange(worst, 0, 4);
    }
}
