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
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        return MobSkillCatalog.For(unitId)!;
    }

    [Theory]
    [InlineData("n06W", 16)]
    [InlineData("n0DR", 20)]
    public void FirestoneTracksOnlySurvivingVictimsAfterImpact(string id, int coefficient)
    {
        var skill = Kit(id).Point!;
        var area = Assert.Single(skill.Effects);
        var tick = Assert.Single(area.OnHit);
        Assert.Equal(250.0 / 64, area.Radius);
        Assert.Equal(0.051 * coefficient, area.ScaleAt(1), 8);
        Assert.Equal(area.ScaleAt(1), tick.ScaleAt(1));
        Assert.Equal(DamageKind.Physical, tick.DamageKind);
        Assert.Contains(area.HitBuffs, b => b.Control == ControlStatus.Stun && b.Duration == 5);
        Assert.Contains(area.HitBuffs, b => b.Control == ControlStatus.Wounded && b.Duration == 2);
        Assert.Contains(skill.Vfx.Steps, s => s.Model == "EFF_firestone2.mdx" && s.Anchor == "target");
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        var second = CombatTestKit.Dummy("second", victim.X + 249.0 / 64, 0);
        var outside = CombatTestKit.Dummy("outside", victim.X + 251.0 / 64, 0);
        world.EntitySource = () => new[] { boss, victim, second, outside };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(1.25);
        Assert.Empty(strikes);
        world.Tick(0.25);
        var hits = Assert.Single(strikes).Hits;
        Assert.Equal(2, hits.Count);
        Assert.Contains(hits, h => h.VictimId == second.Id);
        Assert.Contains(hits, h => h.VictimId == victim.Id);
        second.CurrentHp = 0;
        victim.X += 10;
        for (int i = 1; i <= 5; i++)
        {
            world.Tick(0.25);
            Assert.Equal(i, strikes.Count);
            world.Tick(0.25);
            Assert.Equal(i + 1, strikes.Count);
            Assert.Equal(victim.Id, Assert.Single(strikes.Last().Hits).VictimId);
        }
        world.Tick(1);
        Assert.Equal(6, strikes.Count);
    }

    private static string FirstUnitWith(string fn)
    {
        Kit("n050");
        var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(Path.Combine(TestPaths.ContentDir, "mob-skills.json")));
        foreach (var kit in doc.RootElement.EnumerateArray())
            foreach (var slot in new[] { "instant", "line", "point", "attack" })
                if (kit.GetProperty(slot).ValueKind == System.Text.Json.JsonValueKind.Object
                    && kit.GetProperty(slot).GetProperty("sources").TryGetProperty("fn", out var f) && f.GetString()!.StartsWith("jass:" + fn + " "))
                    return kit.GetProperty("unitId").GetString()!;
        throw new InvalidOperationException(fn);
    }

    [Theory]
    [InlineData("n04A", 16)]
    [InlineData("n0B7", 16)]
    public void FivePulseDoomDeathAreaUsesRootAndDoomRing(string id, int coefficient)
    {
        var skill = Kit(id).Point!;
        var area = Assert.Single(skill.Effects);
        Assert.Equal(600.0 / 64, area.Radius);
        Assert.Equal(5, area.Waves);
        Assert.Equal(1, area.Delay);
        Assert.Equal(1, area.WaveInterval);
        Assert.Equal(0.051 * coefficient, area.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Internal, area.DamageKind);
        Assert.Empty(area.HitBuffs);
        var root = Assert.Single(area.PreDamageDebuffs);
        Assert.Equal(ControlStatus.Root, root.Control);
        Assert.Equal(100, root.ControlRatePct);
        Assert.Equal(0.5, root.Duration);
        Assert.Empty(root.Modifiers);
        Assert.Contains(skill.Vfx.Steps, s => s.Model == "DoomDeath.mdl" && s.Kind == "ring" && s.Anchor == "target"
            && s.Count == 19 && s.Radius == 300d / 64 && s.StartDeg == 0 && s.StepDeg == 20
            && s.At == 1 && s.Repeat == 5 && s.Every == 1);

        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        const double center = 6;
        victim.X = center;
        var outside = CombatTestKit.Dummy("outside", center + 600d / 64 + .001, 0);
        world.EntitySource = () => new[] { boss, victim, outside };
        var strikes = new List<StrikeRecord>();
        var hpAtRoot = new List<double>();
        world.OnStrike += strikes.Add;
        world.OnBuff += b =>
        {
            if (b.BuffId != root.Id) return;
            Assert.Equal(victim.Id, b.EntityId);
            hpAtRoot.Add(victim.CurrentHp);
        };
        Assert.True(world.TryMobCast(boss, skill, victim));
        victim.X += 600d / 64;
        boss.X = -30;
        for (int pulse = 1; pulse <= 5; pulse++)
        {
            double hp = victim.CurrentHp;
            world.Tick(.999);
            Assert.Equal(pulse - 1, strikes.Count);
            world.Tick(.001);
            Assert.Equal(pulse, strikes.Count);
            Assert.Equal(pulse, hpAtRoot.Count);
            Assert.Equal(hp, hpAtRoot[^1]);
            Assert.True(victim.CurrentHp < hp);
            Assert.Equal(center, strikes[^1].X);
            Assert.Equal(victim.Id, Assert.Single(strikes[^1].Hits).VictimId);
            Assert.False(victim.Buffs.CanMove);
            Assert.True(victim.Buffs.CanAttack && victim.Buffs.CanCast);
            victim.Tick(.499);
            Assert.False(victim.Buffs.CanMove);
            victim.Tick(.002);
            Assert.True(victim.Buffs.CanMove);
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Theory]
    [InlineData("n02M", 16)]
    [InlineData("n04G", 16)]
    public void DuLongSuyViUsesPhysicalArmorBonusAndKnockback(string id, int coefficient)
    {
        var skill = Kit(id).Point!;
        var area = Assert.Single(skill.Effects);
        Assert.Equal(450.0 / 64, area.Radius);
        Assert.Equal(DamageKind.Physical, area.DamageKind);
        Assert.Equal(3, area.ArmorBonusDamageCap);
        Assert.Equal(0, area.ArmorCompensationCap);
        Assert.Equal("cast", area.KnockbackDirection);
        Assert.Empty(area.HitBuffs);
        var proc = Assert.Single(area.Procs);
        Assert.Equal(7, proc.ChanceBase);
        Assert.Equal(80, proc.ChanceCap);
        Assert.Equal(1.7, proc.DamageMultiplier);
        Assert.Equal(ControlStatus.Stun, proc.TargetBuff!.Control);
        Assert.Equal(100, proc.TargetBuff.ControlRatePct);
        Assert.Equal(2, proc.TargetBuff.Duration);
        Assert.Equal(300.0 / 64, area.KnockbackDistance);
        Assert.Equal(0.5, area.KnockbackSeconds);
        Assert.Equal(0.051 * coefficient, area.ScaleAt(1), 8);
        Assert.Contains(skill.Vfx.Steps, s => s.Model == "CBB_slam.mdl" && s.Anchor == "target");

        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 2;
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(0);
        var hit = Assert.Single(Assert.Single(strikes).Hits);
        Assert.Equal(victim.Id, hit.VictimId);
        world.Tick(0.5);
        Assert.True(victim.X > 2);
    }

    [Theory]
    [InlineData("n02M")]
    [InlineData("n04G")]
    public void DuLongSharesOneProcAndCapsPhysicalArmorBonusPerTarget(string id)
    {
        var skill = Kit(id).Point!;
        bool withProc = false, withoutProc = false;
        for (int seed = 1; seed <= 128 && !(withProc && withoutProc); seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            var victims = targets.Take(3).ToArray();
            foreach (var v in victims) { v.X = 4; v.Z = 0; }
            victims[1].BaseStats.NgoaiPhong = 50;
            victims[2].BaseStats.NgoaiPhong = 300;
            world.EntitySource = () => victims.Append(boss);
            var hits = new List<HitEntry>();
            world.OnStrike += r => hits.AddRange(r.Hits);
            Assert.True(world.TryMobCast(boss, skill, victims[0]));
            Assert.Equal(3, hits.Count);
            bool proc = victims[0].Buffs.GetActiveControl().HasFlag(ControlStatus.Stun);
            Assert.All(victims, v => Assert.Equal(proc, v.Buffs.GetActiveControl().HasFlag(ControlStatus.Stun)));
            double NonCritical(int index)
            {
                var hit = hits.Single(h => h.VictimId == victims[index].Id);
                return hit.Damage / (hit.IsCrit ? 1.5 : 1);
            }
            double damage = NonCritical(0);
            Assert.Equal(832.32 * (proc ? 1.7 : 1), damage, 6);
            Assert.Equal(damage * (1 + 4d / 3) / 1.5, NonCritical(1), 6);
            Assert.Equal(damage * 3 / 4, NonCritical(2), 6);
            if (proc) withProc = true; else withoutProc = true;
        }
        Assert.True(withProc && withoutProc);
    }

    [Theory]
    [InlineData("n02M")]
    [InlineData("n04G")]
    public void DuLongKnockdownRollsAfterPushAndUsesWholeTimerTicks(string id)
    {
        var skill = Kit(id).Point!;
        var bonus = Assert.Single(skill.Effects).CaoCap!;
        Assert.Equal(20, bonus.TargetKnockdownChanceBase);
        Assert.Equal(5, bonus.TargetKnockdownChancePerRl);
        Assert.Equal(3, bonus.TargetKnockdownSeconds);
        bool applied = false, resisted = false;
        for (int seed = 1; seed <= 64 && !(applied && resisted); seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            boss.MatTichCaoCapLevel = 1;
            var victim = targets[0];
            victim.BaseStats.ControlDurationReducePct = .3;
            world.EntitySource = () => new[] { boss, victim };
            var buffs = new List<BuffRecord>();
            world.OnBuff += buffs.Add;
            Assert.True(world.TryMobCast(boss, skill, victim));
            int push = buffs.FindIndex(b => b.BuffId == "knockback_skill");
            int down = buffs.FindIndex(b => b.BuffId.StartsWith("kd_cc_"));
            Assert.True(push >= 0);
            if (down < 0) { resisted = true; continue; }
            applied = true;
            Assert.True(down > push);
            Assert.Equal(73d / 32, buffs[down].Duration);
            Assert.Equal("Clip:death*1.5", victim.AnimState);
            Assert.False(victim.Buffs.CanCast);
            victim.Tick(73d / 32);
            Assert.Equal("Stand", victim.AnimState);
            Assert.True(victim.Buffs.CanCast);
        }
        Assert.True(applied && resisted);
    }

    [Fact]
    public void DuLongDoesNotExtendAnExistingKnockdown()
    {
        var skill = Kit("n02M").Point!;
        var (world, boss, targets) = CombatTestKit.Setup(skill, seed: 1);
        boss.MatTichCaoCapLevel = 4;
        var victim = targets[0];
        world.EntitySource = () => new[] { boss, victim };
        Assert.True(world.TryMobCast(boss, skill, victim));
        Assert.True(victim.Buffs.GetActiveControl().HasFlag(ControlStatus.Knockdown));
        victim.Tick(1);
        var seq = victim.ActionSeq;
        boss.SkillCooldowns.Clear();
        Assert.True(world.TryMobCast(boss, skill, victim));
        Assert.Equal(seq, victim.ActionSeq);
        Assert.Equal(2, Assert.Single(victim.Buffs.ActiveBuffs,
            b => b.Def.Control == ControlStatus.Knockdown).Remaining);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 100)]
    public void DuLongNoKnockdownWithoutTierOrAgainstImmunity(int tier, int immunity)
    {
        var skill = Kit("n02M").Point!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        boss.MatTichCaoCapLevel = tier;
        targets[0].BaseStats.ControlImmunePct = immunity;
        world.EntitySource = () => new[] { boss, targets[0] };
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        Assert.False(targets[0].Buffs.GetActiveControl().HasFlag(ControlStatus.Knockdown));
    }

    [Fact]
    public void ZhiLaunchesEightFacingRelativeMissilesWithSealAndHpLoss()
    {
        var skill = Kit("n06U").Instant!;
        var area = Assert.Single(skill.Effects);
        Assert.Equal(new double[] { 0, 45, 90, 135, 180, 225, 270, 315 }, area.BranchAnglesDeg);
        Assert.Equal(1000.0 / 64, area.Length);
        Assert.Equal(25.0 / 0.03125 / 64, area.TravelSpeed);
        Assert.Equal(2 * 120.0 / 64, area.LineWidth);
        Assert.Equal(0.1, area.TargetHpLossPct);
        Assert.Equal(ControlStatus.Seal, Assert.Single(area.HitBuffs).Control);
        Assert.Equal(1, area.HitBuffs[0].Duration);
        Assert.Contains(skill.Vfx.Steps, s => s.Model == "EFF_pttx446.mdl" && s.Angles.Count == 8);

        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 120.0 / 64;
        victim.Z = 0;
        double hp = victim.CurrentHp;
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(1.0 / 32);
        Assert.NotEmpty(strikes);
        Assert.Contains(strikes.SelectMany(s => s.Hits), h => h.VictimId == victim.Id);
        Assert.True(victim.CurrentHp < hp);
        Assert.Contains(victim.Buffs.ActiveBuffs, b => b.Def.Control == ControlStatus.Seal);
    }

    [Theory]
    [InlineData("n04T", 16)]
    [InlineData("n080", 16)]
    [InlineData("n0ES", 20)]
    public void SevenLaneWoundSamplesEveryStep(string id, int coefficient)
    {
        var skill = Kit(id).Line!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
        Assert.Equal(new double[] { 0, -10, -20, 10, 20, 30, -30 }, eff.BranchAnglesDeg);
        Assert.Equal(eff.BranchAnglesDeg, skill.Vfx.Steps.Single(s => s.Kind == "sweep").Angles);
        Assert.Equal(5, Assert.Single(eff.HitBuffs).Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 14; victim.Z = 0;
        world.EntitySource = () => new[] { boss, victim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        Assert.Empty(strikes);
        world.Tick(1.0 / 32);
        Assert.Equal(7, strikes.Count);
        Assert.Contains(strikes, s => Math.Abs(s.X - 80.0 / 64) < 1e-6 && Math.Abs(s.Z) < 1e-6);
        world.Tick(1);
        Assert.Equal(7 * 33, strikes.Count);
        Assert.Equal(1040.0 / 64, strikes.Max(s => s.X), 6);
        // 800, 830, ..., 980 wc3 fall within 100 wc3 of x=896 on the centre lane.
        Assert.Equal(7, strikes.SelectMany(s => s.Hits).Count(h => h.VictimId == victim.Id));
    }

    [Theory]
    [InlineData("n05V", false)]
    [InlineData("n05V", true)]
    [InlineData("n0CA", true)]
    [InlineData("n0ET", true)]
    public void BossThaiAtTamThanhHitsOncePerSword(string id, bool radial)
    {
        var kit = Kit(id);
        var skill = (radial ? kit.Instant : kit.Line)!;
        var eff = Assert.Single(skill.Effects);
        var angles = radial ? Enumerable.Range(0, 12).Select(i => i * 30.0).ToArray() : new double[] { -15, 0, 15 };
        Assert.Equal(angles, eff.BranchAnglesDeg);
        Assert.Equal(angles, skill.Vfx.Steps.Single(s => s.Kind == "sweep").Angles);
        Assert.Empty(eff.Procs);
        Assert.Equal(100, eff.KnockbackChancePct);
        Assert.Equal(0.051 * 16, eff.ScaleAt(1), 8);
        Assert.Equal(20.0 / 64 * 32, eff.TravelSpeed, 8); // 20wc3 mỗi nhịp 1/32 giây
        Assert.Equal(70.0 / 64, eff.MissileStartOffset, 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var far = targets[0]; far.X = 12; far.Z = 0;
        var near = targets[1]; near.X = 3; near.Z = 0;
        world.EntitySource = () => new[] { boss, far, near };
        var hitIds = new List<string>();
        world.OnStrike += r => hitIds.AddRange(r.Hits.Select(h => h.VictimId));
        Assert.True(world.TryMobCast(boss, skill, far));
        for (int i = 0; i < 32; i++) world.Tick(1.0 / 32);
        Assert.Single(hitIds, x => x == far.Id);
        Assert.Equal(3, hitIds.Count(x => x == near.Id));
    }

    [Theory]
    [InlineData("n07O n08A n0BF", 16)]
    [InlineData("n0EZ", 30)]
    public void ThreeBladeWaveBossHasEightTimedStepsPerLane(string ids, int coefficient)
    {
        foreach (string id in ids.Split(' '))
        {
            var skill = Kit(id).Line!;
            Assert.Equal(new[] { -25.0, 0, 25 }, skill.Effects.Select(e => e.WaveAngleDeg).Order());
            Assert.All(skill.Effects, eff =>
            {
                Assert.Equal((SkillShape.TargetCircle, 8), (eff.Shape, eff.Waves));
                Assert.Equal(.2, eff.WaveInterval, 8);
                Assert.Equal(150.0 / 64, eff.WaveAdvance, 8);
                Assert.Equal(150.0 / 64, eff.Radius, 8);
                Assert.Equal(0.051 * coefficient, eff.ScaleAt(1), 8);
            });
            var (world, boss, targets) = CombatTestKit.Setup(skill);
            targets[0].BaseStats.BoQuaNeTranhPct = 100;
            var strikes = new List<StrikeRecord>(); world.OnStrike += strikes.Add;
            Assert.True(world.TryMobCast(boss, skill, targets[0]));
            world.Tick(2);
            Assert.Equal(24, strikes.Count);
            Assert.Equal(0, strikes.Select(x => x.Wave).Distinct().Min());
            Assert.Equal(7, strikes.Select(x => x.Wave).Distinct().Max());
        }
    }

    [Fact]
    public void FallingLightningHasTwentyFourIndependentDrops()
    {
        var skill = Kit("n086").Instant!;
        var eff = Assert.Single(skill.Effects);
        Assert.Equal(24, eff.Waves);
        Assert.Equal(.1, eff.WaveInterval, 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        targets[0].BaseStats.BoQuaNeTranhPct = 100;
        var strikes = new List<StrikeRecord>(); world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(3);
        // Đạn bay có thể báo thêm nhịp khi trúng dọc đường, nên đếm số viên khác nhau
        Assert.Equal(24, strikes.Select(x => x.Wave).Distinct().Count());
        Assert.All(strikes, x => Assert.Equal(0, x.EffectIndex));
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
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero }, Sink = { Difficulty = CombatTestKit.Unscaled } };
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
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero }, Sink = { Difficulty = CombatTestKit.Unscaled } };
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
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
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
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(5)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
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

    [Fact]
    public void ZgiKeepsFixedPointAndRunsThirtyPointFifteenSecondPulses()
    {
        var skill = Kit("n0BG").Point!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(SkillShape.TargetCircle, effect.Shape);
        Assert.Equal(160.0 / 64, effect.Radius, 8);
        Assert.Equal(30, effect.Waves);
        Assert.Equal(.15, effect.WaveInterval, 8);
        Assert.Equal(.15, effect.Delay, 8);
        var stun = Assert.Single(effect.HitBuffs);
        Assert.Equal((50.0, ControlStatus.Stun, 1.0), (stun.ControlRatePct, stun.Control, stun.Duration));

        var (world, boss, targets) = CombatTestKit.Setup(skill, seed: 2);
        var target = targets[0];
        target.BaseStats.BoQuaNeTranhPct = 100;
        world.EntitySource = () => new[] { boss, target };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, target));
        world.Tick(.15);
        Assert.Single(strikes);
        world.Tick(30 * .15);
        Assert.Equal(30, strikes.Count);
        Assert.All(strikes, x => Assert.Equal(target.Id, Assert.Single(x.Hits).VictimId));
    }

    [Fact]
    public void ZgIStartsAheadOfCasterAndUsesSealOnFirstContact()
    {
        var skill = Kit("n073").Line!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal((80 + 100 * 10) / 64.0, effect.Length, 8); // xuất phát 80wc3 rồi bay 100 nhịp × 10wc3
        Assert.Equal(5.0, effect.TravelSpeed, 8);
        Assert.Equal(320.0 / 64, effect.LineWidth, 8);
        Assert.Equal(80.0 / 64, effect.MissileStartOffset, 8);
        Assert.False(effect.StopOnFirstHit);
        Assert.Contains("zIyrm", skill.Description);
        Assert.Contains("EFF_gioloc2.mdl", skill.Vfx.Steps.Select(x => x.Model));
    }

    [Fact]
    public void Z2eSchedulesTenThreeLaneBranchWaves()
    {
        var skill = Kit("n08D").Line!;
        var effect = Assert.Single(skill.Effects);
        Assert.Empty(effect.BranchAnglesDeg);
        Assert.False(effect.BranchWaves);
        Assert.Equal(10, effect.Waves);
        Assert.Equal(.3, effect.WaveInterval, 8);
        Assert.Equal(150.0 / 64, effect.WaveAdvance, 8);
        Assert.Equal(SkillShape.TargetCircle, effect.Shape); // nổ tại từng bước, không phải đạn bay
        Assert.Equal(200.0 / 64, effect.Radius, 8);
        var seal = Assert.Single(effect.HitBuffs);
        Assert.Equal((ControlStatus.Seal, 100.0, 2.0), (seal.Control, seal.ControlRatePct, seal.Duration));
        var dot = Assert.Single(effect.OnHit);
        Assert.Equal((3, 1.0, 1.0), (dot.Waves, dot.WaveInterval, dot.Delay));

        var (world, boss, targets) = CombatTestKit.Setup(skill);
        targets[0].BaseStats.BoQuaNeTranhPct = 100;
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(3.1);
        Assert.True(strikes.Count >= 10);
        Assert.All(Enumerable.Range(0, 10), wave => Assert.Contains(strikes, x => x.Wave == wave));
    }

    [Theory]
    [InlineData("n032", 16, 200.0 / 64)]
    [InlineData("n0CC", 32, 200.0 / 64)]
    [InlineData("n0EY", 99, 200.0 / 64)]
    public void Zd3UsesLuchHopGeometryAndBossCoefficient(string id, int coefficient, double radius)
    {
        var skill = Kit(id).All().Single(x => x.Sources.TryGetValue("fn", out var fn) && fn.StartsWith("jass:zd3 "));
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(coefficient * .051, effect.ScaleAt(1), 8);
        Assert.Equal(SkillShape.TargetCircle, effect.Shape);
        Assert.Equal(radius, effect.Radius, 8);
        Assert.Contains("100wc3", skill.Description);
        Assert.Contains("zzQ", skill.Description);
    }

    [Fact]
    public void ZnTUsesDelayedBonLoiAreaWithFacingKnockback()
    {
        var skill = Kit("n043").Point!;
        Assert.StartsWith("jass:znT ", skill.Sources["fn"]);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(150.0 / 64, effect.Radius, 8);
        Assert.Equal(4.0 / 32, effect.Delay, 8);
        Assert.Equal(4.6875, effect.KnockbackDistance, 8);
        Assert.Equal(.5, effect.KnockbackSeconds, 8);
        Assert.Equal("cast", effect.KnockbackDirection);
    }

    [Theory]
    [InlineData("n033", 16)]
    [InlineData("n06H", 16)]
    [InlineData("n0C7", 24)]
    public void ZcqUsesDelayedDaiLucKimCangArea(string id, int coefficient)
    {
        var skill = Kit(id).Point!;
        var hero = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["thieu_lam_tt_12"];
        Assert.Equal(10.0 / 32, hero.Effects[0].Delay);
        foreach (var variant in new[] { hero, skill })
            Assert.Contains(variant.Vfx.Steps, s => s.Kind == "hit" && s.Model == "TLTT_targeteffect1.mdl" && s.Anchor == "chest");
        Assert.Equal(0.051 * coefficient, skill.Effects.Single().ScaleAt(1), 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        var edge = CombatTestKit.Dummy("edge", victim.X + 299d / 64, 0);
        var outside = CombatTestKit.Dummy("outside", victim.X + 301d / 64, 0);
        world.EntitySource = () => new[] { boss, victim, edge, outside };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(9d / 32);
        Assert.Empty(strikes);
        victim.X += 10;
        world.Tick(1d / 32);
        Assert.Equal(edge.Id, Assert.Single(Assert.Single(strikes).Hits).VictimId);
        Assert.StartsWith("jass:zcq ", skill.Sources["fn"]);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(300.0 / 64, effect.Radius, 8);
        Assert.Equal(10.0 / 32, effect.Delay, 8);
        Assert.Contains(effect.Procs, p => p.DamageMultiplier == 2);
    }
}
