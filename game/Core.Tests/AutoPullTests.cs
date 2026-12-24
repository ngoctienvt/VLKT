using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoPullTests
{
    private const string Me = "player_1";

    private static SkillDefinition Area(string targeting, SkillShape shape, double radius, double range = 0) => new()
    {
        Id = "aoe", Name = "Diện rộng", Cooldown = 6, Cast = new SkillCastSpec { Targeting = targeting, PointRange = range },
        Effects = { new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = shape, Radius = radius } }
    };
    private static readonly SkillDefinition Nova = Area(SkillTargeting.Self, SkillShape.SelfCircle, 5);

    private static AutoEntityInfo Mob(string id, double x, double z, double reach = 2.5, string type = "wolf") =>
        new(id, id, 1, 0, 100, 100, false, false, true, x, z)
        { UnitTypeId = type, HomeX = x, HomeZ = z, AcquireRange = 14, LeashRange = 28, AttackReach = reach, MoveSpeed = 4.2 };

    private static AutoPlaySnapshot Snap(double now, double x, double z, double hp, SkillDefinition sk, IEnumerable<AutoEntityInfo> mobs) => new()
    {
        NowSeconds = now, BranchSkills = new[] { sk }, NearbyEnemies = mobs.ToList(),
        Self = new AutoSelfState { Id = Me, Level = 10, X = x, Z = z, CurrentHp = hp, MaxHp = 100, CurrentMp = 1000, MaxMp = 1000, MoveSpeed = 5.5,
            IsMeleeBranch = true, SkillLevels = new Dictionary<string, int> { ["aoe"] = 1 } }
    };

    private static readonly AutoPlayConfig Afk = new() { Tier = AutoPlayTier.Afk, AnchorRadiusMeters = 40, AutoPickupLoot = false, AutoPullAoe = true };

    private static AutoPlayState Anchored() { var s = new AutoPlayState(); s.SetAnchor(0, 0); return s; }

    private static AutoEntityInfo[] Spread(double reach = 2.5) =>
        new[] { Mob("a", 15, 0, reach), Mob("b", 0, 15, reach), Mob("c", -14, 2, reach), Mob("d", 13, 12, reach) };

    [Fact]
    public void RallyMustStayWithinEightyPercentOfLeash()
    {
        Assert.True(AutoPullPlanner.RallyWithinLeash(Mob("a", 0, 0), 22, 0));
        Assert.False(AutoPullPlanner.RallyWithinLeash(Mob("a", 0, 0), 23, 0));
    }

    [Fact]
    public void SpreadMobs_ArePulled_ButRangedMobsWithSmallCircleAreNot()
    {
        var mobs = Spread();
        AutoPullPlan? Plan(SkillDefinition sk, AutoEntityInfo[] m) => AutoPullPlanner.Plan(new[] { (sk, 0.0) }, Snap(0, 0, 0, 100, sk, m), m[0], new(0, 0, 40), 4, 3, _ => true);
        var plan = Plan(Nova, mobs)!;
        Assert.InRange(plan.ExpectedHits, 3, 4);
        Assert.InRange(plan.Seconds, 0, 8);
        // Quái bắn từ 7 m đứng thành vòng quanh mình: vòng 3,1 m không phủ được 3 con.
        Assert.Null(Plan(Area(SkillTargeting.Self, SkillShape.SelfCircle, 3.1), Spread(7)));
    }

    [Fact]
    public void OtherMobTypeOnTheWay_SpoilsThePull()
    {
        var mobs = Spread().Append(Mob("bear", 5, 5, type: "bear")).ToArray();
        Assert.Null(AutoPullPlanner.Plan(new[] { (Nova, 0.0) }, Snap(0, 0, 0, 100, Nova, mobs), mobs[0], new(0, 0, 40), 8, 3, m => m.UnitTypeId == "wolf"));
    }

    [Theory]
    [InlineData(69, false)]
    [InlineData(70, true)]
    public void StartsOnlyWithSeventyPercentHealth(double hp, bool starts)
    {
        var state = Anchored();
        AutoPlayBrain.Decide(Snap(10, 0, 0, hp, Nova, Spread()), Afk, null, state);
        Assert.Equal(starts, state.Pull.Stage == AutoPullStage.Gather);
    }

    [Theory]
    [InlineData(51, AutoPullStage.Gather)]
    [InlineData(49, AutoPullStage.Fight)]
    public void AbortsBelowHalfHealth(double hp, AutoPullStage expected)
    {
        var state = Anchored();
        AutoPlayBrain.Decide(Snap(10, 0, 0, 70, Nova, Spread()), Afk, null, state);
        AutoPlayBrain.Decide(Snap(10.2, 1, 0, hp, Nova, Spread()), Afk, null, state);
        Assert.Equal(expected, state.Pull.Stage);
    }

    [Fact]
    public void SwitchedOff_NeverPulls()
    {
        var state = Anchored();
        var cfg = Afk.Clone();
        Assert.False(new AutoPlayConfig().AutoPullAoe);   // tắt sẵn, người chơi tự bật
        cfg.AutoPullAoe = false;
        AutoPlayBrain.Decide(Snap(10, 0, 0, 100, Nova, Spread()), cfg, null, state);
        Assert.Equal(AutoPullStage.None, state.Pull.Stage);
        var follow = Afk.Clone();
        follow.Task = AutoTaskKind.Follow;
        Assert.False(AutoPullRules.Enabled(follow));
        follow.FollowPull = true;
        Assert.True(AutoPullRules.Enabled(follow));
    }

    [Fact]
    public void Switch_OffDropsTheRunningPull_OnAlsoCoversFollowing()
    {
        var state = Anchored();
        var cfg = Afk.Clone();
        AutoPlayBrain.Decide(Snap(10, 0, 0, 100, Nova, Spread()), cfg, null, state);
        Assert.Equal(AutoPullStage.Gather, state.Pull.Stage);
        AutoPullRules.Switch(cfg, state.Pull, false);
        Assert.Equal(AutoPullStage.None, state.Pull.Stage);
        Assert.False(AutoPullRules.Enabled(cfg));
        AutoPlayBrain.Decide(Snap(12, 0, 0, 100, Nova, Spread()), cfg, null, state);
        Assert.Equal(AutoPullStage.None, state.Pull.Stage);
        cfg.Task = AutoTaskKind.Follow;
        AutoPullRules.Switch(cfg, state.Pull, true);
        Assert.True(AutoPullRules.Enabled(cfg));
    }

    [Fact]
    public void Sizer_FollowsHealthLeftAfterEachPull()
    {
        var s = new AutoPullSizer();
        Assert.Equal(3, s.Size("wolf", 3, 8, true));
        s.Report("wolf", 3, 71, false);
        Assert.Equal(4, s.Size("wolf", 3, 8, true));
        Assert.Equal(3, s.Size("wolf", 3, 8, false));
        Assert.Equal(3, s.Size("bear", 3, 8, true));
        s.Report("wolf", 4, 70, false);
        Assert.Equal(4, s.Size("wolf", 3, 8, true));
        s.Report("wolf", 4, 44, false);
        Assert.Equal(3, s.Size("wolf", 3, 8, true));
        s.Report("wolf", 3, 90, true);
        Assert.Equal(2, s.Size("wolf", 3, 8, true));
        s.Report("wolf", 2, 10, true);
        Assert.Equal(2, s.Size("wolf", 3, 8, true));
        s.Report("wolf", 8, 100, false);
        Assert.Equal(8, s.Size("wolf", 3, 8, true));
        Assert.Equal(5, s.Size("wolf", 3, 5, true));
    }

    /// <summary>Chạy bộ não thật với AI quái thật tới lúc tung chiêu: đủ con trong vùng và không con nào bỏ về.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RealMobAi_IsGatheredWithoutLeashing(int seed)
    {
        var rng = new Random(seed);
        var hero = new CombatEntity { Id = Me, IsPlayer = true, Team = 0, BaseStats = new CombatStats { MaxHp = 1e6 }, CurrentHp = 1e6 };
        var mobs = new List<(CombatEntity E, MobAiController Ai)>();
        for (int i = 0; i < 4; i++)
        {
            double a = (i + rng.NextDouble() * 0.5) * Math.PI / 2, r = 10 + rng.NextDouble() * 6;
            var e = new CombatEntity { Id = "m" + i, UnitTypeId = "wolf", Team = 1, X = Math.Cos(a) * r, Z = Math.Sin(a) * r,
                BaseStats = new CombatStats { MaxHp = 100, TocChay = 270 }, CurrentHp = 100 };
            (e.HomeX, e.HomeZ) = (e.X, e.Z);
            mobs.Add((e, new MobAiController { AggroRange = 14, LeashRange = 28, AttackRange = 1.5 }));
        }
        var state = Anchored();
        var cfg = Afk.Clone();
        cfg.AoeSkillThreshold = 3;
        AutoIntent last = AutoIntent.None();
        for (double t = 0; t < 14; t += 0.05)
        {
            if (Math.Abs(t / 0.2 - Math.Round(t / 0.2)) < 1e-6)
            {
                last = AutoPlayBrain.Decide(Snap(100 + t, hero.X, hero.Z, 100, Nova, mobs.Select(m => Mob(m.E.Id, m.E.X, m.E.Z) with
                    { HomeX = m.E.HomeX, HomeZ = m.E.HomeZ, TargetEntityId = m.Ai.CurrentTargetId, MoveSpeed = 270 / 64.0, ReturningHome = m.Ai.State == MobAiState.ReturnHome })), cfg, null, state);
                if (last.Kind == AutoIntentKind.CastSkill) break;
            }
            if (last.Kind == AutoIntentKind.Move)
            {
                double d = double.Hypot(last.TargetX - hero.X, last.TargetZ - hero.Z), step = Math.Min(d, 5.5 * 0.05);
                if (d > 1e-6) { hero.X += (last.TargetX - hero.X) * step / d; hero.Z += (last.TargetZ - hero.Z) * step / d; }
            }
            foreach (var (e, ai) in mobs)
            {
                ai.Update(e, new[] { hero }, 0.05, rng);
                Assert.NotEqual(MobAiState.ReturnHome, ai.State);
            }
        }
        Assert.Equal(AutoIntentKind.CastSkill, last.Kind);
        Assert.True(mobs.Count(m => double.Hypot(m.E.X - hero.X, m.E.Z - hero.Z) <= 5) >= 3, $"{last.Reason}; " + string.Join("; ", state.Log.Entries.Select(l => $"{l.TimeSeconds:F1} {l.Reason}")) + $" hero {hero.X:F1},{hero.Z:F1} " + string.Join(" ", mobs.Select(m => $"({m.E.X:F1},{m.E.Z:F1} {m.Ai.CurrentTargetId})")));
    }
}
