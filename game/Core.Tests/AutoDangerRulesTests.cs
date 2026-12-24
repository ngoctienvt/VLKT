using System;
using System.Collections.Generic;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoDangerRulesTests
{
    private readonly AutoPlayState _state = new();

    private static AutoPlaySnapshot Snap(double x = 0, double z = 0, double hp = 100, bool channel = false, double speed = 5, double manual = -100, AutoEntityInfo? target = null) => new()
    {
        NowSeconds = 10, LastManualInputSeconds = manual, NearbyEnemies = target == null ? Array.Empty<AutoEntityInfo>() : new[] { target }, SelectedTarget = target,
        Self = new AutoSelfState { Id = "me", Level = 10, X = x, Z = z, IsAlive = true, CurrentHp = hp, MaxHp = 100, CanMove = true, CanCast = true, IsChanneling = channel, MoveSpeed = speed, WeaponRangeMeters = 2, IsMeleeBranch = true }
    };

    private static DangerZone Disc(double x, double z, double r, double left = 3) => new(true, x, z, r, r, 10 + left);

    [Fact]
    public void LeavesACircleStraightOut_OneMetrePastTheEdge()
    {
        _state.Dangers.Add(Disc(0, 0, 4));
        var go = AutoDangerRules.Decide(Snap(1), _state)!;
        Assert.Equal((5.0, 0.0), (Math.Round(go.TargetX, 6), Math.Round(go.TargetZ, 6)));
        Assert.NotNull(AutoDangerRules.Decide(Snap(4.4), _state));
        Assert.Null(AutoDangerRules.Decide(Snap(4.5), _state));
    }

    [Fact]
    public void LeavesARectangleByTheNearestSide()
    {
        _state.Dangers.Add(new(false, 0, 0, 38, 60, 15));
        var go = AutoDangerRules.Decide(Snap(17), _state)!;
        Assert.Equal((20.0, 0.0), (Math.Round(go.TargetX, 6), Math.Round(go.TargetZ, 6)));
    }

    [Fact]
    public void DoesNotRunIntoAnotherZone()
    {
        _state.Dangers.Add(Disc(0, 0, 4));
        _state.Dangers.Add(Disc(7, 0, 3));
        var go = AutoDangerRules.Decide(Snap(1), _state)!;
        foreach (var d in _state.Dangers) Assert.True(d.EdgeDistance(go.TargetX, go.TargetZ) >= 1.0 - 1e-9);
    }

    [Fact]
    public void StaysWhenThereIsNoTime_AndForgetsExpiredZones()
    {
        _state.Dangers.Add(Disc(0, 0, 4, left: 0.79));
        Assert.Null(AutoDangerRules.Decide(Snap(1), _state));           // 4 m với 5 m/s cần 0,8 giây
        _state.Dangers[0] = Disc(0, 0, 4, left: 0.81);
        Assert.NotNull(AutoDangerRules.Decide(Snap(1), _state));
        _state.Dangers[0] = Disc(0, 0, 4, left: 0);
        Assert.Null(AutoDangerRules.Decide(Snap(1), _state));
        Assert.Empty(_state.Dangers);
    }

    [Fact]
    public void KeepsChannelingWhileHealthy_InterruptsBelowHalfHp()
    {
        _state.Dangers.Add(Disc(0, 0, 4));
        Assert.Null(AutoDangerRules.Decide(Snap(1, hp: 50, channel: true), _state));
        Assert.NotNull(AutoDangerRules.Decide(Snap(1, hp: 49.9, channel: true), _state));
    }

    [Fact]
    public void Brain_DodgesOnlyWhenIdleFarming_AndDoesNotWalkBackIn()
    {
        _state.Dangers.Add(Disc(0, 0, 4));
        _state.SetAnchor(0, 0);
        var mob = new AutoEntityInfo("m", "m", 10, 0, 100, 100, false, false, true, 0, 0, "me");
        AutoIntent Run(AutoPlayTier tier, double x, double manual = -100) =>
            AutoPlayBrain.Decide(Snap(x, manual: manual, target: mob), new() { Tier = tier }, null, _state);
        Assert.Equal("Né vùng nguy hiểm", Run(AutoPlayTier.Afk, 1).Reason);
        Assert.NotEqual("Né vùng nguy hiểm", Run(AutoPlayTier.Combat, 1).Reason);
        Assert.NotEqual("Né vùng nguy hiểm", Run(AutoPlayTier.Afk, 1, manual: 9.9).Reason);
        Assert.Equal((AutoIntentKind.None, "Chờ vùng nguy hiểm tan"), (Run(AutoPlayTier.Afk, 6).Kind, Run(AutoPlayTier.Afk, 6).Reason));
        _state.Dangers.Clear();
        Assert.Equal(AutoIntentKind.Move, Run(AutoPlayTier.Afk, 6).Kind);
    }

    [Fact]
    public void RunStats_AddUpAcrossLevelUps_AndIgnoreLosses()
    {
        long Need(int lv) => 100L * lv * lv;
        var st = new AutoRunStats();
        st.Start(0, 10, 9_000, 50);
        st.Track(11, 500, 50, false, Need);                    // 10 cần 10 000: thêm 1 000 rồi 500
        Assert.Equal(1_500, st.ExpGained);
        st.Track(11, 300, 170, true, Need);                    // mất kinh nghiệm khi chết
        st.Track(11, 300, 170, true, Need);
        st.Track(11, 700, 170, false, Need);
        Assert.Equal((1_900L, 120, 1), (st.ExpGained, st.ContributionGained, st.Deaths));
        Assert.Equal(0, st.ExpPerHour(29.9));
        Assert.Equal(1_900 * 60, st.ExpPerHour(60));
        Assert.Equal("", st.Summary(29, 0));
        Assert.Contains("1 giờ 5 phút", st.Summary(3_900, 7));
        Assert.Contains("7 nhiệm vụ Sư Môn, 120 cống hiến, trọng thương 1 lần.", st.Summary(3_900, 7));
    }
}
