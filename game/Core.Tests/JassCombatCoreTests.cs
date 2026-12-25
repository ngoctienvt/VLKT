using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Lõi chiến đấu khớp JASS map gốc: zqc, zql, zqF, z8X, z8t/z8k/z8Y/z8Z, z85/z8h/z8T, zz?.</summary>
public class JassCombatCoreTests
{
    [Theory]
    [InlineData(0, 0, 5)]          // D ≤ 0 → sàn 5
    [InlineData(-300, 0, 5)]
    [InlineData(2000, 0, 200.0 / 700 * 100)]
    [InlineData(5000, 0, 40)]      // 50% > 40 → 40
    [InlineData(5000, 20, 50)]     // trần nâng 60: giữ 50
    [InlineData(50000, 20, 40)]    // 90,9% > 60 → rơi về 40 như JASS
    [InlineData(100, 0, 5)]        // 1,96% < 5 → 5
    public void DodgeChance_FollowsZqcCurveAndCapQuirk(double delta, double capBonus, double expected)
        => Assert.Equal(expected, JassCombatCurves.DodgeChancePct(delta, capBonus), 6);

    [Theory]
    [InlineData(0, 0, 5)]
    [InlineData(300, 0, 15.0 / 45 * 100)]
    [InlineData(1000, 0, 40)]      // 62,5% → 40
    [InlineData(1000, 25, 62.5)]   // 62,5% ≤ 65 → giữ
    public void CritChance_FollowsZqlCurve(double delta, double capBonus, double expected)
        => Assert.Equal(expected, JassCombatCurves.CritChancePct(delta, capBonus), 6);

    [Theory]
    [InlineData(1.5, 0, 1.5)]
    [InlineData(1.0, 0, 1.3)]
    [InlineData(2.0, 0.9, 1.3)]
    [InlineData(5.0, 0, 4.0)]
    public void CritMultiplier_ClampsTo13And4(double e7, double ev, double expected)
        => Assert.Equal(expected, JassCombatCurves.CritMultiplier(e7, ev), 6);

    [Fact]
    public void CritAndDodgeDeltas_UsePercentKeys()
    {
        var atk = new CombatStats { BaoKich = 200, BaoKichPct = 0.5, ChinhXac = 100, ChinhXacPct = 0.1 };
        var def = new CombatStats { PhongThuBaoKich = 100, PhongThuBaoKichPct = 0.2, NeTranh = 500, NeTranhPct = 0.1 };
        Assert.Equal(300 - 120, JassCombatCurves.CritDelta(atk, def), 6);
        Assert.Equal(550 - 110, JassCombatCurves.DodgeDelta(atk, def), 6);
    }

    [Fact]
    public void Calculate_CritsAndDodgesByJassChance()
    {
        var atk = new CombatStats { NgoaiCong = 100, BaoKich = 300, StBaoKichPct = 2.0 };
        var def = new CombatStats { NeTranh = 2000 };
        // bạo 33,3%: roll 0,30 trúng, 0,40 không; né 28,6%: roll 0,25 né.
        var crit = DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, dodgeRoll: 0.99, critRoll: 0.30);
        var plain = DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, dodgeRoll: 0.99, critRoll: 0.40);
        Assert.True(crit.IsCrit);
        Assert.False(plain.IsCrit);
        Assert.Equal(plain.FinalDamage * 2.0, crit.FinalDamage, 1);
        Assert.True(DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, 0.25, 0.99).IsDodged);
        Assert.False(DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, 0.30, 0.99).IsDodged);
    }

    [Fact]
    public void Calculate_WgOnDefenderPreventsDodge()
    {
        var atk = new CombatStats { NgoaiCong = 100 };
        var def = new CombatStats { NeTranh = 5000, BoQuaNeTranhPct = 50 };
        Assert.True(DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, 0.1, 0.99, ignoreDodgeRoll: 0.6).IsDodged);
        Assert.False(DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, 0.1, 0.99, ignoreDodgeRoll: 0.4).IsDodged);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 4)]       // 0,6/50,6·400 = 4,74 → 4
    [InlineData(1000, 218)]   // 60/110·400 = 218,2 → 218
    public void AttackSpeed_FromThanPhap(double tp, double bf)
        => Assert.Equal(bf, JassCombatCurves.AttackSpeedFromThanPhap(tp));

    [Theory]
    [InlineData(0, 2.5)]
    [InlineData(4, 2.48)]
    [InlineData(400, 0.5)]
    [InlineData(900, 0.5)]   // Bf ≤ 400
    public void HeroAttackCooldown_IsFiveHundredMinusBf(double bf, double seconds)
        => Assert.Equal(seconds, JassCombatCurves.HeroAttackCooldown(bf), 6);

    [Fact]
    public void MobAttackCooldown_UsesUnitCooldownAndRagePct()
    {
        var mob = new CombatEntity { BaseStats = new CombatStats { BaseAttackCooldown = 1.5 } };
        Assert.Equal(1.5, mob.GetEffectiveStats().AttackCooldownSeconds, 6);
        mob.ExternalModifiers.Add(new StatModifier("rage", StatKey.TocDanhPct, 0.5));
        Assert.Equal(1.0, mob.GetEffectiveStats().AttackCooldownSeconds, 6);
    }

    [Fact]
    public void FreshHero_MatchesOriginalCreation()
    {
        // Khởi tạo gốc: EL 100, E6 100, E7 1,5, 10 điểm mỗi tiềm năng (phái không có luật riêng).
        var hero = new CombatEntity
        {
            IsPlayer = true,
            BaseStats = new CombatStats { MaxHp = 100, MaxMp = 0, NgoaiCong = 0, NoiKich = 0, NgoaiPhong = 0, NoiPhong = 0, ChinhXac = 100, StBaoKichPct = 1.5 }
        };
        var st = hero.GetEffectiveStats();
        Assert.Equal(400, st.MaxHp, 6);
        Assert.Equal(100, st.MaxMp, 6);
        Assert.Equal(20, st.NgoaiCong, 6);
        Assert.Equal(20, st.NoiKich, 6);
        Assert.Equal(110, st.ChinhXac, 6);
        Assert.Equal(10, st.NeTranh, 6);
        Assert.Equal(4, st.TocDanh, 6);
        Assert.Equal(2.48, st.AttackCooldownSeconds, 6);
        Assert.Equal(10, st.HpRegenPer5s, 6);
        Assert.Equal(3, st.MpRegenPer5s, 6);
        Assert.Equal(0, st.NgoaiPhong, 6);
    }

    [Fact]
    public void GanCot_GivesDamageTakenReductionEvery24Points()
    {
        var st = CombatStats.Compute(new CombatStats(), new PotentialStats { GanCot = 47 }, Array.Empty<StatModifier>());
        Assert.Equal(0.01, st.GiamStPhaiChiuPct, 6);
        st = CombatStats.Compute(new CombatStats(), new PotentialStats { GanCot = 48 }, Array.Empty<StatModifier>());
        Assert.Equal(0.02, st.GiamStPhaiChiuPct, 6);
    }

    [Theory]
    // phái, tiềm năng, chỉ số, tổng mỗi điểm sau khi cộng dòng mặc định + chênh phái
    [InlineData("ngu_doc", StatKey.SucManh, StatKey.NgoaiCong, 0)]     // B2 12: z8t không cộng
    [InlineData("cai_bang", StatKey.SucManh, StatKey.NgoaiCong, 1)]    // B2 11
    [InlineData("duong_mon", StatKey.SucManh, StatKey.NgoaiCong, 1)]   // B2 9
    [InlineData("con_lon", StatKey.SucManh, StatKey.NgoaiCong, 2)]     // mặc định
    [InlineData("nga_my", StatKey.GanCot, StatKey.MaxHp, 40)]          // B2 5: B4 = 40
    [InlineData("con_lon", StatKey.GanCot, StatKey.MaxHp, 30)]
    [InlineData("thieu_lam", StatKey.GanCot, StatKey.NgoaiCong, 1)]    // B2 14
    [InlineData("cai_bang", StatKey.ThanPhap, StatKey.NgoaiCong, 2)]   // B2 11
    [InlineData("thuy_yen", StatKey.ThanPhap, StatKey.NgoaiCong, 1)]   // B2 16
    [InlineData("con_lon", StatKey.ThanPhap, StatKey.NoiKich, 1)]      // B2 15
    [InlineData("minh_giao", StatKey.ThanPhap, StatKey.NgoaiCong, 0)]  // B2 19
    [InlineData("vo_dang", StatKey.NoiCong, StatKey.MaxMp, 20)]        // B2 7: z8v +10
    [InlineData("con_lon", StatKey.NoiCong, StatKey.NoiKich, 2)]
    public void SectPotential_PerPointTotalsMatchJass(string sect, StatKey potential, StatKey stat, double perPoint)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var rules = SectPotentialRules.For(sect);
        double At(int pts)
        {
            var p = new PotentialStats();
            switch (potential)
            {
                case StatKey.SucManh: p.SucManh = pts; break;
                case StatKey.NoiCong: p.NoiCong = pts; break;
                case StatKey.ThanPhap: p.ThanPhap = pts; break;
                default: p.GanCot = pts; break;
            }
            var s = CombatStats.Compute(new CombatStats { MaxHp = 0, MaxMp = 0, NgoaiCong = 0, NoiKich = 0 }, p, Array.Empty<StatModifier>(), rules);
            return stat switch
            {
                StatKey.NgoaiCong => s.NgoaiCong, StatKey.NoiKich => s.NoiKich,
                StatKey.MaxHp => s.MaxHp, StatKey.MaxMp => s.MaxMp, _ => double.NaN
            };
        }
        Assert.Equal(perPoint * 100, At(100) - At(0), 6);
    }

    [Fact]
    public void MobStats_FollowLevelFormulas()
    {
        var creep = new CombatStats().WithJassMobStats(50, 0, isBoss: false, scaled: false);
        Assert.Equal(300, creep.NeTranh);
        Assert.Equal(200, creep.ChinhXac);
        Assert.Equal(50, creep.PhongThuBaoKich);
        Assert.Equal(0.12, creep.StunDurationReducePct, 6);   // 50/4 = 12 (chia nguyên)
        Assert.Equal(0.12, creep.GiamStBaoKichPct, 6);
        Assert.Equal(0, creep.StBaoKichPct);                   // không có E7 → zqF sàn 1,3

        var scaled = new CombatStats().WithJassMobStats(61, 2, isBoss: false, scaled: true);
        Assert.Equal(61 * 6 + 360, scaled.NeTranh);
        Assert.Equal(61 * 6 + 360, scaled.ChinhXac);
        Assert.Equal(61 + 50, scaled.PhongThuBaoKich);
        Assert.Equal((30 + 30) * 0.01, scaled.SlowDurationReducePct, 6);

        var boss = new CombatStats().WithJassMobStats(90, 8, isBoss: true, scaled: true, baseChuyenSinh: 8);
        Assert.Equal(0, boss.NeTranh);
        Assert.Equal(0, boss.BaoKich);
        Assert.Equal(120, boss.PhongThuBaoKich);
        Assert.Equal(0.15, boss.GiamStBaoKichPct, 6);

        // Phụ bản nâng boss bậc 2 lên bậc 5: chênh 3 bậc.
        var lifted = new CombatStats().WithJassMobStats(90, 5, isBoss: true, scaled: true, baseChuyenSinh: 2);
        Assert.Equal(600, lifted.NeTranh);
        Assert.Equal(600, lifted.ChinhXac);
        Assert.Equal(120, lifted.BaoKich);
        Assert.Equal(0.75, lifted.StBaoKichPct, 6);
        Assert.Equal(120, lifted.PhongThuBaoKich);
        Assert.Equal(0.3, lifted.GiamStBaoKichPct, 6);
    }

    [Theory]
    [InlineData(ControlStatus.Stun, 3.0, 0.5, 0, 2.0)]
    [InlineData(ControlStatus.Stun, 30.0, 0, 0, 10.0)]     // kẹp 10s
    [InlineData(ControlStatus.Seal, 8.0, 0, 0, 5.0)]       // kẹp 5s
    [InlineData(ControlStatus.Wounded, 8.0, 0, 0, 5.0)]
    [InlineData(ControlStatus.Root, 0.01, 0, 0, 0.1)]      // sàn 0,1s
    [InlineData(ControlStatus.Slow, 4.0, 0.38, 0, 2.8)]    // 28,98 → 28 phần 0,1s
    [InlineData(ControlStatus.Stun, 3.0, 0.5, 0.5, 1.5)]   // OH cộng vào mẫu
    [InlineData(ControlStatus.Confuse, 30.0, 0, 0.5, 19.8)] // hỗn loạn không kẹp; 20s → R2I(20/0,3)=66 nhịp zze
    public void ControlDuration_FollowsZzFormula(ControlStatus kind, double seconds, double own, double oh, double expected)
    {
        var st = new CombatStats { ControlDurationReducePct = oh };
        switch (kind)
        {
            case ControlStatus.Stun: st.StunDurationReducePct = own; break;
            case ControlStatus.Slow: st.SlowDurationReducePct = own; break;
            case ControlStatus.Root: st.RootDurationReducePct = own; break;
        }
        Assert.Equal(expected, ControlResistRules.Duration(seconds, kind, st), 6);
    }

    private static CombatEntity Victim(Action<CombatStats>? set = null, bool boss = false)
    {
        var e = new CombatEntity { Id = "v", IsBoss = boss, BaseStats = new CombatStats() };
        set?.Invoke(e.BaseStats);
        return e;
    }

    private static BuffDefinition Stun(double sec = 2) => new() { Id = "stun", IsDebuff = true, Duration = sec, Control = ControlStatus.Stun };

    [Fact]
    public void Control_FullImmunityIsImmune()
    {
        Assert.Null(ControlResistRules.Resolve(Victim(s => s.ControlImmunePct = 100, boss: true), Stun(), new FixedRandom(0.999)));
        Assert.Null(ControlResistRules.Resolve(Victim(s => s.ControlImmunePct = 100), Stun(), new Random(1)));
        Assert.Null(ControlResistRules.Resolve(Victim(s => s.SlowImmunePct = 100),
            new BuffDefinition { Id = "s", IsDebuff = true, Duration = 2, Control = ControlStatus.Slow }, new Random(1)));
        Assert.NotNull(ControlResistRules.Resolve(Victim(s => s.SlowImmunePct = 100), Stun(), new Random(1)));
    }

    [Theory]
    [InlineData(ControlStatus.Stun)]
    [InlineData(ControlStatus.Seal)]
    [InlineData(ControlStatus.Root)]
    [InlineData(ControlStatus.Slow)]
    [InlineData(ControlStatus.Wounded)]
    [InlineData(ControlStatus.Confuse)]
    public void Control_BossResistsExactlyNinetyPercent(ControlStatus kind)
    {
        var def = new BuffDefinition { Id = "cc", IsDebuff = true, Duration = 3, Control = kind };
        Assert.Null(ControlResistRules.Resolve(Victim(boss: true), def, new FixedRandom(0.8999)));
        var landed = ControlResistRules.Resolve(Victim(boss: true), def, new FixedRandom(0.9001));
        Assert.Equal(kind, landed!.Control);
        Assert.Equal(3.0, landed.Duration, 6);
    }

    /// <summary>Mọi lần lăn đều ra cùng một giá trị, để kiểm đúng ngưỡng tỉ lệ.</summary>
    internal sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
    }

    [Fact]
    public void Control_AlreadyUnderSameControlIsNotRefreshed()
    {
        var v = Victim();
        v.Buffs.Apply(Stun(5), "x");
        Assert.Null(ControlResistRules.Resolve(v, Stun(2), new Random(1)));
    }

    [Fact]
    public void Control_RateReductionCutsLandingChance()
    {
        // Tỉ lệ 100 / (1 + 0,5 Xz + 0,5 wm) = 50%.
        var v = Victim(s => { s.ControlRateReducePct = 0.5; s.StunRateReducePct = 0.5; });
        var rng = new Random(7);
        int landed = Enumerable.Range(0, 4000).Count(_ => ControlResistRules.Resolve(v, Stun(), rng) != null);
        Assert.InRange(landed, 1800, 2200);
    }

    [Fact]
    public void Control_ResistedSlowDropsBothAsloModifiers()
    {
        var slow = new BuffDefinition { Id = "slow_boss_zzT", IsDebuff = true, Duration = 2,
            Control = ControlStatus.Slow, Modifiers = new List<StatModifier> {
                new("slow_boss_zzT", StatKey.TocChayPct, -0.9), new("slow_boss_zzT", StatKey.TocDanhPct, -0.75) } };
        Assert.Null(ControlResistRules.Resolve(Victim(s => s.SlowImmunePct = 100), slow, new Random(1)));
        Assert.Null(ControlResistRules.Resolve(Victim(boss: true), slow, new Random(1)));
        Assert.Equal(2, ControlResistRules.Resolve(Victim(), slow, new Random(1))!.Modifiers.Count);
    }

    [Fact]
    public void Control_MissKeepsDamageOverTimeButDropsControl()
    {
        var dot = new BuffDefinition { Id = "burn_slow", IsDebuff = true, Duration = 3, Control = ControlStatus.Slow, TickDamage = 10, TickInterval = 1,
            Modifiers = new List<StatModifier> { new("burn_slow", StatKey.TocChayPct, -0.3) } };
        var r = ControlResistRules.Resolve(Victim(boss: true), dot, new Random(1));
        Assert.NotNull(r);
        Assert.Equal(ControlStatus.None, r!.Control);
        Assert.Empty(r.Modifiers);
        Assert.Equal(10, r.TickDamage);
    }

    [Fact]
    public void Control_CompoundDebuffDoesNotExtendRunningControl()
    {
        // Chậm + DoT, đích giảm thời gian chậm 0,38: lần hai không được kéo phần chậm lên 4 giây.
        var dot = new BuffDefinition { Id = "burn_slow", IsDebuff = true, Duration = 4, Control = ControlStatus.Slow, TickDamage = 10, TickInterval = 1 };
        var v = Victim(s => s.SlowDurationReducePct = 0.38);
        var first = ControlResistRules.Resolve(v, dot, new Random(1))!;
        v.Buffs.Apply(first, "x");
        Assert.Equal(2.8, v.Buffs.ActiveBuffs.Single().Remaining, 6);
        Assert.Null(ControlResistRules.Resolve(v, dot, new Random(1)));
    }

    [Fact]
    public void Control_MissedRollDoesNotBlockLaterControl()
    {
        var dot = new BuffDefinition { Id = "burn_stun", IsDebuff = true, Duration = 2, Control = ControlStatus.Stun, TickDamage = 10, TickInterval = 1, ControlRatePct = 0 };
        var v = Victim();
        var missed = ControlResistRules.Resolve(v, dot, new Random(1))!;
        Assert.Equal(ControlStatus.None, missed.Control);
        v.Buffs.Apply(missed, "x");
        dot.ControlRatePct = 100;
        var hit = ControlResistRules.Resolve(v, dot, new Random(1))!;
        v.Buffs.Apply(hit, "x");
        Assert.True((v.Buffs.GetActiveControl() & ControlStatus.Stun) != 0);
    }

    [Fact]
    public void NonControlDebuffPassesThrough()
    {
        var b = new BuffDefinition { Id = "x", IsDebuff = true, Duration = 3 };
        Assert.Same(b, ControlResistRules.Resolve(Victim(boss: true), b, new Random(1)));
    }

    [Fact]
    public void Damage_PhaDichAndVoCu_AreClampedAt200Pct()
    {
        var atk = new CombatStats { NgoaiCong = 100, PhaDichPct = 5.0, Element = ElementType.VoHe };
        var def = new CombatStats { NgoaiPhong = 0, VoCuPct = 5.0, Element = ElementType.VoHe };
        // Both clamped to 2.0: 100 * (1 + 2.0) / (1 + 2.0) = 100
        var res = DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1.0, false, dodgeRoll: 0.99, critRoll: 0.99);
        Assert.Equal(100.0, res.FinalDamage, 2);
    }

    [Fact]
    public void Damage_ReduceDmgOut_UsesDivisionNotSubtraction()
    {
        var atk = new CombatStats { NgoaiCong = 150, ReduceNgoaiDmgOutPct = 0.5, Element = ElementType.VoHe };
        var def = new CombatStats { NgoaiPhong = 0, Element = ElementType.VoHe };
        // zqV: 150 / (1 + 0.5) = 100 (NOT 150 * 0.5 = 75)
        var res = DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1.0, false, dodgeRoll: 0.99, critRoll: 0.99);
        Assert.Equal(100.0, res.FinalDamage, 2);
    }

    [Fact]
    public void Damage_Poison_UsesDivisionForKhangDocAndIgnoresElementMultiplier()
    {
        var atk = new CombatStats { DocSat = 200, Element = ElementType.Kim };
        var def = new CombatStats { KhangDocPct = 1.0, Element = ElementType.Moc };
        // zqi ur: 200 / (1 + 1.0) = 100, NO Kim>Moc 1.25x multiplier
        var res = DamageCalculator.Calculate(atk, def, DamageKind.Poison, 0, 0, false, dodgeRoll: 0.0, critRoll: 0.0);
        Assert.Equal(100.0, res.FinalDamage, 2);
        Assert.Equal(1.0, res.ElementMultiplier, 4);
    }

    [Fact]
    public void Damage_VoHeVsFiveElements_Is080()
    {
        Assert.Equal(0.80, DamageCalculator.GetElementMultiplier(ElementType.VoHe, ElementType.Kim), 4);
        Assert.Equal(0.80, DamageCalculator.GetElementMultiplier(ElementType.VoHe, ElementType.Hoa), 4);
        Assert.Equal(1.00, DamageCalculator.GetElementMultiplier(ElementType.VoHe, ElementType.VoHe), 4);
    }

    [Fact]
    public void Boss_ApplyBossAndBase_AppliesPhaDichVoCuAndBaseStats()
    {
        var b11 = new CombatStats();
        MobJassStats.ApplyBossBase(b11, accuracy: 120, dodge: 130, crit: 105, critDamage: 0.5, critDefense: 85, critDamageReduction: 0.11, baseChuyenSinh: 11, targetChuyenSinh: 11);
        Assert.Equal(120, b11.ChinhXac);
        Assert.Equal(130, b11.NeTranh);
        Assert.Equal(105, b11.BaoKich);
        Assert.Equal(0.55, b11.PhaDichPct, 6);               // 0.05 * 11
        Assert.Equal(0.06 * 11 + 0.05 + 0.05 + 0.10, b11.VoCuPct, 6); // 0.86
    }
}
