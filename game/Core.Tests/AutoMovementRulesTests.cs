using System.Collections.Generic;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoMovementRulesTests
{
    private static AutoEntityInfo Mob(string id, double x, double z)
        => new(id, id, 30, 0, 1000, 1000, false, false, true, x, z);

    [Fact]
    public void StuckFor2Seconds_BlacklistsTargetFor10Seconds()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk };
        var mob = Mob("m1", 10, 0);

        var snap0 = new AutoPlaySnapshot
        {
            NowSeconds = 1.0,
            Self = new AutoSelfState { Id = "p1", X = 0, Z = 0, CurrentHp = 1000, MaxHp = 1000, IsAlive = true, CanMove = true, IsMeleeBranch = true }
        };
        var i0 = AutoMovementRules.DecideMoveToTarget(snap0, cfg, null, state, mob);
        Assert.Equal(AutoIntentKind.Move, i0?.Kind);
        Assert.False(state.IsBlacklisted("m1", 1.0));

        // 2 seconds later, moved only 0.2m (< 0.5m) -> blacklisted for 10s!
        var snap2 = new AutoPlaySnapshot
        {
            NowSeconds = 3.0,
            Self = new AutoSelfState { Id = "p1", X = 0.2, Z = 0, CurrentHp = 1000, MaxHp = 1000, IsAlive = true, CanMove = true, IsMeleeBranch = true }
        };
        var i2 = AutoMovementRules.DecideMoveToTarget(snap2, cfg, null, state, mob);
        Assert.Equal(AutoIntentKind.None, i2?.Kind);
        Assert.True(state.IsBlacklisted("m1", 3.1));
        Assert.False(state.IsBlacklisted("m1", 13.1));
    }

    [Fact]
    public void OutOfHpPotionsAndLowHp_RetreatsToAnchorThenStops()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, EmergencyHpThresholdPct = 30.0 };

        // Far from anchor -> moves back to anchor
        var snapFar = new AutoPlaySnapshot
        {
            NowSeconds = 5.0,
            Self = new AutoSelfState { Id = "p1", X = 10, Z = 0, CurrentHp = 200, MaxHp = 1000, IsAlive = true, CanMove = true },
            BagItems = new List<AutoBagItem>()
        };
        var iFar = AutoMovementRules.CheckRetreatAndStop(snapFar, cfg, state);
        Assert.Equal(AutoIntentKind.Move, iFar?.Kind);

        // At anchor -> stops with warning key
        var snapAt = new AutoPlaySnapshot
        {
            NowSeconds = 8.0,
            Self = new AutoSelfState { Id = "p1", X = 0.5, Z = 0, CurrentHp = 200, MaxHp = 1000, IsAlive = true, CanMove = true },
            BagItems = new List<AutoBagItem>()
        };
        var iAt = AutoMovementRules.CheckRetreatAndStop(snapAt, cfg, state);
        Assert.Equal(AutoIntentKind.None, iAt?.Kind);
        Assert.Equal(AutoMovementRules.StopNoPotionWarningKey, iAt?.WarningKey);
    }

    [Fact]
    public void LootPickup_OnlyInsideAnchorRadius()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0, AutoPickupLoot = true };

        var snapOutside = new AutoPlaySnapshot
        {
            NowSeconds = 5.0,
            Self = new AutoSelfState { Id = "p1", X = 0, Z = 0, CurrentHp = 1000, MaxHp = 1000, IsAlive = true, CanMove = true },
            NearbyLoots = new[] { new AutoLootInfo("l1", "item1", 25, 0) }
        };
        Assert.Null(AutoMovementRules.TryPickupLoot(snapOutside, cfg, state));

        var snapNear = new AutoPlaySnapshot
        {
            NowSeconds = 5.0,
            Self = new AutoSelfState { Id = "p1", X = 0, Z = 0, CurrentHp = 1000, MaxHp = 1000, IsAlive = true, CanMove = true },
            NearbyLoots = new[] { new AutoLootInfo("l2", "item1", 1.5, 0) }
        };
        var pick = AutoMovementRules.TryPickupLoot(snapNear, cfg, state);
        Assert.Equal(AutoIntentKind.PickupLoot, pick?.Kind);
        Assert.Equal("l2", pick?.TargetId);
    }

    private static AutoPlaySnapshot AtWall(double now, bool gap = false)
    {
        var flags = new byte[40 * 40];
        for (int y = 0; y < (gap ? 26 : 40); y++)
            flags[y * 40 + 20] = PathingMap.NoWalkBit;
        return new AutoPlaySnapshot
        {
            NowSeconds = now,
            Pathing = new PathingMap(40, 40, -656, -656, 32, flags),
            Self = new AutoSelfState { X = -5, Z = 0, CurrentHp = 20, MaxHp = 100, IsAlive = true, CanMove = true, WeaponRangeMeters = 6.25, IsMeleeBranch = false },
            NearbyLoots = new[] { new AutoLootInfo("drop", "item", 5, 0) }
        };
    }

    [Fact]
    public void PartialPathToWall_DoesNotCountAsReachable()
    {
        var state = new AutoPlayState();
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk };
        var snap = AtWall(1);
        var action = AutoMovementRules.DecideMoveToTarget(snap, cfg, null, state, Mob("mob", 5, 0));
        Assert.Equal(AutoIntentKind.None, action?.Kind);
        Assert.True(state.IsBlacklisted("mob", 2));
        Assert.Null(AutoMovementRules.TryPickupLoot(snap, cfg, state));
        state.SetAnchor(5, 0);
        Assert.Null(AutoMovementRules.DecideReturnToAnchor(snap, cfg, state));
        Assert.Equal(AutoMovementRules.StopNoPotionWarningKey,
            AutoMovementRules.CheckRetreatAndStop(snap, cfg, state)?.WarningKey);
    }

    [Fact]
    public void RangedPositionInsideWall_TakesDetourThroughGap()
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk };
        var snap = AtWall(1, true);
        var action = AutoMovementRules.DecideMoveToTarget(snap, cfg, null, new(), Mob("mob", 5, 0));
        Assert.Equal(AutoIntentKind.Move, action?.Kind);
        Assert.True(action!.TargetZ <= -3);
        Assert.True(snap.Pathing!.HasClearance(-5, 0, action.TargetX, action.TargetZ));
    }

    [Fact]
    public void NewAnchor_DoesNotInheritBlockedReturn()
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk };
        var state = new AutoPlayState();
        state.SetAnchor(5, 0);
        Assert.Null(AutoMovementRules.DecideReturnToAnchor(AtWall(1), cfg, state));
        state.SetAnchor(-5, 4);
        var move = AutoMovementRules.DecideReturnToAnchor(AtWall(2), cfg, state);
        Assert.Equal(AutoIntentKind.Move, move?.Kind);
        Assert.Equal(4, move!.TargetZ);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void StationaryForTwoSeconds_PausesLootOrReturnForTenSeconds(bool loot)
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk };
        var state = new AutoPlayState();
        state.SetAnchor(5, 0);
        AutoIntent? Decide(double now) => loot
            ? AutoMovementRules.TryPickupLoot(AtWall(now, true), cfg, state)
            : AutoMovementRules.DecideReturnToAnchor(AtWall(now, true), cfg, state);
        Assert.Equal(AutoIntentKind.Move, Decide(1)?.Kind);
        Assert.Null(Decide(3));
        Assert.Null(Decide(12.9));
        Assert.Equal(AutoIntentKind.Move, Decide(13)?.Kind);
    }
}
