using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Các hàm boss đối chiếu trực tiếp với map gốc: số đòn, hệ số FE, thời điểm và khống chế.</summary>
public sealed class BossSkillAuditTests
{
    private static MobSkillKitDef Kit(string unit)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        return MobSkillCatalog.For(unit)!;
    }

    private sealed class Arena
    {
        public CombatEntity Boss = null!, Hero = null!;
        public CombatWorld World = null!;
        public readonly List<(double T, double Damage)> Hits = new();
        public List<double> Times => Hits.Select(h => h.T).ToList();
    }

    /// <summary>Boss ở gốc nhìn +X, công kích gốc 100, anh hùng 0 phòng thủ đứng cách distance mét trên +X.</summary>
    private static Arena Cast(string unit, Func<MobSkillKitDef, SkillDefinition?> slot, double distance, double seconds, Random? rng = null)
    {
        var kit = Kit(unit);
        var a = new Arena
        {
            Boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, FacingDeg = 0, CurrentHp = 900, BaseStats = new CombatStats { MaxHp = 1000, NgoaiCong = 100, NoiKich = 100, BaoKich = 0 } },
            Hero = new CombatEntity { Id = "hero", IsPlayer = true, X = distance, CurrentHp = 1e6, CurrentMp = 1000, BaseStats = new CombatStats { MaxHp = 1e6, MaxMp = 1000, NgoaiPhong = 0, NoiPhong = 0, NeTranh = 0 } }
        };
        a.World = new CombatWorld(kit.All().ToDictionary(s => s.Id), rng ?? new UpperRandom()) { EntitySource = () => new[] { a.Boss, a.Hero }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        a.World.OnStrike += r => a.Hits.AddRange(r.Hits.Where(h => h.VictimId == "hero" && h.Damage > 0).Select(h => (a.World.Time, h.Damage)));
        Assert.True(a.World.TryMobCast(a.Boss, slot(kit)!, a.Hero));
        Run(a, seconds);
        return a;
    }

    private static void Run(Arena a, double seconds) => CombatTestKit.Run(a.World, a.Boss, new[] { a.Hero }, seconds, 0.03125);

    /// <summary>Không lăn trúng phụ hiệu 7%.</summary>
    private sealed class UpperRandom : Random
    {
        private const double Top = 1 - 1e-9;
        protected override double Sample() => Top;
        public override double NextDouble() => Top;
        public override int Next() => int.MaxValue - 1;
        public override int Next(int max) => Math.Max(0, max - 1);
        public override int Next(int min, int max) => Math.Max(min, max - 1);
    }

    private static bool Has(CombatEntity e, ControlStatus c) => e.Buffs.ActiveBuffs.Any(b => b.Def.Control == c);

    [Fact]
    public void EverySlotOfTheMapDispatchHasASkill()
    {
        // Các ô z0X / z0K / z0C của map gốc từng bị bỏ trống.
        foreach (var id in new[] { "n07P", "n07W", "n0BB", "n0C8", "n0CE", "n0DD", "n0DE", "n0DI", "n0E0" }) Assert.NotNull(Kit(id).Instant);
        foreach (var id in new[] { "n06K", "n04E", "n04J", "n0BG", "n0CB", "n0CD", "n0CE", "n0E5", "n0E2", "n0E4", "n0F2", "n0F3", "n0FA" }) Assert.NotNull(Kit(id).Line);
        foreach (var id in new[] { "n05W", "n07P", "n0BX", "n0B8", "n0CD", "n0FH", "n0DI", "n0ET", "n0FB", "n0FC" }) Assert.NotNull(Kit(id).Point);
    }

    [Fact]
    public void HealSlotRestoresThreePercentOfMaxHp() => Assert.Equal(930, Cast("n07P", k => k.Instant, 5, 0.1).Boss.CurrentHp, 6);

    [Fact]
    public void ShatterSlamHitsOnceAfterThirteenTicksAndSlowsFourSeconds()
    {
        var a = Cast("n07W", k => k.Instant, 7.8, 1);
        Assert.Equal(0.051 * 16 * 100, Assert.Single(a.Hits).Damage, 3);
        Assert.InRange(a.Hits[0].T, 0.40, 0.44);
        Assert.Equal(4, a.Hero.Buffs.ActiveBuffs.First(b => b.Def.Control == ControlStatus.Slow).Def.Duration);
    }

    [Fact]
    public void ThunderFanLeavesTheFrontOpen()
    {
        Assert.Empty(Cast("n0CE", k => k.Instant, 12, 2).Hits);
        Assert.Equal(11, Kit("n0CE").Instant!.Effects[0].BranchAnglesDeg.Count);
    }

    [Theory]
    [InlineData("n0DE", StatKey.TangStNgoaiPct, 5, 3)]
    [InlineData("n0DE", StatKey.TangStNoiPct, 5, 3)]
    [InlineData("n0DI", StatKey.NgoaiPhong, 2000, 5)]
    [InlineData("n0DI", StatKey.NoiPhong, 2000, 5)]
    public void SelfBuffSlotsRaiseTheBossStat(string unit, StatKey stat, double value, double seconds)
    {
        var a = Cast(unit, k => k.Instant, 5, 0.1);
        Assert.Equal(value, a.Boss.Buffs.GetModifiers().Where(m => m.Stat == stat).Sum(m => m.Value));
        Run(a, seconds);
        Assert.DoesNotContain(a.Boss.Buffs.GetModifiers(), m => m.Stat == stat);
    }

    [Fact]
    public void ShadowStepBuffsDodgeAccuracyAndPoisonResist()
    {
        var mods = Cast("n0E5", k => k.Line, 5, 0.1).Boss.Buffs.GetModifiers().ToDictionary(m => m.Stat, m => m.Value);
        Assert.Equal(10000, mods[StatKey.NeTranh]);
        Assert.Equal(10000, mods[StatKey.ChinhXac]);
        Assert.Equal(0.75, mods[StatKey.KhangDocPct]);
    }

    [Fact]
    public void VanishingBossIsUntouchableThenAppearsOnAHero()
    {
        var a = Cast("n0E0", k => k.Instant, 20, 1);
        Assert.False(a.Boss.Buffs.CanMove || a.Boss.Buffs.CanAttack || a.Boss.Buffs.CanCast);
        a.World.Sink.Apply(a.Hero, a.Boss, 100, "x");
        Assert.Equal(900, a.Boss.CurrentHp);
        Assert.Equal(1e6, a.Hero.CurrentHp);
        Run(a, 2.1);
        Assert.Equal(20, a.Boss.X, 6);
        Assert.Equal(0.35e6, a.Hero.CurrentHp, 3);
        Assert.Equal(0, a.Hero.CurrentMp, 6);
        Assert.True(Has(a.Hero, ControlStatus.Seal));
        Assert.True(a.Boss.Buffs.CanMove && a.Boss.Buffs.CanCast);
        a.World.Sink.Apply(a.Hero, a.Boss, 100, "x");
        Assert.Equal(800, a.Boss.CurrentHp);
    }

    [Fact]
    public void NeedleTrapRootsAndPoisonsThreeTimes()
    {
        var a = Cast("n06K", k => k.Line, 8, 1);
        Assert.Empty(a.Hits);
        Assert.Equal((0, 0), (a.World.Traps.Single().X, a.World.Traps.Single().Z));
        a.Hero.X = 1.3;
        Run(a, 4);
        Assert.Equal(3, a.Hits.Count);
        Assert.All(a.Hits, h => Assert.Equal(0.051 * 20 * 100, h.Damage, 3));
        Assert.True(Has(a.Hero, ControlStatus.Root));
        Assert.Empty(a.World.Traps);
    }

    [Theory]
    [InlineData("n04E", 1, 20)]
    [InlineData("n04J", 5, 16)]
    [InlineData("n0E2", 7, 16)]
    public void WindSwarmFliesFourMetresPerSecondAndPoisonsFourTimes(string unit, int missiles, double k)
    {
        Assert.Equal(missiles, Kit(unit).Line!.Effects[0].BranchAnglesDeg.Count);
        var a = Cast(unit, x => x.Line, 8, 7);
        Assert.Equal(5, a.Hits.Count);
        Assert.All(a.Hits, h => Assert.Equal(0.051 * k * 100, h.Damage, 3));
        Assert.InRange(a.Hits[0].T, (8 - 1.875 - 0.78125) / 4 - 0.05, (8 - 1.875 - 0.78125) / 4 + 0.1);
    }

    [Fact]
    public void SplittingTalismanBurstsWhereItsDiscTouchesTheFirstEnemy()
    {
        var a = Cast("n0BG", k => k.Line, 6.25, 2);
        Assert.Equal(8, a.Hits.Count);
        Assert.InRange(a.Hits[0].T, 0.375, 0.47); // 300wc3 / 25wc3 mỗi flaj rồi tách tia
    }

    [Fact]
    public void NeedleRainFiresTwelveNeedlesWithADoubledLastOne()
    {
        var fx = Kit("n0CB").Line!.Effects;
        Assert.Equal(new[] { 8, 3, 1 }, fx.Select(e => e.Waves));
        Assert.Equal(new[] { 8.0, 4, 0 }, fx.Select(e => e.LaunchFacingJitterDeg));
        var a = Cast("n0CB", k => k.Line, 5, 3);
        Assert.Equal(12, a.Hits.Count);
        Assert.Equal(2 * a.Hits[0].Damage, a.Hits[^1].Damage, 3);
    }

    [Fact]
    public void FlameBurstLandsTwoHundredUnitsAheadAndConfuses()
    {
        var a = Cast("n0F2", k => k.Line, 7.4, 0.5);
        Assert.Equal(0.051 * 44 * 100 * 1.15, Assert.Single(a.Hits).Damage, 3); // hệ Hỏa đánh Vô hệ ×1,15
        Assert.True(Has(a.Hero, ControlStatus.Confuse));
        Assert.Empty(Cast("n0F2", k => k.Line, 7.6, 0.5).Hits);
    }

    [Theory]
    [InlineData(12)]
    [InlineData(1)]
    public void GreatShiftPutsEveryoneOnTheRingAroundTheBoss(double distance)
    {
        var a = Cast("n0F3", k => k.Line, distance, 0.1);
        Assert.Equal(250 / 64.0, a.Hero.X, 6);
        Assert.Equal(0.6e6, a.Hero.CurrentHp, 3);
        Assert.Equal(0, a.Hero.CurrentMp, 6);
        Assert.True(Has(a.Hero, ControlStatus.Seal) && Has(a.Hero, ControlStatus.Slow) && Has(a.Hero, ControlStatus.Wounded));
    }

    [Theory]
    [InlineData("n05W", 16, 0.2)]
    [InlineData("n0BX", 20, 0.5)]
    [InlineData("n0DI", 32, 0.2)]
    public void ArrowStormStunsThenPoisonsTenTimes(string unit, double k, double part)
    {
        var a = Cast(unit, x => x.Point, 6, 11);
        Assert.Equal(11, a.Hits.Count);
        Assert.Equal(0.051 * k * 100, a.Hits[0].Damage, 3);
        Assert.All(a.Hits.Skip(1), h => Assert.Equal(0.051 * k * 100 * part, h.Damage, 3));
    }

    [Fact]
    public void WitheringFieldTakesAFifthOfCurrentHpAndMpFiveTimes()
    {
        var a = Cast("n07P", k => k.Point, 6, 6);
        Assert.Equal(1e6 * Math.Pow(0.8, 5), a.Hero.CurrentHp, 3);
        Assert.Equal(1000 * Math.Pow(0.8, 5), a.Hero.CurrentMp, 3);
    }

    [Fact]
    public void ThreeBladesHitOnceEachInAFan()
    {
        Assert.Equal(new[] { 0.0, -15, 15 }, Kit("n0CD").Point!.Effects[0].BranchAnglesDeg);
        Assert.Single(Cast("n0CD", k => k.Point, 9, 2).Hits);
        Assert.Equal(3, Cast("n0CD", k => k.Point, 3, 2).Hits.Count);
    }

    [Fact]
    public void ShatterPalmMakesTheVictimTakeMoreOuterDamage()
    {
        var a = Cast("n0FH", k => k.Point, 6, 0.2);
        Assert.Equal(0.051 * 32 * 100, Assert.Single(a.Hits).Damage, 3);
        Assert.Equal(0.18, a.Hero.Buffs.GetModifiers().Where(m => m.Stat == StatKey.TakeExtraNgoaiPct).Sum(m => m.Value), 6);
    }

    [Theory]
    [InlineData("n0ET", 8)]
    [InlineData("n0FB", 10)]
    public void SingleTargetBurnTicksEverySecond(string unit, int ticks)
    {
        var a = Cast(unit, k => k.Point, 6, 12);
        Assert.Equal(ticks, a.Hits.Count);
        Assert.InRange(a.Hits[0].T, 0.97, 1.06);
    }

    [Fact]
    public void SoulPullDragsTheTargetToTheBossAndHalvesHp()
    {
        var a = Cast("n0FC", k => k.Point, 10, 0.6);
        Assert.InRange(a.Hero.X, -0.01, 0.7);
        Assert.Equal(0.5e6, a.Hero.CurrentHp, 3);
    }

    [Fact]
    public void SwordFanFliesTenMetresPerSecond()
    {
        var a = Cast("n05V", k => k.Line, 6.25, 2);
        // (400 − 120 − 70)wc3 / 20wc3 mỗi flaj = 11 nhịp.
        Assert.InRange(a.Hits[0].T, 0.31, 0.42);
    }

    [Fact]
    public void FrostStepsHitTwiceAndRoot()
    {
        var a = Cast("n08A", k => k.Line, 6.25, 1.5);
        Assert.Equal(new[] { 0.4, 0.6 }, a.Times.Select(t => Math.Round(t, 1)));
        Assert.True(Has(a.Hero, ControlStatus.Root));
    }

    [Fact]
    public void SealingWhirlSealsAndCutsFourMoreTimes()
    {
        var a = Cast("n073", k => k.Line, 6.25, 6);
        Assert.Equal(5, a.Hits.Count);
        Assert.All(a.Hits, h => Assert.Equal(0.051 * 16 * 100, h.Damage, 3));
    }

    [Fact]
    public void CassockWavePushesAndStrikesFourTimes()
    {
        var a = Cast("n02K", k => k.Line, 6.25, 2);
        Assert.Equal(4, a.Hits.Count);
        Assert.Equal(6.25 + 3.125, a.Hero.X, 1);
        Assert.False(Has(a.Hero, ControlStatus.Stun));
    }

    [Fact]
    public void DescendingSealHitsOnlyInsideEachBlast() =>
        // 3 bước chạm r200 (300, 450, 600wc3 − 400), mỗi đòn kèm 3 nhịp.
        Assert.Equal(12, Cast("n08D", k => k.Line, 6.25, 6).Hits.Count);

    [Theory]
    [InlineData("n088", false)]
    [InlineData("n0CD", true)]
    public void SwarmFieldPoisonIsHalfForSomeBosses(string unit, bool full)
    {
        var a = Cast(unit, k => k.Instant, 3, 1.8);
        Assert.Equal(2, a.Hits.Count);
        Assert.Equal(full ? 1 : 0.5, a.Hits[1].Damage / a.Hits[0].Damage, 6);
    }

    [Fact]
    public void FlameRowFliesForwardFromARandomLane()
    {
        var a = Cast("n086", k => k.Instant, 6.25, 5, new Random(3));
        var e = Kit("n086").Instant!.Effects[0];
        Assert.Equal((24, 14.0625, 7.5, 3.125), (e.Waves, e.Length, e.TravelSpeed, e.LineWidth));
        Assert.All(a.Times, t => Assert.True(t > 0.6)); // đạn phải bay tới, không nổ ngay tại chỗ
    }

    [Fact]
    public void JadeDragonRingCoversTwelveDirectionsAtItsRealWidth()
    {
        var e = Kit("n0DW").Instant!.Effects[0];
        Assert.Equal(12, e.BranchAnglesDeg.Count);
        Assert.Equal((6.25, 15), (e.LineWidth, e.TravelSpeed));
    }

    [Fact]
    public void ConvergingMissilesUseTenDegreeSteps()
    {
        var kit = Kit("n0FF");
        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", IsPlayer = true, X = 5, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 } };
        var w = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(1)) { EntitySource = () => new[] { boss, hero }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        Assert.True(w.TryCast(boss.WithSkill(kit.Instant!), kit.Instant!, hero, 5, 0, out var res, out _));
        Assert.Equal(100, res.Geometry!.Angles!.Count);
        Assert.All(res.Geometry.Angles, d => Assert.Equal(0, Math.Round(d) % 10));
        Assert.DoesNotContain(res.Geometry.Angles, d => d is < 10 or > 350 or > 170 and < 190);
        Assert.Contains(res.Geometry.Angles, d => d is 10 or 170);
    }

    [Fact]
    public void SixHarmoniesFistIsCentredJustAheadOfTheBoss()
    {
        Assert.Single(Cast("n032", k => k.Line, 4.6, 0.5).Hits);
        Assert.Empty(Cast("n032", k => k.Line, 4.8, 0.5).Hits);
    }

    [Theory]
    // Đạn xuất phát lệch khỏi boss rồi mới bay hết quãng: tầm trúng = điểm xuất phát + số bước × bước + bán kính.
    [InlineData("n054", "line", 1125, 1)]     // zBT: 50 + 33 × 30 + 100 = 1140wc3
    [InlineData("n054", "line", 1145, 0)]
    [InlineData("n05V", "instant", 1085, 1)]  // zBE: 70 + 45 × 20 + 120 = 1090wc3
    [InlineData("n05V", "instant", 1095, 0)]
    [InlineData("n073", "line", 1235, 1)]     // zgI: 80 + 100 × 10 + 160 = 1240wc3
    [InlineData("n073", "line", 1245, 0)]
    public void MissilesReachTheirLaunchOffsetPlusFullFlight(string unit, string slot, double wc3, int hits)
    {
        var a = Cast(unit, k => slot == "line" ? k.Line : k.Instant, wc3 / 64, 4.0);
        Assert.Equal(hits, a.Hits.Count(h => h.T < 3.6));
    }

    [Fact]
    public void ParallelAvengerMissilesOnlyHitWhenTheirOwnDiscTouches()
    {
        // z2g: 7 đạn song song lệch 0, ±100, ±200, ±300wc3, mỗi đạn quét r100 sau từng bước 20wc3.
        // Ở 390wc3 không bước nào của đạn lệch 100wc3 chạm tới, chỉ viên giữa trúng.
        Assert.Single(Cast("n050", k => k.Line, 390 / 64.0, 3.5).Hits);
    }

    [Fact]
    public void ThunderTalismanBurstsAtTheStepThatFirstTouchesAnEnemy()
    {
        // znS → bUj74: bước 25wc3, r100; địch cách 410wc3 bị chạm ở bước 13, tâm nổ 325wc3.
        var kit = Kit("n0BG");
        var boss = new CombatEntity { Id = "boss", Team = 1, IsBoss = true, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100, NgoaiCong = 100 } };
        var hero = new CombatEntity { Id = "hero", IsPlayer = true, X = 410 / 64.0, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 } };
        var w = new CombatWorld(kit.All().ToDictionary(s => s.Id), new UpperRandom()) { EntitySource = () => new[] { boss, hero }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        var strikes = new List<StrikeRecord>();
        w.OnStrike += strikes.Add;
        Assert.True(w.TryMobCast(boss, kit.Line!, hero));
        CombatTestKit.Run(w, boss, new[] { hero }, 3, 0.03125);
        // Nhịp đầu của 8 tia ±10/30/50/70°: đầu tia cách tâm nổ một bước 25wc3.
        var first = strikes.Take(8).ToList();
        Assert.All(first, s => Assert.Equal(25 / 64.0, Math.Sqrt(Math.Pow(s.X - 325 / 64.0, 2) + s.Z * s.Z), 6));
    }
}

internal static class BossAuditEntityExtensions
{
    public static CombatEntity WithSkill(this CombatEntity e, SkillDefinition s) { e.SkillLevels[s.Id] = 1; return e; }
}
