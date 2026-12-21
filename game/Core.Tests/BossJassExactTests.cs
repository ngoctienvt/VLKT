using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Các điểm boss trước đây làm gần đúng, nay theo đúng JASS.</summary>
public class BossJassExactTests
{
    [Fact]
    public void Z2L_LaunchesFromWhereBossStoodHalfSecondEarlier()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0C4")!.Line!;
        Assert.Contains(skill.Effects, e => e.Kind == SkillEffectKind.Projectile);
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Internal, StatScale = 1,
            Length = 13.75, LineWidth = 3.125, TravelSpeed = 10, Delay = .5, LaunchOriginLeadSeconds = .5,
            Waves = 2, WaveInterval = .25, SampleMissileDisc = true, LaunchFacingJitterDeg = 180,
        };
        var sk = CombatTestKit.Skill("z2l", eff);
        var (w, boss, dummies) = CombatTestKit.Setup(sk);
        var launches = new List<MissileLaunchDto>();
        w.OnMissileLaunch += launches.Add;
        Assert.True(w.TryCast(boss, sk, null, 5, 0, out _, out var err), err);
        w.Tick(.2); boss.X = 3;       // đạn 2 tạo lúc .25 tại x=3
        w.Tick(.1); boss.X = 7;       // bay lúc .5 / .75: gốc vẫn là chỗ lúc tạo
        w.Tick(.5);
        Assert.Equal(2, launches.Count);
        Assert.Equal(0, launches[0].X, 6);
        Assert.Equal(3, launches[1].X, 6);
    }

    [Fact]
    public void WaveOriginLive_UsesCasterPositionAtCaptureTime()
    {
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.AoE, Shape = SkillShape.TargetCircle, DamageKind = DamageKind.Internal, StatScale = 1, Radius = 1,
            Waves = 3, Delay = .8, WaveInterval = .3, WaveAdvance = 2, WaveAngleDeg = 0, WaveAngleAbsolute = true,
            WaveOriginLiveAtSeconds = .5,
        };
        var sk = CombatTestKit.Skill("z2e", eff);
        var (w, boss, _) = CombatTestKit.Setup(sk);
        var centers = new List<double>();
        w.OnStrike += s => centers.Add(s.X);
        Assert.True(w.TryCast(boss, sk, null, 5, 0, out _, out var err), err);
        w.Tick(.3); boss.X = 10;
        w.Tick(.3);                   // .6: đã chụp vị trí x=10 lúc .5
        boss.X = 20;
        w.Tick(1.0);
        Assert.Equal(3, centers.Count);
        Assert.Equal(new[] { 12.0, 14.0, 16.0 }, centers.Select(c => Math.Round(c, 6)));
    }

    [Fact]
    public void HomingRandomTarget_PicksAnyEnemyInRange_OrNone()
    {
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.AoE, Shape = SkillShape.Single, DamageKind = DamageKind.Internal,
            HomingSpeed = 6, HomingSteps = 193, HomingContactRadius = 1.4, HomingRandomTargetRadius = 18.75,
            OnEnd = { new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.TargetCircle, Radius = 2, StatScale = 1, DamageKind = DamageKind.Internal } },
        };
        var sk = CombatTestKit.Skill("zhl", eff);
        var picked = new HashSet<string>();
        for (int seed = 0; seed < 30; seed++)
        {
            var (w, boss, dummies) = CombatTestKit.Setup(sk, seed: seed);
            var near = dummies.Where(d => double.Hypot(d.X, d.Z) <= 18.75).ToList();
            var hits = new List<string>();
            w.OnStrike += s => hits.AddRange(s.Hits.Select(h => h.VictimId));
            Assert.True(w.TryCast(boss, sk, null, 0, 0, out _, out var err), err);
            for (int i = 0; i < 200; i++) w.Tick(1 / 32.0);
            picked.UnionWith(hits.Where(h => near.Any(n => n.Id == h)));
            Assert.DoesNotContain("far", hits);
        }
        Assert.True(picked.Count >= 3);
    }

    private const double W = 1d / 64;

    [Fact]
    public void Zo7_CarriesBossSixTicks_AndRollsDotOncePerCast()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0C8")!.Line!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(ElementType.VoHe, e.Element);
        Assert.Equal(ElementType.Thuy, Assert.Single(e.OnHit).Element);
        Assert.Equal(300 * W, e.MissileCarryMaxDistance, 8);
        int both = 0;
        for (int seed = 0; seed < 300; seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            var a = targets[0]; a.X = 100 * W; a.Z = 0;
            var b = targets[1]; b.X = 250 * W; b.Z = 0;
            var aim = targets[6];
            world.EntitySource = () => new[] { boss, a, b, aim };
            var dot = new HashSet<string>();
            world.OnStrike += r => { if (world.Time > .5) foreach (var h in r.Hits) dot.Add(h.VictimId); };
            Assert.True(world.TryMobCast(boss, skill, aim));
            for (int i = 0; i < 7; i++) world.Tick(1d / 32);
            if (seed == 0) Assert.Equal(300 * W, boss.X, 8);
            for (int i = 0; i < 40; i++) world.Tick(1d / 32);
            Assert.NotEqual(1, dot.Count);   // một lần lăn DoP: cả hai hoặc không ai
            if (dot.Count == 2) both++;
        }
        Assert.InRange(both, 5, 50);
    }

    [Fact]
    public void Zok_EachArrowRollsItsOwnProc()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var effs = MobSkillCatalog.For("n06G")!.Line!.Effects;
        Assert.Equal(3, effs.Select(x => x.SharedProcKey).Distinct().Count());
        Assert.All(effs, x => Assert.Equal(ElementType.VoHe, x.Element));
    }

    [Fact]
    public void ZOB_ZoneCentersEightyWc3PastDashEnd()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var effs = MobSkillCatalog.For("n04U")!.Point!.Effects;
        Assert.Equal(80 * W, effs[1].DashForwardOffset, 8);
    }

    [Fact]
    public void ZlX_SweepsFromBehindBossHundredWc3PerFlaj()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var e = Assert.Single(MobSkillCatalog.For("n08V")!.Instant!.Effects);
        Assert.Equal(SkillEffectKind.Projectile, e.Kind);
        Assert.True(e.SampleMissileDisc);
        Assert.Equal(-200 * W, e.MissileStartOffset, 8);
        Assert.Equal(1000 * W, e.Length, 8);
        Assert.Equal(100 * W * 32, e.TravelSpeed, 8);
        Assert.Equal(30, e.Waves);
        Assert.Equal(.2 + 1d / 32, e.Delay, 8);
    }

    [Theory]
    [InlineData("n0F2")]
    [InlineData("n0BW")]
    public void ZFtZow_ControlImmuneOnlyWhileDashing(string unit)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(unit)!.Point!;
        Assert.True(skill.CastImmunity is { DashOnly: true, ControlImmunePct: 100 });
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        Assert.True(world.TryMobCast(boss, skill, targets[1]));
        Assert.Equal(100, boss.GetEffectiveStats().ControlImmunePct, 6);
        for (int i = 0; i < 64; i++) { boss.Tick(1d / 32); world.Tick(1d / 32); }
        Assert.Equal(0, boss.GetEffectiveStats().ControlImmunePct, 6);
        Assert.True(Db.Skills["minh_giao_09"].CastImmunity is { DashOnly: true });
        Assert.True(Db.Skills["thieu_lam_06"].CastImmunity is { DashOnly: true });
    }

    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void BonLangThuong_PlayerMatchesZo7()
    {
        var sk = Db.Skills["duong_gia_04"];
        var e = sk.Effects[0];
        Assert.Equal(SkillEffectKind.Projectile, e.Kind);
        Assert.Equal(350 * W, e.Length, 8);
        Assert.Equal(300 * W, e.MissileCarryMaxDistance, 8);
        Assert.Equal(.2, e.DamagePerPreviousTarget, 8);
        Assert.True(e.ProcPerWave && e.OnHitRequiresProc);
        var dot = Assert.Single(e.OnHit);
        Assert.Equal(5, dot.Waves);
        Assert.Equal(.8 * 7, dot.StatScale, 8);
        Assert.Equal(.8 * 3, dot.StatScalePerLevel, 8);
        Assert.Equal(ElementType.Thuy, dot.Element);
        Assert.Equal(ElementType.VoHe, e.Element);

        var (world, hero, targets) = CombatTestKit.Setup(sk, level: 1);
        var a = targets[0]; a.X = 100 * W; a.Z = 0;
        var b = targets[1]; b.X = 250 * W; b.Z = 0;
        world.EntitySource = () => new[] { hero, a, b };
        hero.BaseStats.IsMounted = true;
        Assert.True(world.TryCast(hero, sk, null, 10, 0, out _, out var err), err);
        for (int i = 0; i < 10; i++) world.Tick(1d / 32);
        Assert.Equal(300 * W, hero.X, 8);
    }

    [Fact]
    public void HomingMissiles_AnnounceTargetForFlightVfx()
    {
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.Damage, Shape = SkillShape.TargetCircle, DamageKind = DamageKind.Internal,
            HomingSpeed = 6, HomingSteps = 193, HomingContactRadius = 90 / 64.0, MissileStartOffset = 1,
        };
        var sk = CombatTestKit.Skill("homing", eff);
        var (w, boss, d) = CombatTestKit.Setup(sk);
        var hero = d[0]; hero.IsPlayer = true;
        var launches = new List<MissileLaunchDto>();
        w.OnMissileLaunch += launches.Add;
        Assert.True(w.TryCast(boss, sk, null, 4, 0, out _, out var err), err);
        for (int i = 0; i < 4; i++) w.Tick(1 / 32.0);
        var l = Assert.Single(launches);
        Assert.Equal(hero.Id, l.TargetId);
        Assert.Equal(6, l.Speed, 9);
        Assert.Equal(193 / 32.0, l.Seconds, 9);
        Assert.Equal(90 / 64.0, l.StopRadius, 9);
    }
}
