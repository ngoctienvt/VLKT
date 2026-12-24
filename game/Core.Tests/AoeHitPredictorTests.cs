using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VLKT.Core.AutoPlay;
using Xunit;
using Xunit.Abstractions;

namespace VLKT.Core.Tests;

public class AoeHitPredictorTests
{
    private readonly ITestOutputHelper _out;
    public AoeHitPredictorTests(ITestOutputHelper o) => _out = o;

    private static SkillDefinition Area(string targeting, SkillShape shape, double radius, double range = 0) => new()
    {
        Id = "aoe", Name = "aoe", Cooldown = 5, Cast = new SkillCastSpec { Targeting = targeting, PointRange = range },
        Effects = { new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = shape, Radius = radius, Length = 8, LineWidth = 2, ConeAngleDeg = 60 } }
    };

    private static AutoEntityInfo Mob(double x, double z, string target = "") =>
        new($"m{x:0.##}_{z:0.##}", "m", 1, 0, 100, 100, false, false, true, x, z, target);

    private static readonly AutoSelfState Me = new() { Id = "me", SkillLevels = new Dictionary<string, int> { ["aoe"] = 1 } };

    [Fact]
    public void AroundSelf_CountsAroundHeroNotTarget()
    {
        var sk = Area(SkillTargeting.Self, SkillShape.SelfCircle, 5);
        var ring = new[] { Mob(4, 0), Mob(-4, 0), Mob(0, 4), Mob(0, -4) };
        Assert.Equal(4, AoeHitPredictor.Predict(sk, Me, ring, ring[0]).Hits);
        var far = new[] { Mob(12, 0), Mob(12, 1), Mob(12, -1) };
        Assert.Equal(0, AoeHitPredictor.Predict(sk, Me, far, far[0]).Hits);
    }

    [Fact]
    public void PointCircle_FindsTheBestCentre()
    {
        var sk = Area(SkillTargeting.Point, SkillShape.TargetCircle, 3.1, 12);
        // Bốn con nằm trên vòng bán kính 3 m quanh (6,0); mục tiêu là con đứng lẻ bên trái.
        var mobs = new[] { Mob(9, 0), Mob(3, 0), Mob(6, 3), Mob(6, -3), Mob(-5, 0) };
        var p = AoeHitPredictor.Predict(sk, Me, mobs, mobs[4]);
        Assert.Equal(4, p.Hits);
        Assert.True(p.FreeAim);
        Assert.InRange(double.Hypot(p.AimX - 6, p.AimZ), 0, 0.2);
        // Cùng đám đó nhưng ngoài tầm đặt điểm.
        var far = mobs.Select(m => m with { X = m.X + 20 }).ToArray();
        var none = AoeHitPredictor.Predict(Area(SkillTargeting.Point, SkillShape.TargetCircle, 3.1, 2), Me, far, far[4]);
        Assert.False(none.FreeAim);
        Assert.Equal(1, none.Hits);
    }

    [Fact]
    public void FacingLine_TurnsToTheFullerDirection()
    {
        var sk = Area(SkillTargeting.Facing, SkillShape.Line, 0);
        var mobs = new[] { Mob(-3, 0), Mob(2, 2), Mob(4, 4), Mob(5, 5) };
        var p = AoeHitPredictor.Predict(sk, Me, mobs, mobs[0]);
        Assert.Equal(3, p.Hits);
        Assert.InRange(p.AimZ / p.AimX, 0.99, 1.01);
    }

    [Fact]
    public void ChasingMob_IsPredictedAtItsAttackRange()
    {
        var mob = Mob(10, 0, "me") with { MoveSpeed = 4, AttackReach = 3 };
        Assert.Equal((6.0, 0.0), AoeHitPredictor.Future(mob, Me, 1));
        Assert.Equal((3.0, 0.0), AoeHitPredictor.Future(mob, Me, 5));
        Assert.Equal((10.0, 0.0), AoeHitPredictor.Future(mob with { TargetEntityId = "" }, Me, 5));
    }

    [Fact]
    public void Rotation_HoldsAroundSelfSkillUntilMobsArrive()
    {
        var sk = Area(SkillTargeting.Self, SkillShape.SelfCircle, 5);
        AutoIntent? Decide(params AutoEntityInfo[] mobs) => AutoRotationRules.DecideOffensiveRotation(
            new AutoPlaySnapshot { Self = new AutoSelfState { Id = "me", CurrentMp = 1000, SkillLevels = Me.SkillLevels }, BranchSkills = new[] { sk }, NearbyEnemies = mobs },
            new AutoPlayConfig { Tier = AutoPlayTier.Afk }, null, mobs[0], null, out _, out _);
        Assert.Null(Decide(Mob(9, 0), Mob(9, 1), Mob(9, 2)));
        Assert.Equal("aoe", Decide(Mob(4, 0), Mob(-4, 0), Mob(0, 4))!.SkillId);
    }

    /// <summary>Vùng ngẫu nhiên, lướt, tường, vòng đạn: số con trúng không cố định nên không so từng con được.</summary>
    private static bool Unpredictable(SkillDefinition s) => s.Effects.Any(e => e.Kind is SkillEffectKind.Dash or SkillEffectKind.Trap
        || e.ScatterRadius > 0 || e.ScatterSquareHalf > 0 || e.ScatterRect.Count > 0 || e.MaxTargets > 0 || e.RingRadius > 0 || e.RandomOriginSquareHalf > 0
        || e.RandomBranchAngleRangesDeg.Count > 0 || e.RandomOriginAlongStep > 0 || e.RandomBranchRotationMaxDeg > 0 || e.LaunchFacingJitterDeg > 0
        || e.VolleyRotationMaxDeg > 0 || e.VolleyRotationsDeg.Count > 0 || e.ProbeRange > 0 || e.SnapshotEnemyRadius > 0 || e.RepeatOriginRadius > 0 || e.ProcGate.Length > 0
        || e.AbsoluteWaveStepDeg != 0 || e.OnlyTargetElement != null || e.FirstPlayerOnly);

    [Fact]
    public void Prediction_MatchesRealStrikes_ForEveryPredictableAreaSkill()
    {
        var content = ContentDatabase.LoadFromDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Content")));
        var wrong = new List<string>();
        int checkedCount = 0;
        foreach (var sk in content.Sects.Values.SelectMany(x => x.Branches).SelectMany(b => b.SkillIds).Distinct().Select(id => content.Skills[id]).Where(s => !s.IsPassive && AoeHitPredictor.HasArea(s) && !Unpredictable(s) && s.RequiresPet.Length == 0))
        {
            for (int seed = 0; seed < 3; seed++)
            {
                var rng = new Random(seed * 7919 + 17);
                var hero = new CombatEntity { Id = "player_1", IsPlayer = true, Team = 0, Level = 100, FreeCasting = true,
                    BaseStats = new CombatStats { MaxHp = 1e9, MaxMp = 1e9, NgoaiCong = 10, NoiKich = 10 }, CurrentHp = 1e9, CurrentMp = 1e9 };
                hero.SkillLevels[sk.Id] = 1;
                hero.AddNoKhi(10);
                foreach (var id in sk.RequiresComboFrom) hero.ComboWindows[id] = (0, 100);
                var world = new CombatWorld(content.Skills, rng);
                var all = new List<CombatEntity> { hero };
                world.EntitySource = () => all;
                world.Register(hero);
                var mobs = new List<CombatEntity>();
                for (int i = 0; i < 9; i++)
                {
                    double a = rng.NextDouble() * Math.PI * 2, r = 1 + rng.NextDouble() * 9;
                    var m = new CombatEntity { Id = "m" + i, Team = 1, X = Math.Cos(a) * r, Z = Math.Sin(a) * r, BaseStats = new CombatStats { MaxHp = 1e12, KnockbackResistPct = 100 }, CurrentHp = 1e12 };
                    mobs.Add(m);
                    all.Add(m);
                    world.Register(m);
                }
                var infos = mobs.Select(m => new AutoEntityInfo(m.Id, m.Id, 1, 0, 1, 1, false, false, true, m.X, m.Z)).ToList();
                var target = infos.OrderBy(m => double.Hypot(m.X, m.Z)).First();
                var p = AoeHitPredictor.Predict(sk, new AutoSelfState { Id = hero.Id }, infos, target);
                var hit = new HashSet<string>();
                world.OnStrike += rec => { if (!rec.FollowUp || sk.Effects.Any(e => e.StopOnFirstHit)) foreach (var h in rec.Hits) if (h.VictimId.StartsWith('m')) hit.Add(h.VictimId); };
                var spots = mobs.Select(m => (m, m.X, m.Z)).ToList();
                var (ax, az) = RearShotRules.IsRearShot(sk) && p.FreeAim ? RearShotRules.Opposite(hero.X, hero.Z, p.AimX, p.AimZ) : (p.AimX, p.AimZ);
                if (!world.TryCast(hero, sk, p.FreeAim ? null : mobs.First(m => m.Id == target.Id), ax, az, out var res, out var err)) { if (seed == 0) _out.WriteLine($"bỏ {sk.Id}: {err}"); break; }
                foreach (var rec in res!.ImmediateStrikes) if (!rec.FollowUp || sk.Effects.Any(e => e.StopOnFirstHit)) foreach (var h in rec.Hits) if (h.VictimId.StartsWith('m')) hit.Add(h.VictimId);
                for (int t = 0; t < 160; t++)
                {
                    world.Tick(0.05);
                    foreach (var (m, x, z) in spots) (m.X, m.Z) = (x, z);   // quái đứng yên, chỉ so hình vùng trúng
                }
                checkedCount++;
                if (hit.Count != p.Hits) wrong.Add($"{sk.Id}#{seed}: đoán {p.Hits}, thật {hit.Count}");
            }
        }
        _out.WriteLine($"{checkedCount} lượt, lệch {wrong.Count}\n" + string.Join("\n", wrong));
        Assert.True(checkedCount > 100);
        Assert.Empty(wrong);
    }
}
