using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class MovingScatterTests
{
    [Theory]
    [InlineData("n04O", false, 16)]
    [InlineData("n0DR", false, 16)]
    [InlineData("n0E9", true, 24)]
    public void FirestonesLockEachWarningBeforeImpact(string id, bool point, int fe)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (point ? kit.Point : kit.Instant)!;
        Assert.Equal(.051 * fe, Assert.Single(skill.Effects).ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var warnings = new List<HitEventDto>();
        var hits = new List<StrikeRecord>();
        world.OnGroundWarning += w => warnings.Add(CombatNetEvents.Deserialize<HitEventDto>(CombatNetEvents.Serialize(w))!);
        world.OnStrike += hits.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 55; i++)
        {
            boss.X = i * 30;
            world.Tick(.1);
            Assert.Equal(System.Math.Min(i + 1, 50), warnings.Count);
            Assert.Equal(System.Math.Max(i - 4, 0), hits.Count);
            if (i < 50) Assert.InRange(warnings[i].X, boss.X - 12.5, boss.X + 12.5);
            if (i < 5) continue;
            var w = warnings[i - 5];
            Assert.True(w.GroundWarning);
            Assert.Equal((w.StrikeIndex, w.X, w.Z), (hits[^1].StrikeIndex, hits[^1].X, hits[^1].Z));
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Theory]
    [InlineData("n05T", false, 16)]
    [InlineData("n0EU", true, 20)]
    public void TidalPulseSamplesMovingCaster(string id, bool point, int fe)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(id)!;
        var skill = (point ? kit.Point : kit.Instant)!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * fe, effect.ScaleAt(1), 8);
        Assert.Equal(1, effect.TargetManaLossPct);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var hits = new List<StrikeRecord>();
        world.OnStrike += hits.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 16; i++)
        {
            boss.Z += 30;
            world.Tick(.2);
            Assert.Equal(i + 1, hits.Count);
            Assert.InRange(hits[i].Z, boss.Z - 9.375, boss.Z + 9.375);
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void FirestoneLocksEachWarningAndRootsBeforeDamage()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04A")!.Instant!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(DamageKind.Internal, e.DamageKind);
        Assert.Equal(200d / 64, e.Radius);
        Assert.Equal(500d / 64, e.ScatterSquareHalf);
        var root = Assert.Single(e.PreDamageDebuffs);
        Assert.Equal(ControlStatus.Root, root.Control);
        Assert.Equal(1.5, root.Duration);
        Assert.Equal(100, root.ControlRatePct);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        var warnings = new List<HitEventDto>();
        var hits = new List<StrikeRecord>();
        var hpAtRoot = new List<double>();
        world.OnGroundWarning += warnings.Add;
        world.OnStrike += hits.Add;
        world.OnBuff += b => { if (b.BuffId == root.Id) hpAtRoot.Add(victim.CurrentHp); };
        double initial = victim.CurrentHp;
        Assert.True(world.TryMobCast(boss, skill, victim));
        for (int tick = 1; tick <= 59; tick++)
        {
            boss.X = tick * 30;
            world.Tick(.1);
            Assert.Equal(System.Math.Min(18, tick / 3), warnings.Count);
            Assert.Equal(System.Math.Max(0, (tick - 5) / 3), hits.Count);
            if (tick == 3) (victim.X, victim.Z) = (warnings[0].X, warnings[0].Z);
            if (tick == 8) Assert.True(victim.CurrentHp < initial);
        }
        Assert.Equal(initial, Assert.Single(hpAtRoot));
        for (int i = 0; i < 18; i++)
        {
            var w = warnings[i];
            Assert.InRange(System.Math.Abs(w.X - 90 * (i + 1)), 0, 500d / 64);
            Assert.InRange(System.Math.Abs(w.Z), 0, 500d / 64);
            Assert.Equal((w.X, w.Z, w.StrikeIndex), (hits[i].X, hits[i].Z, hits[i].StrikeIndex));
        }
    }

    [Fact]
    public void FallingPairsUseIndependentHostPointsAndLandTwelveTicksLater()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04X")!.Instant!;
        Assert.Equal(2, skill.Effects.Count);
        for (int i = 0; i < 2; i++)
        {
            var e = skill.Effects[i];
            Assert.Equal(DamageKind.Physical, e.DamageKind);
            Assert.Equal(.051 * 16, e.ScaleAt(1), 8);
            Assert.Equal(200d / 64, e.Radius);
            var buff = Assert.Single(e.HitBuffs);
            Assert.Equal(ControlStatus.Stun, buff.Control);
            Assert.Equal(2, buff.Duration);
            Assert.Equal(100, buff.ControlRatePct);
            var step = Assert.Single(skill.Vfx.Steps, s => s.MatchesWave(i, 49));
            Assert.Equal(480d / 64, step.HeightOffset);
            Assert.Equal(12d / 32, step.FallSeconds);
            Assert.Equal(2, step.Scale);
        }
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var points = new Dictionary<int, HitEventDto>();
        var warnings = new List<HitEventDto>();
        int impacts = 0;
        world.OnGroundWarning += w =>
        {
            var peer = CombatNetEvents.Deserialize<HitEventDto>(CombatNetEvents.Serialize(w))!;
            Assert.True(peer.GroundWarning);
            Assert.InRange(peer.X, boss.X - 12.5, boss.X + 12.5);
            Assert.InRange(peer.Z, boss.Z - 12.5, boss.Z + 12.5);
            points.Add(peer.StrikeIndex, peer);
            warnings.Add(peer);
        };
        world.OnStrike += r =>
        {
            var p = points[r.StrikeIndex];
            Assert.Equal((p.X, p.Z, p.Wave, p.EffectIndex), (r.X, r.Z, r.Wave, r.EffectIndex));
            impacts++;
        };
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 1; i <= 315; i++)
        {
            boss.X = 30 * i;
            world.Tick(.025);
            Assert.Equal(2 * System.Math.Min(50, i / 6), warnings.Count);
            Assert.Equal(2 * System.Math.Max(0, (i - 15) / 6), impacts);
        }
        for (int i = 0; i < 100; i += 2)
        {
            Assert.NotEqual(warnings[i].EffectIndex, warnings[i+1].EffectIndex);
            Assert.NotEqual(warnings[i].X, warnings[i+1].X);
            Assert.NotEqual(warnings[i].Z, warnings[i+1].Z);
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void AbsoluteSpiralUsesCastOriginAndSharesAllPointsWithPeer()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n054")!.Instant!;
        var (world, boss, _) = CombatTestKit.Setup(skill);
        boss.X = 2;
        boss.Z = -3;
        var hits = new List<StrikeRecord>();
        world.OnStrike += hits.Add;
        Assert.True(world.TryCast(boss, skill, null, 2, 1, out var cast, out _));
        var dto = CombatNetEvents.ToDto(cast!);
        var peer = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(dto))!;
        var points = peer.Geometry!.Scatter!;
        Assert.Equal(32, points.Count);
        boss.X = 40;
        world.Tick(.3);
        Assert.Empty(hits);
        for (int i = 0; i < 32; i++)
        {
            world.Tick(.15);
            Assert.Equal(i + 1, hits.Count);
            double radius = (100 + 30 * i) / 64d;
            double angle = (i % 8) * System.Math.PI / 4;
            Assert.Equal(2 + radius * System.Math.Sin(angle), hits[i].X, 7);
            Assert.Equal(-3 + radius * System.Math.Cos(angle), hits[i].Z, 7);
            Assert.Equal((points[i].X, points[i].Z), (hits[i].X, hits[i].Z));
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void SpiralDirectLossPrecedesDamageAndSurvivesDodge()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n054")!.Instant!;
        var e = Assert.Single(skill.Effects);
        var layers = skill.Vfx.Steps.FindAll(s => s.Kind == "scatter");
        Assert.Equal(2, layers.Count);
        Assert.Equal(0d, layers[0].DestroyAfter);
        Assert.Equal(.3, layers[1].DestroyAfter);
        Assert.Equal(.6, layers[1].Scale);
        foreach (var layer in layers)
        {
            Assert.Equal(32, layer.Repeat);
            Assert.Equal(.15, layer.At);
            Assert.Equal(.15, layer.Every);
            Assert.Equal("EFF_magic.mdl", layer.Model);
        }
        var slow = Assert.Single(e.PreDamageDebuffs);
        Assert.Equal(ControlStatus.Slow, slow.Control);
        Assert.Equal(3, slow.Duration);
        Assert.Equal(DamageKind.Internal, e.DamageKind);
        bool dodge = false, landed = false;
        for (int seed = 0; seed < 50 && !(dodge && landed); seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            var v = targets[0];
            v.IsStaticDummy = false;
            v.BaseStats.NeTranh = 10000;
            v.CurrentHp = 50000;
            (v.X, v.Z) = (0, 100d / 64);
            world.EntitySource = () => new[] { boss, v };
            double atSlow = 0;
            world.OnBuff += b => { if (b.BuffId == slow.Id) atSlow = v.CurrentHp; };
            HitEventDto? peer = null;
            world.OnStrike += r => peer = CombatNetEvents.Deserialize<HitEventDto>(
                CombatNetEvents.Serialize(CombatNetEvents.ToDto(r, world.FindEntity)));
            Assert.True(world.TryMobCast(boss, skill, v));
            world.Tick(.45);
            var hit = Assert.Single(peer!.Hits);
            Assert.Equal(50000, atSlow);
            Assert.Equal(.2, hit.DirectHpLoss);
            Assert.Equal(40000 - hit.Damage, v.CurrentHp, 6);
            dodge |= hit.IsDodged;
            landed |= hit.Damage > 0;
        }
        Assert.True(dodge && landed);
    }
}
