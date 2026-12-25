using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class LiveFanTests
{
    [Fact]
    public void FallingPointVolleyKeepsJassCountAndTimingFormula()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        foreach (var (id, count) in new[] { ("n05X", 33), ("n0FF", 45) })
        {
            var effect = Assert.Single(MobSkillCatalog.For(id)!.Point!.Effects);
            Assert.Equal(count, effect.Waves);
            Assert.Equal(0, effect.WavesPerLevel);
            Assert.Equal(.12, effect.WaveInterval, 8);
            // JASS zLv: P5 = 10, mD27w trừ trước rồi mới xét < 0 nên kiếm chạm đất ở nhịp thứ 11.
            Assert.Equal(11d / 32, effect.ScatterImpactDelay, 8);
            Assert.Equal(.12 + 11d / 32, effect.Delay, 8);
            // Mỗi đợt nổ có đúng một thanh kiếm rơi, dựng đứng và chạm đất cùng lúc với sát thương.
            var sword = Assert.Single(MobSkillCatalog.For(id)!.Point!.Vfx.Steps, s => s.Kind == "scatter");
            Assert.Equal(count, sword.Repeat);
            Assert.Equal(effect.ScatterImpactDelay, sword.FallSeconds, 8);
            Assert.Equal(460d / 64, sword.HeightOffset, 8);
            Assert.True(sword.Upright);
            Assert.Equal(220d / 64, effect.ScatterSquareHalf, 8);
            Assert.Equal(160d / 64, effect.Radius, 8);
        }
    }

    /// <summary>Kiếm/đạn bay nhiều nhịp phải vẽ đủ số viên host phóng, không phải một viên lúc thi triển.</summary>
    [Theory]
    [InlineData("n05X", "instant")]
    [InlineData("n0FF", "instant")]
    [InlineData("n0FF", "line")]
    [InlineData("n0BR", "instant")]
    [InlineData("n0DY", "instant")]
    [InlineData("n0FD", "line")]
    public void MultiWaveBossMissilesDrawEveryLaunch(string unit, string slot)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(unit)!;
        var skill = (slot == "line" ? kit.Line : kit.Instant)!;
        for (int i = 0; i < skill.Effects.Count; i++)
        {
            var effect = skill.Effects[i];
            var step = Assert.Single(skill.Vfx.Steps, s => s.Kind is "launch" or "sweep" && s.EffectIndex == i);
            if (step.Kind == "launch") continue; // Vẽ theo từng sự kiện phóng của host.
            Assert.Equal(effect.Waves, step.Repeat);
            Assert.Equal(effect.WaveInterval, step.Every, 8);
            Assert.Equal(effect.Delay, step.At, 8);
        }
    }

    [Theory]
    [InlineData("n0BR", "instant")]
    [InlineData("n0DY", "instant")]
    [InlineData("n0C4", "instant")]
    [InlineData("n0E7", "instant")]
    [InlineData("n0FD", "line")]
    public void JitteredBossMissilesReportEveryWaveOfEveryEffect(string unit, string slot)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(unit)!;
        var skill = (slot == "line" ? kit.Line : kit.Instant)!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss, targets[0] };
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += launches.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 300; i++) world.Tick(1d / 30);
        for (int i = 0; i < skill.Effects.Count; i++)
            Assert.Equal(skill.Effects[i].Waves, launches.Count(l => l.EffectIndex == i));
    }

    [Fact]
    public void ConvergingSwordsReportEveryLaunchFromTheRingTowardTheBoss()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0FF")!.Instant!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss, targets[0] };
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += launches.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < 180; i++) world.Tick(1d / 30);
        Assert.Equal(100, launches.Count);
        Assert.Equal(100, launches.Select(l => l.Wave).Distinct().Count());
        Assert.All(launches, l =>
        {
            double dx = boss.X - l.X, dz = boss.Z - l.Z, a = l.AngleDeg * Math.PI / 180;
            Assert.Equal(1000d / 64, double.Hypot(dx, dz), 6);
            Assert.Equal(1, (dx * Math.Cos(a) - dz * Math.Sin(a)) / double.Hypot(dx, dz), 6);
        });
    }

    [Fact]
    public void RandomSectorVolleyLaunchesThreeIndependentMissilesPerWave()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04P")!.Instant!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(20, effect.Waves);
        Assert.Equal(new[] { 0d, 120d, 240d }, effect.BranchAnglesDeg);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss, targets[0] };
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += l => launches.Add(CombatNetEvents.Deserialize<MissileLaunchDto>(CombatNetEvents.Serialize(l))!);
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(.3);
        Assert.Equal(3, launches.Count);
        Assert.All(launches, l => Assert.InRange(l.AngleDeg, 0, 360));
        world.Tick(.3);
        Assert.Equal(6, launches.Count);
        Assert.True(world.PendingCount > 0);
    }

    [Fact]
    public void FireFanHasThreeWavesOfNineBranches()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n04Q")!.Instant!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(3, effect.Waves);
        Assert.Equal(1, effect.WaveInterval, 8);
        Assert.Equal(9, effect.BranchAnglesDeg.Count);
        Assert.Equal(50d / 64, effect.MissileStartOffset, 8);
        Assert.Equal(650d / 64, effect.Length, 8);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss, targets[0] };
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += l => launches.Add(CombatNetEvents.Deserialize<MissileLaunchDto>(CombatNetEvents.Serialize(l))!);
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(1);
        Assert.Equal(9, launches.Count);
        world.Tick(1);
        Assert.Equal(18, launches.Count);
    }

    [Theory]
    [InlineData("n074")]
    [InlineData("n0DS")]
    public void RepeatedImpalesDamageWithoutRefreshingStun(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Instant!;
        foreach (var (bossTarget, reduction, duration) in new[]
            { (false, 0d, 2d), (false, .5, 1.3), (true, 0d, 0d) })
        {
            var (world, caster, targets) = CombatTestKit.Setup(skill);
            var target = targets[0];
            target.X = 300d / 64;
            target.IsBoss = bossTarget;
            target.BaseStats.StunDurationReducePct = reduction;
            world.EntitySource = () => new[] { caster, target };
            var buffs = new List<BuffEventDto>();
            world.OnBuff += b => buffs.Add(CombatNetEvents.Deserialize<BuffEventDto>(
                CombatNetEvents.Serialize(CombatNetEvents.ToDto(b)))!);
            Assert.True(world.TryMobCast(caster, skill, target));
            for (int i = 0; i < 3; i++)
            {
                double hp = target.CurrentHp;
                world.Tick(.1);
                Assert.True(target.CurrentHp < hp);
                Assert.Equal(bossTarget, target.Buffs.CanAttack);
                Assert.Equal(bossTarget, target.Buffs.CanCast);
                Assert.Equal(bossTarget, target.Buffs.CanMove);
                target.Tick(.1);
            }
            if (bossTarget) { Assert.Empty(buffs); continue; }
            var stun = Assert.Single(buffs);
            Assert.Equal(target.Id, stun.EntityId);
            Assert.Equal(duration, stun.Duration, 8);
            Assert.Equal(duration - .3, Assert.Single(target.Buffs.ActiveBuffs).Remaining, 8);
            target.Tick(duration - .301);
            Assert.False(target.Buffs.CanAttack);
            target.Tick(.002);
            Assert.True(target.Buffs.CanAttack && target.Buffs.CanCast && target.Buffs.CanMove);
        }
    }

    [Theory]
    [InlineData("n074")]
    [InlineData("n0DS")]
    public void AbsoluteRingSamplesEveryRayAndCanHitAgain(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Instant!;
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(12, effect.BranchAnglesDeg.Count);
        Assert.True(effect.AbsoluteBranchAngles);
        var stun = Assert.Single(effect.HitBuffs);
        Assert.Equal(ControlStatus.Stun, stun.Control);
        Assert.Equal(100, stun.ControlRatePct);
        Assert.Equal(2, stun.Duration);
        Assert.Equal(150d / 64, effect.Radius);
        Assert.Equal(100d / 64, effect.MissileStartOffset);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var victim = targets[0];
        victim.X = 300d / 64;
        world.EntitySource = () => new[] { boss, victim };
        var hits = new List<StrikeRecord>();
        world.OnStrike += hits.Add;
        Assert.True(world.TryMobCast(boss, skill, victim));
        world.Tick(.099);
        Assert.Empty(hits);
        for (int tick = 1; tick <= 12; tick++)
        {
            world.Tick(tick == 1 ? .001 : .1);
            Assert.Equal(tick * 12, hits.Count);
            for (int ray = 0; ray < 12; ray++)
            {
                double angle = ray * Math.PI / 6, radius = 100d * (tick + 1) / 64;
                var r = Assert.Single(hits, r => r.Wave == tick - 1 &&
                    Math.Abs(r.X - radius * Math.Cos(angle)) < 1e-6 &&
                    Math.Abs(r.Z + radius * Math.Sin(angle)) < 1e-6);
                if (ray == 0 && tick <= 3) Assert.Single(r.Hits);
            }
        }
        Assert.Equal(0, world.PendingCount);
    }

    [Theory]
    [InlineData("n086", 16, 3, .2, 0, 15, 60, 100)]
    [InlineData("n0DE", 20, 3, .2, 0, 15, 60, 100)]
    [InlineData("n08G", 16, 8, .1, 80, 20, 50, 120)]
    [InlineData("n0DT", 20, 8, .1, 80, 20, 50, 120)]
    public void JitterUsesLockedAimAndExactlyOneLaunchOffset(string id, int fe, int count,
        double interval, int offset, int step, int ticks, int radius)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        var e = Assert.Single(skill.Effects);
        Assert.Equal(.051 * fe, e.ScaleAt(1), 8);
        Assert.Equal(radius / 64d, e.LineWidth / 2);
        Assert.Equal(offset == 0 ? DamageKind.Physical : DamageKind.Internal, e.DamageKind);
        var buff = Assert.Single(e.HitBuffs);
        Assert.Equal(offset == 0 ? ControlStatus.Wounded : ControlStatus.Slow, buff.Control);
        Assert.Equal(offset == 0 ? 2 : 3, buff.Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var launches = new List<MissileLaunchDto>();
        var first = new List<StrikeRecord>();
        world.EntitySource = () => new[] { boss };
        world.OnMissileLaunch += launches.Add;
        world.OnStrike += first.Add;
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        for (int i = 0; i < count; i++)
        {
            boss.X = 20 * i;
            boss.FacingDeg = 180;
            world.Tick(i == 0 ? interval : interval - 1d / 32);
            Assert.Equal(i + 1, launches.Count);
            var l = launches[i];
            Assert.InRange(l.AngleDeg, -10, 10);
            Assert.Equal(offset / 64d, double.Hypot(l.X - boss.X, l.Z), 7);
            world.Tick(1d / 32);
            var r = Assert.Single(first, s => s.Wave == i);
            Assert.Equal((offset + step) / 64d, double.Hypot(r.X - boss.X, r.Z), 7);
        }
        for (int i = 1; i < ticks; i++) world.Tick(1d / 32);
        Assert.Equal(0, world.PendingCount);
    }

    [Fact]
    public void WanderingFanLaunchesNineSeededBranchesPerWave()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0E9")!.Instant!;
        var effect = Assert.Single(skill.Effects);
        Assert.True(effect.TurnPerStepDeg > 0);
        Assert.Equal(3, effect.Waves);
        Assert.Equal(9, effect.BranchAnglesDeg.Count);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        world.EntitySource = () => new[] { boss, targets[0] };
        var launches = new List<MissileLaunchDto>();
        world.OnMissileLaunch += l => launches.Add(CombatNetEvents.Deserialize<MissileLaunchDto>(CombatNetEvents.Serialize(l))!);
        Assert.True(world.TryMobCast(boss, skill, targets[0]));
        world.Tick(1);
        Assert.Equal(9, launches.Count);
        world.Tick(1);
        Assert.Equal(18, launches.Count);
    }

    [Theory]
    [InlineData("n03S", 5)]
    [InlineData("n071", 5)]
    [InlineData("n0C6", 7)]
    public void FanTracksEachReleaseAndPiercesIndependently(string id, int count)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For(id)!.Line!;
        Assert.NotNull(skill);
        var effect = Assert.Single(skill.Effects);
        Assert.Equal(.051 * 16, effect.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Physical, effect.DamageKind);
        Assert.Equal(1, Assert.Single(effect.HitBuffs).Duration);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var near = targets[0];
        var far = CombatTestKit.Dummy("far", 100, 0);
        world.EntitySource = () => new[] { boss, near, far };
        var launches = new List<MissileLaunchDto>();
        var hits = new List<string>();
        world.OnMissileLaunch += l => launches.Add(CombatNetEvents.Deserialize<MissileLaunchDto>(CombatNetEvents.Serialize(l))!);
        world.OnStrike += s => hits.AddRange(s.Hits.Select(h => h.VictimId));
        Assert.True(world.TryMobCast(boss, skill, near));
        near.X = 60d / 64; near.Z = 0; boss.FacingDeg = 0;
        world.Tick(.299);
        Assert.Empty(launches);
        world.Tick(.001);
        Assert.Equal(count, launches.Count);
        Assert.Empty(hits);
        boss.X = 30; boss.FacingDeg = 90;
        world.Tick(1d / 32);
        Assert.Equal(count, hits.Count(v => v == near.Id));
        world.Tick(.3 + 25d / 32 - world.Time);
        Assert.DoesNotContain(far.Id, hits);
        far.X = 910d / 64;
        world.Tick(1d / 32);
        Assert.Equal(1, hits.Count(v => v == far.Id));
        world.Tick(1.5 + 26d / 32 - world.Time);
        Assert.Equal(count + 1, hits.Count);
        Assert.Equal(0, world.PendingCount);
        Assert.Equal(5 * count, launches.Count);
        double[] offsets = { 0, 15, 30, -15, -30, -45, -45 };
        for (int i = 0; i < launches.Count; i++)
        {
            var l = launches[i];
            Assert.Equal(i, l.Wave);
            Assert.Equal((i < count ? 0 : 90) + offsets[i % count], l.AngleDeg, 8);
            double a = l.AngleDeg * Math.PI / 180;
            Assert.Equal((i < count ? 0 : 30) + Math.Cos(a) * 30 / 64, l.X, 8);
            Assert.Equal(-Math.Sin(a) * 30 / 64, l.Z, 8);
        }
    }
}
