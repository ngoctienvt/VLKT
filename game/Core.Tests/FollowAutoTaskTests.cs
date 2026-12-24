using System;
using System.Collections.Generic;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class FollowAutoTaskTests
{
    private const string Me = "player_1", Lead = "player_2";
    private readonly FollowAutoTask _task = new();
    private readonly AutoPlayState _state = new();
    private readonly AutoPlayConfig _cfg = new() { Tier = AutoPlayTier.Afk, Task = AutoTaskKind.Follow };
    private double _now = 100;

    private static FollowLeader At(double x) => new(Lead, "Lan", x, 0);

    private AutoIntent Tick(FollowLeader? lead, double selfX = 0, bool selfInDungeon = false, double dt = 0.2, bool alive = true, params AutoEntityInfo[] mobs)
    {
        _now += dt;
        _task.World = new(lead, selfInDungeon);
        _state.Task = _task;
        return AutoPlayBrain.Decide(new AutoPlaySnapshot
        {
            NowSeconds = _now, LastManualInputSeconds = -100, NearbyEnemies = mobs,
            Self = new AutoSelfState { Id = Me, Level = 10, X = selfX, IsAlive = alive, CurrentHp = 100, MaxHp = 100, CanMove = true, CanCast = true, WeaponRangeMeters = 2, IsMeleeBranch = true }
        }, _cfg, null, _state);
    }

    private static AutoEntityInfo Mob(string id, double x, string target = "") =>
        new(id, id, 10, 0, 100, 100, false, false, true, x, 0, target);

    [Fact]
    public void StandsAt7_9Metres_RunsAt8_1_AndStopsWithin6()
    {
        Assert.Equal(AutoIntentKind.None, Tick(At(7.9)).Kind);
        var run = Tick(At(8.1));
        Assert.Equal(AutoIntentKind.Move, run.Kind);
        Assert.Equal(4.5, double.Hypot(run.TargetX - 8.1, run.TargetZ), 6);
        Assert.Equal(AutoIntentKind.Move, Tick(At(8.1), 2.0).Kind);   // còn 6,1 m: chạy nốt
        Assert.Equal(AutoIntentKind.None, Tick(At(8.1), 2.1).Kind);   // 6,0 m: đứng lại
        Assert.Equal(AutoIntentKind.None, Tick(At(8.1), 0.3).Kind);   // 7,8 m: chưa chạy lại
    }

    [Fact]
    public void FightsUpTo20Metres_ThenDropsTheFightAndRuns()
    {
        var mob = Mob("m", 6, Me);
        Assert.Equal(AutoIntentKind.Move, Tick(At(19.9), mobs: mob).Kind);
        Assert.Contains("Tiếp cận m", Tick(At(19.9), mobs: mob).Reason);
        Assert.Contains("Chạy theo Lan", Tick(At(20.1), mobs: mob).Reason);
        Assert.Contains("Chạy theo Lan", Tick(At(20.1), 8, mobs: mob).Reason);   // 12 m: vẫn chạy tới khi còn 8 m
        Assert.DoesNotContain("Chạy theo Lan", Tick(At(20.1), 12.2, mobs: mob).Reason);
    }

    [Fact]
    public void Beyond60Metres_AsksForTheCoachOnce_ThenWaitsForTheCast()
    {
        Assert.Contains("Chạy theo", Tick(At(60)).Reason);
        var go = Tick(At(60.1));
        Assert.Equal((AutoIntentKind.UiAction, "party_go", Lead), (go.Kind, go.UiKind, go.UiArg));
        _task.OnGoResult(true, _now);
        Assert.True(_task.Travelling);
        Assert.Equal(AutoIntentKind.None, Tick(At(60.1), dt: 4.4).Kind);
        Assert.Equal(AutoIntentKind.UiAction, Tick(At(60.1), dt: 0.2).Kind);
        _task.OnGoResult(false, _now);
        Assert.Equal(AutoIntentKind.None, Tick(At(60.1), dt: 3.9).Kind);
        Assert.Equal(AutoIntentKind.UiAction, Tick(At(60.1), dt: 0.2).Kind);
    }

    [Fact]
    public void SlowHostReply_DoesNotStackRequests()
    {
        Assert.Equal(AutoIntentKind.UiAction, Tick(At(90)).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(At(90), dt: 9.9).Kind);
        Assert.Equal(AutoIntentKind.UiAction, Tick(At(90), dt: 0.2).Kind);
    }

    [Fact]
    public void StandingStillNextToLeader_IsNotCountedAsBeingStuck()
    {
        Assert.Equal(AutoIntentKind.Move, Tick(At(8.1)).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(At(5)).Kind);
        Assert.Equal(AutoIntentKind.Move, Tick(At(8.1), dt: 5).Kind);
    }

    [Fact]
    public void LeaderBoardingACoach_IsFollowedAtOnce_OnlyWhenGoingFar()
    {
        Assert.Equal(AutoIntentKind.None, Tick(At(3) with { Destination = (60, 0) }).Kind);
        Assert.Equal("party_go", Tick(At(3) with { Destination = (60.1, 0) }).UiKind);
        _task.OnGoResult(true, _now);
        Assert.Equal(AutoIntentKind.None, Tick(At(3) with { Destination = (60.1, 0) }).Kind);
    }

    [Fact]
    public void LeaderGone_WaitsSixtySecondsThenStops_ButReturningResetsTheClock()
    {
        Assert.Equal(AutoIntentKind.None, Tick(null).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(null, dt: 59.9).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(At(3)).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(null).Kind);
        Assert.Equal(AutoIntentKind.Stop, Tick(null, dt: 60.1).Kind);
    }

    [Fact]
    public void LeaderDownRidingOrInAnotherInstance_WaitsAndOnlyFightsBack()
    {
        foreach (var lead in new[] { At(90) with { Alive = false }, At(90) with { Busy = "đang đi thuyền" }, At(90) with { InDungeon = true } })
        {
            Assert.Equal(AutoIntentKind.None, Tick(lead, mobs: Mob("idle", 6)).Kind);
            Assert.Contains("Tiếp cận m", Tick(lead, mobs: Mob("m", 6, Me)).Reason);
        }
        Assert.Contains("Chạy theo", Tick(At(15) with { InDungeon = true }, selfInDungeon: true).Reason);
        Assert.Equal(AutoIntentKind.None, Tick(At(15), alive: false).Kind);
    }

    [Theory]
    [InlineData(FollowFightMode.AssistLeader, "t")]
    [InlineData(FollowFightMode.Free, "t")]
    [InlineData(FollowFightMode.SupportOnly, null)]
    public void FightModes_PickTheLeadersTargetOrNothing(FollowFightMode mode, string? expected)
    {
        _cfg.FollowMode = mode;
        Tick(At(0) with { TargetId = "t" }, mobs: new[] { Mob("near", 5), Mob("t", 9) });
        var picked = AutoTargetPicker.Pick(new AutoPlaySnapshot { Self = new AutoSelfState { Id = Me, Level = 10 }, NearbyEnemies = new[] { Mob("near", 5), Mob("t", 9) } }, _cfg, null, _state);
        Assert.Equal(expected, picked?.Id);
    }

    [Fact]
    public void ChaseLimitIsFifteenMetresFromLeader_EvenWithASmallAnchorRadius()
    {
        (_cfg.AnchorRadiusMeters, _cfg.FollowMode) = (5, FollowFightMode.Free);
        AutoEntityInfo? Pick(double x)
        {
            Tick(At(0));
            return AutoTargetPicker.Pick(new AutoPlaySnapshot { Self = new AutoSelfState { Id = Me, Level = 10 }, NearbyEnemies = new[] { Mob("m", x) } }, _cfg, null, _state);
        }
        Assert.NotNull(Pick(15.0));
        Assert.Null(Pick(15.1));
    }

    [Fact]
    public void FollowersStandAtDifferentAngles()
    {
        Assert.Equal(3, new HashSet<double> { FollowAutoTask.AngleOf("player_1"), FollowAutoTask.AngleOf("player_2"), FollowAutoTask.AngleOf("player_3") }.Count);
    }

    [Fact]
    public void MutualAndCircularFollowIsRefused()
    {
        var f = new Dictionary<string, string> { ["b"] = "c", ["c"] = "a" };
        string Of(string id) => f.GetValueOrDefault(id, "");
        Assert.True(FollowRules.WouldLoop("a", "a", Of));
        Assert.True(FollowRules.WouldLoop("a", "c", Of));
        Assert.True(FollowRules.WouldLoop("a", "b", Of));
        Assert.False(FollowRules.WouldLoop("d", "b", Of));
    }
}
