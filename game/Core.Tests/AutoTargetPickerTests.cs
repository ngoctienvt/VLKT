using System.Collections.Generic;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoTargetPickerTests
{
    private static AutoEntityInfo Mob(string id, double x, double z, bool elite = false, bool boss = false, string targetId = "", int level = 30)
        => new(id, id, level, 0, 1000, 1000, boss, elite, true, x, z, targetId);

    private static AutoPlaySnapshot MakeSnap(IReadOnlyList<AutoEntityInfo> enemies, double now = 10.0) => new()
    {
        NowSeconds = now,
        CombatTimeSeconds = now,
        Self = new AutoSelfState { Id = "player_1", Level = 30, X = 0, Z = 0, CurrentHp = 1000, MaxHp = 1000, IsAlive = true },
        NearbyEnemies = enemies
    };

    [Fact]
    public void NeverPicksMobOutsideAnchorRadius()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0 };

        var outside = Mob("m_far", 21.0, 0);
        var picked = AutoTargetPicker.Pick(MakeSnap(new[] { outside }), cfg, null, state);
        Assert.Null(picked);

        var inside = Mob("m_in", 19.5, 0);
        var pickedIn = AutoTargetPicker.Pick(MakeSnap(new[] { outside, inside }), cfg, null, state);
        Assert.Equal("m_in", pickedIn?.Id);
    }

    [Fact]
    public void MobAttackingSelf_BeatsCloserMob()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0 };

        var closer = Mob("m_close", 2, 0);
        var attacker = Mob("m_atk", 12, 0, targetId: "player_1");
        var picked = AutoTargetPicker.Pick(MakeSnap(new[] { closer, attacker }), cfg, null, state);
        Assert.Equal("m_atk", picked?.Id);
    }

    [Fact]
    public void AvoidElites_SkipsElitesAndBosses()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0, AvoidElites = true };

        var elite = Mob("e1", 2, 0, elite: true);
        var boss = Mob("b1", 3, 0, boss: true);
        var normal = Mob("n1", 10, 0);
        var picked = AutoTargetPicker.Pick(MakeSnap(new[] { elite, boss, normal }), cfg, null, state);
        Assert.Equal("n1", picked?.Id);
    }

    [Fact]
    public void BlacklistedMob_IsSkippedUntil10SecondsExpire()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        state.Blacklist("m1", now: 10.0, durationSeconds: 10.0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0 };
        var mob = Mob("m1", 2, 0);

        Assert.Null(AutoTargetPicker.Pick(MakeSnap(new[] { mob }, now: 19.9), cfg, null, state));
        Assert.Equal("m1", AutoTargetPicker.Pick(MakeSnap(new[] { mob }, now: 20.0), cfg, null, state)?.Id);
    }

    [Fact]
    public void SkipsMobTargetingAnotherPlayerInCoop()
    {
        var state = new AutoPlayState();
        state.SetAnchor(0, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 20.0 };

        var otherPlayerMob = Mob("m_other", 2, 0, targetId: "player_2");
        Assert.Null(AutoTargetPicker.Pick(MakeSnap(new[] { otherPlayerMob }), cfg, null, state));
    }
}
