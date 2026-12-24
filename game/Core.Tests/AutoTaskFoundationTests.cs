using System.Collections.Generic;
using System.Text.Json;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoTaskFoundationTests
{
    private const string Me = "player_1", Lead = "player_2";

    private static AutoEntityInfo Mob(string id, double x, string type = "wolf", string target = "", bool elite = false, bool back = false) =>
        new(id, id, 10, 0, 100, 100, false, elite, true, x, 0, target) { UnitTypeId = type, ReturningHome = back };

    private static AutoEntityInfo? Pick(AutoTargetFilter filter, AutoPlayConfig? cfg, params AutoEntityInfo[] mobs)
    {
        var state = new AutoPlayState { Filter = filter };
        state.SetAnchor(0, 0);
        return AutoTargetPicker.Pick(new AutoPlaySnapshot { Self = new AutoSelfState { Id = Me, Level = 10 }, NearbyEnemies = mobs },
            cfg ?? new AutoPlayConfig { Tier = AutoPlayTier.Afk }, null, state);
    }

    [Fact]
    public void TwoAutoAttackSkills_ToggleOnlyThePreferredOne()
    {
        SkillDefinition Strike(string id) => new() { Id = id, Name = id, Cast = new SkillCastSpec(),
            Effects = { new SkillEffectDef { Kind = SkillEffectKind.Damage, Shape = SkillShape.Single, StatScale = 1 } } };
        var skills = new[] { Strike("a"), Strike("b") };
        var preset = new AutoBranchPreset { Roles = { ["a"] = "auto_attack", ["b"] = "auto_attack" } };
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, SkillPriorityOrder = { "b", "a" } };
        AutoIntent? Decide(string on) => AutoRotationRules.DecideOffensiveRotation(new AutoPlaySnapshot
        {
            BranchSkills = skills, NearbyEnemies = new[] { Mob("w", 1) },
            Self = new AutoSelfState { Id = Me, CurrentMp = 100, AutoCastSkillId = on, SkillLevels = new Dictionary<string, int> { ["a"] = 1, ["b"] = 1 } }
        }, cfg, preset, Mob("w", 1), null, out _, out _);
        Assert.Equal((AutoIntentKind.ToggleAutoAttack, "b"), (Decide("")!.Kind, Decide("")!.SkillId));
        Assert.Equal((AutoIntentKind.ToggleAutoAttack, "b"), (Decide("a")!.Kind, Decide("a")!.SkillId));
        Assert.NotEqual(AutoIntentKind.ToggleAutoAttack, Decide("b")?.Kind);
    }

    [Fact]
    public void OldSave_ReadsAsStayInPlace()
    {
        var cfg = JsonSerializer.Deserialize<AutoPlayConfig>("{\"Tier\":3,\"AnchorRadiusMeters\":25}")!;
        cfg.Normalize();
        Assert.Equal(AutoTaskKind.Stay, cfg.Task);
        Assert.Equal(AutoPlayTier.Afk, cfg.Tier);
        cfg.Task = (AutoTaskKind)99;
        cfg.Normalize();
        Assert.Equal(AutoTaskKind.Stay, cfg.Task);
    }

    [Fact]
    public void ManualGrace_IsFiveSecondsOnlyWhileATaskRuns()
    {
        Assert.Equal(0.3, AutoTaskRules.ManualGrace(new() { Tier = AutoPlayTier.Afk }));
        Assert.Equal(0.3, AutoTaskRules.ManualGrace(new() { Tier = AutoPlayTier.Combat, Task = AutoTaskKind.SuMon }));
        Assert.Equal(5.0, AutoTaskRules.ManualGrace(new() { Tier = AutoPlayTier.Afk, Task = AutoTaskKind.SuMon }));
    }

    [Theory]
    [InlineData(AutoTaskKind.Stay, true, false)]
    [InlineData(AutoTaskKind.SuMon, true, true)]
    [InlineData(AutoTaskKind.SuMon, false, false)]
    [InlineData(AutoTaskKind.Follow, false, true)]
    public void ZoneChange_KeepsAutoOnlyForTaskTravel(AutoTaskKind task, bool travelling, bool keeps) =>
        Assert.Equal(keeps, AutoTaskRules.KeepsRunningOnZoneChange(new() { Tier = AutoPlayTier.Afk, Task = task }, travelling));

    [Fact]
    public void QuestFilter_AttacksOnlyItsTypeButHitsBack()
    {
        var filter = new AutoTargetFilter { OnlyUnitType = "wolf" };
        Assert.Equal("w", Pick(filter, null, Mob("b", 2, "bear"), Mob("w", 9))!.Id);
        Assert.Null(Pick(filter, null, Mob("b", 2, "bear")));
        Assert.Equal("b", Pick(filter, null, Mob("b", 2, "bear", Me), Mob("w", 9))!.Id);
        Assert.Equal("w", Pick(filter, null, Mob("gone", 2, back: true), Mob("w", 9))!.Id);
    }

    [Fact]
    public void QuestElite_ComesFirstEvenWhenAvoidingElites()
    {
        var filter = new AutoTargetFilter { OnlyUnitType = "wolf", PreferElites = true };
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Afk, AvoidElites = true };
        Assert.Equal("e", Pick(filter, cfg, Mob("w", 2, target: Me), Mob("e", 9, elite: true))!.Id);
        Assert.Null(Pick(AutoTargetFilter.None, cfg, Mob("e", 9, elite: true)));
        Assert.Null(Pick(filter with { ElitesOnly = true }, cfg, Mob("w", 2)));
    }

    [Fact]
    public void FollowFilter_PrioritisesSelfThenLeaderThenLeadersTarget()
    {
        var lead = new AutoTargetFilter { Leader = new(Lead, 0, 0, "t", FollowFightMode.AssistLeader) };
        var onMe = Mob("me", 9, target: Me); var onLead = Mob("lead", 8, target: Lead);
        var focus = Mob("t", 7); var near = Mob("n", 1);
        Assert.Equal("me", Pick(lead, null, near, focus, onLead, onMe)!.Id);
        Assert.Equal("lead", Pick(lead, null, near, focus, onLead)!.Id);
        Assert.Equal("t", Pick(lead, null, near, focus)!.Id);
        Assert.Null(Pick(lead, null, near));
        var free = lead with { Leader = lead.Leader! with { Mode = FollowFightMode.Free } };
        Assert.Equal("n", Pick(free, null, near)!.Id);
        var support = lead with { Leader = lead.Leader! with { Mode = FollowFightMode.SupportOnly } };
        Assert.Null(Pick(support, null, near, focus, onLead, onMe));
    }

    [Fact]
    public void FollowFilter_DropsMobsBeyondFifteenMetresOfLeader()
    {
        var lead = new AutoTargetFilter { Leader = new(Lead, 0, 0, "t", FollowFightMode.AssistLeader) };
        Assert.Equal("t", Pick(lead, null, Mob("t", 15.0))!.Id);
        Assert.Null(Pick(lead, null, Mob("t", 15.1)));
    }
}
