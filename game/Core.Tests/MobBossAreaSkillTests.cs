using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Hàm boss dạng vùng (z0X / z0C): z2A trừ 70% sinh lực kèm khống chế, zHp mưa lửa rơi trong ô vuông.</summary>
public sealed class MobBossAreaSkillTests
{
    private static MobSkillKitDef Kit(string unitId)
    {
        ContentDatabase.LoadFromDirectory(@"E:\VoLamKyTruyen\game\Content");
        return MobSkillCatalog.For(unitId)!;
    }

    private static string FirstUnitWith(string fn)
    {
        Kit("n050");
        var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(@"E:\VoLamKyTruyen\game\Content\mob-skills.json"));
        foreach (var kit in doc.RootElement.EnumerateArray())
            foreach (var slot in new[] { "instant", "line", "point", "attack" })
                if (kit.GetProperty(slot).ValueKind == System.Text.Json.JsonValueKind.Object
                    && kit.GetProperty(slot).GetProperty("sources").TryGetProperty("fn", out var f) && f.GetString()!.StartsWith("jass:" + fn + " "))
                    return kit.GetProperty("unitId").GetString()!;
        throw new InvalidOperationException(fn);
    }

    [Theory]
    [InlineData("n030 n07Q n0BZ", 16)]
    [InlineData("n0CA n0F3", 24)]
    public void BatQuaiSharesOneRollAndLaunchesEightRays(string ids, int coefficient)
    {
        foreach (string id in ids.Split(' '))
        {
            var skill = Kit(id).Point!;
            Assert.Null(skill.Vfx.Channel);
            Assert.Equal(4, skill.Effects.Count);
            Assert.All(skill.Effects, e => Assert.Equal(0.051 * coefficient, e.ScaleAt(1), 8));
            var (world, boss, targets) = CombatTestKit.Setup(skill);
            var target = targets[0];
            target.BaseStats.BoQuaNeTranhPct = 100;
            world.EntitySource = () => new[] { boss, target };
            var hits = new List<int>();
            world.OnStrike += r => hits.AddRange(r.Hits.Select(h => r.EffectIndex));
            Assert.True(world.TryCast(boss, skill, target, 4, 0, out var cast, out var error), error);
            Assert.Equal(Enumerable.Range(0, 8).Select(i => i * 45.0), cast!.Geometry!.Angles!);
            world.Tick(0.5);
            Assert.Equal(new[] { 0 }, hits);
            world.Tick(0.5);
            world.Tick(0.5);
            Assert.Equal(new[] { 0, 1 }, hits);
            world.Tick(1.0 / 32);
            Assert.Equal(8, hits.Count(i => i == 2));
            world.Tick(15.0 / 32);
            Assert.Equal(3, hits.Last());
            Assert.Equal(11, hits.Count);
        }
    }

    [Theory]
    [InlineData("n04D", 1, 16)]
    [InlineData("n08E", 3, 16)]
    [InlineData("n0BI", 7, 16)]
    [InlineData("n0DQ", 7, 20)]
    public void PoisonFanUsesIndependentDirectAndGroundTimers(string id, int lanes, int coef)
    {
        var skill = Kit(id).Line!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(lanes, eff.BranchAnglesDeg.Count);
        Assert.Equal(eff.BranchAnglesDeg, skill.Vfx.Steps.Single(x => x.Kind == "sweep").Angles);
        Assert.Equal(0.051 * coef / 5, eff.OnEnd.Single().OnHit.Single().ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var target = targets[0];
        // Put the victim inside all first sample discs, including the two 45-degree lanes.
        target.X = 1.25;
        target.BaseStats.BoQuaNeTranhPct = 100;
        world.EntitySource = () => new[] { boss, target };
        var hits = new List<HitEntry>();
        world.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.Damage > 0));
        Assert.True(world.TryMobCast(boss, skill, target));
        world.Tick(1.0 / 32);
        Assert.Equal(lanes, hits.Count);
        for (int i = 0; i < 6; i++) world.Tick(1);
        Assert.Equal(lanes * (1 + 3 + 3 * 3), hits.Count);
    }

    [Fact]
    public void PoisonFanMissStillLeavesGroundAtLastSample()
    {
        var skill = Kit("n04D").Line!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var target = targets[0];
        target.X = 20;
        world.EntitySource = () => new[] { boss, target };
        var hits = new List<HitEntry>();
        world.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.Damage > 0));
        Assert.True(world.TryMobCast(boss, skill, target));
        for (int i = 0; i < 26; i++) world.Tick(1.0 / 32);
        target.X = 15.68;
        world.Tick(1);
        Assert.Empty(hits);
        target.X = 20;
        for (int i = 0; i < 3; i++) world.Tick(1);
        Assert.Equal(3, hits.Count);
    }

    [Theory]
    [InlineData("n05U n087 n06V n0CB", 16)]
    [InlineData("n0E6", 20)]
    public void ManThienUsesHostWaveCountIncludingBonusWaves(string ids, int coefficient)
    {
        foreach (var id in ids.Split(' '))
        {
            var skill = Kit(id).Point!;
            var eff = Assert.Single(skill.Effects);
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.Equal(7, Assert.Single(eff.Procs).Chance(1));
            Assert.Equal("skills/manthiensound2.mp3", skill.Audio.CastSound);
            Assert.Empty(skill.Audio.ImpactSound);
            var counts = new HashSet<int>();
            for (int seed = 0; seed < 100 && counts.Count < 2; seed++)
            {
                var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
                var hits = new List<StrikeRecord>();
                world.OnStrike += hits.Add;
                Assert.True(world.TryMobCast(boss, skill, targets[0]));
                world.Tick(9.0 / 32);
                Assert.Empty(hits);
                world.Tick(1.0 / 32);
                Assert.Single(hits);
                world.Tick(5);
                counts.Add(hits.Count);
                foreach (var h in hits)
                {
                    var steps = skill.Vfx.Steps.Where(s => s.MatchesWave(h.EffectIndex, h.Wave)).ToList();
                    Assert.Equal(h.Wave % 5 == 0 ? 2 : 1, steps.Count);
                    Assert.Contains(steps, s => s.Model == "DMB_manthieneffect1.mdl");
                }
            }
            Assert.True(counts.SetEquals(new[] { 10, 15 }));
        }
    }

    [Theory]
    [InlineData("n04E n04S n0C6", 16)]
    [InlineData("n0DQ", 20)]
    [InlineData("n0EW", 24)]
    public void PoisonRainUsesHostLandingPointsAndFollowsVictimForTwoTicks(string ids, int coefficient)
    {
        foreach (string id in ids.Split(' '))
        {
            var skill = Kit(id).Point!;
            var eff = Assert.Single(skill.Effects);
            var drop = skill.Vfx.Steps.Single(s => s.Kind == "scatter");
            Assert.Equal(drop.At + drop.FallSeconds, eff.Delay, 8);
            Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            Assert.Equal(eff.ScaleAt(1) / 3, Assert.Single(eff.OnHit).ScaleAt(1), 8);
            var (world, boss, targets) = CombatTestKit.Setup(skill);
            var hero = targets[0];
            world.EntitySource = () => new[] { boss, hero };
            Assert.True(world.TryCast(boss, skill, hero, hero.X, 0, out var cast, out var error), error);
            var points = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(cast!)))!.Geometry!.Scatter!;
            Assert.Equal(18, points.Count);
            var strikes = new List<StrikeRecord>();
            world.OnStrike += strikes.Add;
            hero.X = points[0].X; hero.Z = points[0].Z;
            world.Tick(0.75);
            Assert.Empty(strikes);
            world.Tick(0.0125);
            Assert.Single(Assert.Single(strikes).Hits);
            hero.X = 100;
            for (int i = 0; i < 18; i++) world.Tick(0.2);
            Assert.Equal(3, strikes.Sum(r => r.Hits.Count));
            Assert.Equal(20, strikes.Count);
            foreach (var pt in points) Assert.Contains(strikes, r => r.X == pt.X && r.Z == pt.Z);
        }
    }

    [Theory]
    [InlineData(4, 5)]
    [InlineData(5, 5)]
    [InlineData(9, 7)]
    public void GrabStopsScanningAtFiveAndCapsCurrentDiscAtSeven(int crowd, int expected)
    {
        var skill = Kit("n03H").Line!;
        var (world, boss, _) = CombatTestKit.Setup(skill);
        var units = Enumerable.Range(0, crowd).Select(i => CombatTestKit.Dummy($"near{i}", 3, 0)).ToList();
        var far = CombatTestKit.Dummy("later", 6, 0);
        units.Add(far);
        world.EntitySource = () => units.Append(boss);
        var hits = new List<string>();
        world.OnStrike += r => hits.AddRange(r.Hits.Select(h => h.VictimId));
        Assert.True(world.TryMobCast(boss, skill, far));
        Assert.Empty(hits);
        for (int tick = 0; tick < 25; tick++) world.Tick(1.0 / 32);
        Assert.Equal(expected, hits.Count);
        Assert.Equal(crowd < 5, hits.Contains(far.Id));
        Assert.Equal(100.0 / 64, units[0].X, 6);
        Assert.Equal(crowd < 5 ? 100.0 / 64 : 6, far.X, 6);
    }

    [Fact]
    public void BichHaiRollsOncePerWaveAcrossDifferentTravelTicks()
    {
        var skill = Kit("n05U").Line!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal("BossCastLine.mdl", skill.Vfx.Steps[0].Model);
        Assert.Equal(10.0 / 32, skill.Vfx.Steps.Single(x => x.Kind == "sweep").At);
        Assert.Equal(500.0 / 64, e.LineWidth);
        Assert.Equal("cast", e.KnockbackDirection);
        var proc = Assert.Single(e.Procs);
        Assert.Equal(7, proc.Chance(1));
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var first = new Dictionary<int, double>();
        world.OnStrike += r => first.TryAdd(r.Wave, world.Time);
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 85; i++) world.Tick(1.0 / 32);
        Assert.Equal(new[] { 11.0 / 32, 21.0 / 32, 31.0 / 32 }, first.Values);
    }

    [Fact]
    public void MissileProcIsNotRolledAgainForLaterVictims()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line,
            LineWidth = 2, Length = 15, TravelSpeed = 10, SampleMissileDisc = true, ProcPerWave = true,
            Procs = new List<ProcDef> { new() { ChanceBase = 80, NoKhiGain = 1 } } };
        var skill = CombatTestKit.Skill("wave", e);
        var (world, caster, targets) = CombatTestKit.Setup(skill);
        var hits = new List<string>();
        world.OnStrike += r => hits.AddRange(r.Hits.Select(h => h.VictimId));
        Assert.True(world.TryCast(caster, skill, targets[0], 4, 0, out _, out _));
        for (int i = 0; i < 50; i++) world.Tick(1.0 / 32);
        Assert.Contains("front", hits);
        Assert.Contains("front_far", hits);
        Assert.Equal(1, caster.NoKhi);
    }

    [Theory]
    [InlineData("n043", 24, 0.15, 12.5)]
    [InlineData("n0DP", 36, 0.15, 12.5)]
    [InlineData("n0BJ", 20, 0.2, 7.8125)]
    [InlineData("n085", 6, 1, 0)]
    [InlineData("n0C5", 20, 0.3, 0)]
    public void TimedPulseUsesCurrentBossPositionEvenWhenEmpty(string id, int count, double interval, double half)
    {
        var skill = Kit(id).Instant!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        Assert.Empty(strikes);
        for (int i = 1; i <= count; i++)
        {
            boss.X = 100 * i;
            world.Tick(interval);
            Assert.Equal(i, strikes.Count);
            Assert.InRange(strikes[^1].X, boss.X - half, boss.X + half);
            Assert.InRange(strikes[^1].Z, -half, half);
        }
        if (half > 0) Assert.Contains(strikes, r => Math.Abs(r.Z) > 0);
    }

    [Theory]
    [InlineData("n0BG", 30, 0.15)]
    [InlineData("n0BP", 33, 0.12)]
    public void VisualBlizzardDoesNotMoveDamageArea(string id, int waves, double interval)
    {
        var skill = Kit(id).Point!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        var visual = skill.Vfx.Steps.Single(s => s.Kind == "scatter");
        Assert.True(visual.Square);
        Assert.Equal(220.0 / 64, visual.Radius);
        Assert.Equal(160.0 / 64, skill.Effects[0].Radius);
        CombatTestKit.Run(world, boss, targets, waves * interval + 0.1);
        Assert.Equal(waves, strikes.Count);
        Assert.All(strikes, r => Assert.Equal((targets[0].X, targets[0].Z), (r.X, r.Z)));
    }

    [Theory]
    [InlineData("n05W", 30, 30, 200, DamageKind.Internal, ControlStatus.Wounded, 4)]
    [InlineData("n085", 30, 30, 150, DamageKind.Internal, ControlStatus.Slow, 2)]
    [InlineData("n04P", 150, 10, 200, DamageKind.Internal, ControlStatus.Slow, 3)]
    [InlineData("n02Z", 40, 20, 150, DamageKind.Physical, ControlStatus.Slow, 3)]
    [InlineData("n0FE", 53, 30, 300, DamageKind.Physical, ControlStatus.Slow, 5)]
    public void PiercingDiscSamplesMovingVictimsAndLastTick(string id, int ticks, int step, int radius,
        DamageKind kind, ControlStatus control, double seconds)
    {
        var skill = Kit(id).Line!;
        var e = Assert.Single(skill.Effects);
        var sweep = skill.Vfx.Steps.Single(v => v.Kind == "sweep");
        Assert.Equal((ticks * step / 64.0, step / 2.0), (sweep.Distance, sweep.Speed));
        Assert.Equal(kind, e.DamageKind);
        Assert.Equal(radius / 32.0, e.LineWidth);
        Assert.Contains(e.HitBuffs, b => b.Control == control && b.Duration == seconds);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var moving = targets[0]; var edge = targets[1];
        moving.X = step / 64.0; moving.Z = 0;
        edge.X = (ticks * step + radius) / 64.0; edge.Z = 0;
        var hits = new List<string>();
        world.OnStrike += r => hits.AddRange(r.Hits.Select(h => h.VictimId));
        Assert.True(world.TryMobCast(boss, skill, moving));
        moving.Z = 20;
        for (int i = 1; i < ticks; i++)
        {
            if (i == 3) moving.Z = 0;
            world.Tick(1.0 / 32);
            if (i < 3) Assert.DoesNotContain(moving.Id, hits);
        }
        Assert.DoesNotContain(edge.Id, hits);
        world.Tick(1.0 / 32);
        Assert.Single(hits, h => h == edge.Id);
        Assert.Single(hits, h => h == moving.Id);
    }

    [Theory]
    [InlineData("n04G", 8, 150, 0.2, 200, 1)]
    [InlineData("n08C", 8, 150, 0.3, 250, 3)]
    [InlineData("n0AY", 9, 100, 0.15, 100, 1)]
    public void LineExplosionsAdvanceBeforeEachPulse(string id, int waves, double step, double interval, double radius, int lanes)
    {
        var skill = Kit(id).Line!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var target = targets[0];
        target.X = 4; target.Z = 0;
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, target));
        boss.X = -20;
        CombatTestKit.Run(world, boss, targets, interval * waves + 0.1);
        Assert.Equal(lanes * waves, strikes.Count);
        Assert.Equal(lanes, skill.Vfx.Steps.Count(x => x.Kind == "advance"));
        foreach (var r in strikes)
        {
            var angle = new[] { 0, 30, -30 }[r.EffectIndex] * Math.PI / 180;
            double d = step * (r.Wave + 1) / 64;
            Assert.Equal(d * Math.Cos(angle), r.X, 6);
            Assert.Equal(-d * Math.Sin(angle), r.Z, 6);
            var e = skill.Effects[r.EffectIndex];
            Assert.Equal(radius / 64, e.Radius);
            Assert.Equal(interval, e.Delay);
            var v = skill.Vfx.Steps.Single(x => x.Kind == "advance" && x.EffectIndex == r.EffectIndex);
            Assert.Equal((waves, interval, interval), (v.Repeat, v.At, v.Every));
        }
        Assert.True(strikes.Count(r => r.Hits.Any(h => h.VictimId == target.Id)) >= 2);
    }

    [Theory]
    [InlineData("n088", 8)]
    [InlineData("n0DO", 0)]
    public void ZluLandsAtOriginalPointOrCasterAfterOneSecond(string id, double x)
    {
        var kit = Kit(id);
        var skill = id == "n088" ? kit.Point! : kit.Line!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        targets[0].X = 8; targets[0].Z = 0;
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        targets[0].X = 30;
        CombatTestKit.Run(world, boss, targets, 0.9);
        Assert.Empty(strikes);
        CombatTestKit.Run(world, boss, targets, 0.2);
        Assert.Equal(x, Assert.Single(strikes).X, 6);
        Assert.Equal(x, boss.X, 6);
        Assert.Equal(300.0 / 64, skill.Effects[0].DashJumpHeight);
        Assert.Equal(350.0 / 64, skill.Effects[1].Radius);
    }

    [Theory]
    [InlineData("n033", 16, 5, 1, DamageKind.Physical)]
    [InlineData("n0CB", 32, 5, 1, DamageKind.Physical)]
    [InlineData("n0BG", 16, 10, 0.5, DamageKind.Internal)]
    [InlineData("n0FD", 30, 10, 0.5, DamageKind.Internal)]
    [InlineData("n084", 16, 3, 1, DamageKind.Physical)]
    public void BossTimerFollowsOriginalVictim(string id, int coef, int waves, double interval, DamageKind kind)
    {
        var kit = Kit(id);
        var skill = id == "n084" ? kit.Point! : kit.Instant!;
        var root = Assert.Single(skill.Effects);
        var child = Assert.Single(root.OnHit);
        Assert.Equal(kind, child.DamageKind);
        Assert.Equal(0.051 * coef, child.StatScale, 9);
        Assert.True(child.ScaleOnBaseAttack);
        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", X = 4, IsPlayer = true, CurrentHp = 100000, BaseStats = new CombatStats { MaxHp = 100000 } };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero } };
        var hits = new List<double>();
        world.OnStrike += r => { if (r.Hits.Count > 0) hits.Add(world.Time); };
        Assert.True(world.TryMobCast(boss, skill, hero));
        hero.X = 50;
        CombatTestKit.Run(world, boss, new[] { hero }, interval * waves + 0.2);
        Assert.Equal(waves + 1, hits.Count);
        for (int k = 0; k <= waves; k++) Assert.InRange(hits[k], k * interval - 1e-6, k * interval + 0.051);
    }

    [Theory]
    [InlineData("n06L", 5000, 1000)]
    [InlineData("n08A", 10000, 300)]
    public void BossResourceLossPrecedesDamage(string id, double hp, double mp)
    {
        var kit = Kit(id);
        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", X = 4, IsPlayer = true, CurrentHp = 10000, CurrentMp = 1000, BaseStats = new CombatStats { MaxHp = 10000, MaxMp = 1000 } };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero } };
        double damage = 0;
        world.Sink.OnDamaged += (_, _, amount, _) => damage += amount;
        Assert.True(world.TryMobCast(boss, id == "n06L" ? kit.Instant! : kit.Point!, hero));
        Assert.True(damage > 0);
        Assert.Equal(hp - damage, hero.CurrentHp, 6);
        Assert.Equal(mp, hero.CurrentMp, 6);
    }

    [Fact]
    public void Z2aTakesSeventyPercentHpAndAppliesThreeControls()
    {
        var kit = Kit(FirstUnitWith("z2A"));
        var e = kit.Instant!.Effects[0];
        Assert.Equal((SkillShape.SelfCircle, 600.0 / 64, 0.0, 0.7), (e.Shape, e.Radius, e.StatScale, e.TargetHpLossPct));
        Assert.Equal(new[] { ControlStatus.Seal, ControlStatus.Slow, ControlStatus.Wounded }, e.HitBuffs.Select(b => b.Control));
        Assert.Equal(new[] { 3.0, 5, 5 }, e.HitBuffs.Select(b => b.Duration));

        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 1, BaseStats = new CombatStats { MaxHp = 1, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", IsPlayer = true, X = 5, CurrentHp = 1000, BaseStats = new CombatStats { MaxHp = 1000 } };
        var far = new CombatEntity { Id = "far", IsPlayer = true, X = 10, CurrentHp = 1000, BaseStats = new CombatStats { MaxHp = 1000 } };
        var all = new List<CombatEntity> { boss, hero, far };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => all };
        Assert.True(world.TryMobCast(boss, kit.Instant, hero));
        Assert.Equal(300, hero.CurrentHp, 6);
        Assert.Equal(1000, far.CurrentHp, 6);
        Assert.True(hero.Buffs.IsWounded);
    }

    [Fact]
    public void ZhpRainsTwentyFiveStrikesInsideSquare()
    {
        var kit = Kit(FirstUnitWith("zHp"));
        var e = kit.Point!.Effects[0];
        Assert.Equal((25, 0.15, 0.65, 200.0 / 64, 150.0 / 64), (e.Waves, e.WaveInterval, e.Delay, e.ScatterSquareHalf, e.Radius));
        Assert.Equal(50, e.HitBuffs.Single().ControlRatePct);

        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 1, BaseStats = new CombatStats { MaxHp = 1, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", IsPlayer = true, X = 10, Z = 3, CurrentHp = 1e9, BaseStats = new CombatStats { MaxHp = 1e9 } };
        var all = new List<CombatEntity> { boss, hero };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(5)) { EntitySource = () => all };
        CastEventDto? cast = null;
        world.OnCast += r => cast = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(r)));
        var centres = new List<(double x, double z)>();
        world.OnStrike += r => centres.Add((r.X, r.Z));
        Assert.True(world.TryMobCast(boss, kit.Point, hero));
        CombatTestKit.Run(world, boss, new[] { hero }, 5);
        Assert.Equal(25, centres.Count);
        Assert.Equal(centres.Select(c => new ScatterPoint(c.x, c.z)), cast!.Geometry!.Scatter!);
        Assert.All(centres, c => Assert.True(Math.Abs(c.x - 10) <= 3.125 + 1e-9 && Math.Abs(c.z - 3) <= 3.125 + 1e-9));
        Assert.Contains(centres, c => double.Hypot(c.x - 10, c.z - 3) > 3.125);
    }

    [Fact]
    public void ZmqStunsEveryoneAroundBossForThreeSeconds()
    {
        var kit = Kit("n0ES");
        var e = kit.Instant!.Effects[0];
        Assert.Equal((SkillShape.SelfCircle, 800.0 / 64, 0.051 * 60), (e.Shape, e.Radius, e.StatScale));
        var stun = e.HitBuffs.Single();
        Assert.Equal((100.0, ControlStatus.Stun, 3.0), (stun.ControlRatePct, stun.Control, stun.Duration));
    }
}
