using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoMountRulesTests
{
    private readonly AutoPlayState _state = new();

    private static AutoEntityInfo Mob(double x, string target = "") =>
        new("m", "m", 5, 0, 100, 100, false, false, true, x, 0, target);

    private static AutoPlaySnapshot Snap(double now, bool mounted, double x = 0, string sect = "nga_my", bool canRide = true,
        params AutoEntityInfo[] mobs) => new()
    {
        NowSeconds = now,
        NearbyEnemies = mobs,
        Self = new AutoSelfState { Id = "me", SectId = sect, X = x, IsMounted = mounted, CanRide = canRide },
    };

    private AutoIntent? Decide(AutoPlaySnapshot snap, AutoEntityInfo? target = null, bool travelling = false) =>
        AutoMountRules.Decide(snap, _state, target, travelling);

    [Fact]
    public void Dismounts_when_target_is_within_12_m()
    {
        Assert.Null(Decide(Snap(0, mounted: true), Mob(12.1)));
        var intent = Decide(Snap(1, mounted: true), Mob(12));
        Assert.Equal(("ngoai_hinh", "ride"), (intent!.UiKind, intent.UiArg));
    }

    [Fact]
    public void Dismounts_when_attacked_without_a_target()
        => Assert.NotNull(Decide(Snap(0, mounted: true, mobs: Mob(5, "me"))));

    [Fact]
    public void Mounts_only_when_destination_is_over_25_m_and_nothing_attacks()
    {
        Assert.Null(Decide(Snap(0, mounted: false), Mob(25)));
        Assert.Null(Decide(Snap(1, mounted: false, mobs: Mob(20, "me")), Mob(30)));
        Assert.NotNull(Decide(Snap(2, mounted: false), Mob(25.1)));
    }

    [Fact]
    public void Mounts_while_running_on_a_quest_trip_even_if_chased()
    {
        Assert.Null(Decide(Snap(0, mounted: false), travelling: true)); // đang niệm Xa Phu, chưa chạy
        var chased = Snap(0.2, mounted: false, x: 1, mobs: Mob(2, "me"));
        Assert.NotNull(Decide(chased, travelling: true));
        Assert.Null(Decide(Snap(3, mounted: true, x: 2, mobs: Mob(3, "me")), travelling: true));
    }

    [Fact]
    public void Waits_2_seconds_between_toggles()
    {
        Assert.NotNull(Decide(Snap(0, mounted: true), Mob(5)));
        Assert.Null(Decide(Snap(1.9, mounted: true), Mob(5)));
        Assert.NotNull(Decide(Snap(2, mounted: true), Mob(5)));
    }

    [Fact]
    public void Leaves_Duong_Mon_and_players_without_a_mount_alone()
    {
        Assert.Null(Decide(Snap(0, mounted: true, sect: "duong_gia"), Mob(5)));
        Assert.Null(Decide(Snap(5, mounted: false, canRide: false), Mob(40)));
    }
}
