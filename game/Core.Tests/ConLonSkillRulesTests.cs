using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

/// <summary>Luật kỹ năng Côn Lôn theo map gốc: chỉ số bị động, phụ hiệu, hóa giải ngũ hành, Quang, tách nhánh, thể lực.</summary>
public sealed class ConLonSkillRulesTests
{
    private static List<StrikeRecord> Strikes(CombatWorld w) { var l = new List<StrikeRecord>(); w.OnStrike += l.Add; return l; }

    [Fact]
    public void SectPotentialRuleAppliesWithoutAnySkillLearned()
    {
        SectPotentialRules.Register("test_sect", new[]
        {
            new PotentialRule { Potential = StatKey.ThanPhap, Stat = StatKey.NoiKich, PerPoint = 1 },
            new PotentialRule { Potential = StatKey.ThanPhap, Stat = StatKey.TocDoXuatChieuPct, PerPoint = 0.01, Step = 20 }
        });
        var hero = new CombatEntity { SectId = "test_sect", BaseStats = new CombatStats { NoiKich = 100 }, Potentials = new PotentialStats { ThanPhap = 50 } };
        var plain = new CombatEntity { BaseStats = new CombatStats { NoiKich = 100 }, Potentials = new PotentialStats { ThanPhap = 50 } };
        var a = hero.GetEffectiveStats();
        var b = plain.GetEffectiveStats();
        Assert.Equal(50, a.NoiKich - b.NoiKich, 6);
        Assert.Equal(0.02, a.TocDoXuatChieuPct - b.TocDoXuatChieuPct, 6); // floor(50/20) = 2
    }

    [Fact]
    public void ThaiAtRegenMultiplierStacks()
    {
        var with = CombatStats.Compute(new CombatStats(), new PotentialStats(),
            new[] { new StatModifier("thai_at", StatKey.MpRegenPct, 0.12 + 0.03 * 10) });
        Assert.Equal(0.42, with.MpRegenPct, 6);
    }

    [Fact]
    public void HoaGiaiCutsElementalDamageButNotQuang()
    {
        var atk = new CombatStats { NoiKich = 1000, Element = ElementType.Tho };
        var def = new CombatStats { HoaGiaiNguHanhPct = 0.28 };
        double plain = DamageCalculator.Calculate(atk, new CombatStats(), DamageKind.Internal, 0, 1, false, 1, 1).FinalDamage;
        double cut = DamageCalculator.Calculate(atk, def, DamageKind.Internal, 0, 1, false, 1, 1).FinalDamage;
        double quang = DamageCalculator.Calculate(atk, def, DamageKind.Internal, 0, 1, false, 1, 1, quang: true).FinalDamage;
        Assert.Equal(plain * 0.72, cut, 1); // sát thương làm tròn 2 chữ số
        // Quang không chịu tương khắc ngũ hành và không bị hóa giải.
        double quangNoDef = DamageCalculator.Calculate(atk, new CombatStats(), DamageKind.Internal, 0, 1, false, 1, 1, quang: true).FinalDamage;
        Assert.Equal(quangNoDef, quang, 1);
    }

    [Fact]
    public void SlowDurationIsDividedByVictimReduction()
    {
        var eff = Dmg(SkillShape.TargetCircle, 2);
        eff.Buff = new BuffDefinition { Id = "slow", IsDebuff = true, Duration = 4, Control = ControlStatus.Slow };
        var skill = Skill("slowskill", eff);
        var (w, hero, d) = Setup(skill);
        var front = d.First(x => x.Id == "front");
        front.BaseStats.SlowDurationReducePct = 0.38;
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
        var b = front.Buffs.ActiveBuffs.Single(x => x.Def.Id == "slow");
        // zzT: 40 phần 0,1s ÷ 1,38 = 28,98 → lấy phần nguyên 28 → 2,8 giây.
        Assert.Equal(2.8, b.Remaining, 6);
    }

    [Fact]
    public void ProbeStopsAtFirstEnemyAndBranchesFromThere()
    {
        var eff = Dmg(SkillShape.Line);
        eff.Length = 14.0625; eff.LineWidth = 5;
        eff.BranchAnglesDeg = new List<double> { 10, 30, 50, 70, -10, -30, -50, -70 };
        eff.ProbeRange = 14.0625; eff.ProbeRadius = 1.5625; eff.ProbeSpeed = 12.5;
        var skill = Skill("vanloi", eff);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 10, 0, out var res, out _));
        Assert.Equal(8, res!.ScheduledStrikes);
        Assert.Empty(strikes);
        Run(w, hero, d, 0.4); // bước 25wc3: đĩa dò r = 1.5625 chạm "front" (cách 4 m) ở bước thứ 7, tâm đi được 2.734375 m
        Assert.Equal(8, strikes.Count);
        Assert.All(strikes, s => Assert.Equal(7 * 0.390625, s.X, 6));
        var hit = strikes.SelectMany(s => s.Hits).Select(h => h.VictimId).ToHashSet();
        Assert.Contains("front_far", hit);
        Assert.DoesNotContain("back", hit);
    }

    [Fact]
    public void NonBossTakesExtraDamageAndBossDoesNot()
    {
        var eff = Dmg(SkillShape.SelfCircle, 6);
        eff.NonBossDamageMult = 1.5; eff.IgnoreDodge = true;
        var skill = Skill("vocuc", eff);
        var (w, hero, d) = Setup(skill);
        d.First(x => x.Id == "left").IsBoss = true;
        hero.BaseStats.BaoKich = 0;
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out var res, out _));
        var hits = res!.ImmediateStrikes.SelectMany(s => s.Hits).ToDictionary(h => h.VictimId, h => h.Damage);
        Assert.Equal(hits["left"] * 1.5, hits["right"], 3);
    }

    [Fact]
    public void BuffProcAddsShareOfOwnStat()
    {
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.SelfCircle, TargetTeam = TargetTeam.Self, Radius = 0.1,
            Buff = new BuffDefinition { Id = "ngu_phong", Duration = 60 },
            Procs = new List<ProcDef> { new() { Name = "Băng Hư", ChanceBase = 100, ChanceCap = 100, OwnStat = StatKey.NeTranh, OwnStatPct = 0.2 } }
        };
        var skill = Skill("ngu_phong", eff);
        var (w, hero, _) = Setup(skill);
        hero.BaseStats.NeTranh = 500;
        hero.BaseStats.TiLePhatDongPhuPct = 1; // chắc chắn phát động (vẫn bị chặn 80% → dùng seed)
        int procced = 0;
        for (int i = 0; i < 20; i++)
        {
            hero.SkillCooldowns.Clear();
            Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out _));
            var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "ngu_phong");
            Assert.Single(hero.Buffs.ActiveBuffs, x => x.Def.Id == "ngu_phong");
            if (b.Def.Modifiers.Any(m => m.Stat == StatKey.NeTranh)) { procced++; Assert.Equal(0.2 * 510, b.Def.Modifiers.Single(m => m.Stat == StatKey.NeTranh).Value, 6); } // 500 + 10 thân pháp sẵn có của anh hùng
        }
        Assert.InRange(procced, 1, 20);
    }

    [Fact]
    public void ProcTargetBuffSlowsVictimByThirtyPercent()
    {
        var eff = Dmg(SkillShape.TargetCircle, 2);
        eff.Procs = new List<ProcDef> { new() { Name = "Cổn Lôi", ChanceBase = 100, ChanceCap = 100,
            TargetBuff = new BuffDefinition { Id = "slow_oanh_loi", IsDebuff = true, Duration = 5,
                Modifiers = new List<StatModifier> { new("slow_oanh_loi", StatKey.TocChayPct, -0.3) } } } };
        var skill = Skill("oanh_loi", eff);
        var (w, hero, d) = Setup(skill);
        var front = d.First(x => x.Id == "front");
        front.BaseStats.TocChay = 300;
        hero.BaseStats.TiLePhatDongPhuPct = 1;
        bool slowed = false;
        for (int i = 0; i < 10 && !slowed; i++)
        {
            hero.SkillCooldowns.Clear();
            Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
            slowed = front.Buffs.ActiveBuffs.Any(b => b.Def.Id == "slow_oanh_loi");
        }
        Assert.True(slowed);
        Assert.Equal(210, front.GetEffectiveStats().TocChay, 6);
    }

    [Fact]
    public void HasteScaledChannelReleasesSooner()
    {
        var skill = Skill("bao_loi", Dmg(SkillShape.TargetCircle, 2));
        skill.Cast = new SkillCastSpec { Targeting = SkillTargeting.Point, PointRange = 9.375, ChannelSeconds = 3, Gated = true, HasteScaled = true };
        var (w, hero, d) = Setup(skill);
        hero.BaseStats.TocDoXuatChieuPct = 1.0; // 3 / (1 + 1) = 1.5 s
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
        Run(w, hero, d, 1.4);
        Assert.Empty(strikes);
        Run(w, hero, d, 0.2);
        Assert.NotEmpty(strikes);
        Assert.False(w.IsChanneling(hero));
    }

    [Fact]
    public void AttackedHolderMayStunAttacker_BossResistsNinetyPercent()
    {
        var holder = Caster();
        holder.Buffs.Apply(new BuffDefinition { Id = "huyen_phong", Duration = 180, AttackerStunChance = 1, AttackerStunSeconds = 2 }, "hero");
        var mob = Dummy("mob", 1, 0);
        var boss = Dummy("boss", 1, 0); boss.IsBoss = true;
        Assert.NotNull(AttackedReactionRules.OnAttacked(mob, holder, new Random(1)));
        Assert.False(mob.Buffs.CanAttack);
        // AttackerStunChance = 1 nên ngưỡng duy nhất là 90% kháng của boss.
        Assert.Null(AttackedReactionRules.OnAttacked(boss, holder, new JassCombatCoreTests.FixedRandom(0.8999)));
        Assert.True(boss.Buffs.CanAttack);
        Assert.NotNull(AttackedReactionRules.OnAttacked(boss, holder, new JassCombatCoreTests.FixedRandom(0.9001)));
        Assert.False(boss.Buffs.CanAttack);
    }

    [Fact]
    public void StaminaLimitsKhinhCongAndRefillsEveryThreeSeconds()
    {
        var dash = new SkillEffectDef { Kind = SkillEffectKind.Dash, Shape = SkillShape.Line, DashDistance = 2 };
        var skill = Skill("khinh_cong", dash);
        skill.Cooldown = 0; skill.ManaCost = 0; skill.StaminaCost = 1;
        var (w, hero, d) = Setup(skill);
        for (int i = 0; i < 3; i++) Assert.True(w.TryCast(hero, skill, null, hero.X + 5, 0, out _, out _));
        Assert.False(w.TryCast(hero, skill, null, hero.X + 5, 0, out _, out var err));
        Assert.Contains("thể lực", err);
        Run(w, hero, d, 3.05);
        Assert.True(w.TryCast(hero, skill, null, hero.X + 5, 0, out _, out _));
        Assert.False(w.TryCast(hero, skill, null, hero.X + 5, 0, out _, out _));
    }

    [Fact]
    public void StaminaProgressReportsFullPointsPlusRegenFraction()
    {
        var dash = new SkillEffectDef { Kind = SkillEffectKind.Dash, Shape = SkillShape.Line, DashDistance = 2 };
        var skill = Skill("khinh_cong", dash);
        skill.Cooldown = 0; skill.ManaCost = 0; skill.StaminaCost = 1;
        var (w, hero, d) = Setup(skill);
        Assert.Equal(CombatEntity.StaminaMax, w.StaminaProgressOf(hero));
        for (int i = 0; i < 3; i++) Assert.True(w.TryCast(hero, skill, null, hero.X + 5, 0, out _, out _));
        Assert.InRange(w.StaminaProgressOf(hero), 0.0, 0.05);
        Run(w, hero, d, 1.5);
        Assert.InRange(w.StaminaProgressOf(hero), 0.4, 0.6);
        Run(w, hero, d, 2.0);
        Assert.InRange(w.StaminaProgressOf(hero), 1.1, 1.3);
        Run(w, hero, d, 10.0);
        Assert.Equal(CombatEntity.StaminaMax, w.StaminaProgressOf(hero));
    }

    [Fact]
    public void BaoLoiReleaseSendsActualEightAndTwelveLaneAngles()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["con_lon_10"];
        var counts = new HashSet<int>();
        for (int seed = 1; seed <= 100 && counts.Count < 2; seed++)
        {
            var (world, hero, dummies) = Setup(skill, seed: seed);
            ChannelEventDto? release = null;
            world.OnChannel += ch => {
                if (ch.Phase == "release") release = CombatNetEvents.Deserialize<ChannelEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(ch)));
            };
            var strikes = Strikes(world);
            Assert.True(world.TryCast(hero, skill, null, 1, 0, out _, out _));
            Assert.Null(release);
            Run(world, hero, dummies, 4.5);
            var angles = release!.Geometry!.Angles!;
            Assert.Equal(strikes.Select(x => x.StrikeIndex).Distinct().Count(), angles.Count);
            Assert.Equal(Enumerable.Range(1, angles.Count).Select(k => k * 360.0 / angles.Count + 30), angles);
            counts.Add(angles.Count);
        }
        Assert.Equal(new[] { 8, 12 }, counts.OrderBy(x => x));
    }

    [Fact]
    public void BaoLoiFiresEvenSpreadMissilesFromTargetPoint()
    {
        var src = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["con_lon_10"].Effects[0];
        var eff = new SkillEffectDef
        {
            Kind = src.Kind, DamageKind = src.DamageKind, Shape = src.Shape, StatScale = src.StatScale, LineWidth = src.LineWidth,
            Length = src.Length, Waves = src.Waves, SpreadEven = src.SpreadEven, SpreadOffsetDeg = src.SpreadOffsetDeg,
            TravelSpeed = src.TravelSpeed, IgnoreDodge = true
        };
        var (w, hero, d) = Setup(Skill("baoloi", eff));
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, w.Catalog["baoloi"], null, 0, 0, out _, out _));
        Run(w, hero, d, 1.2);
        Assert.Equal(8, strikes.Select(x => x.StrikeIndex).Distinct().Count());
        var hits = strikes.SelectMany(x => x.Hits).GroupBy(h => h.VictimId).ToDictionary(g => g.Key, g => g.Count());
        // Làn 30° và 345° (góc A5×45+30) đi cách "front" (4 m, góc 0) 2 m và 1,04 m < bán kính 2,81 m: trúng hai đạn.
        Assert.Equal(2, hits["front"]);
        Assert.False(hits.ContainsKey("far")); // 40 m, ngoài tầm 14,06 m
    }
}
