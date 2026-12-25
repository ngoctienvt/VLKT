using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Thưởng sát thương theo chỉ số của bị động phái (zVD, zVS, zxZ) và phụ hiệu Thiên Hạ Vô Cẩu (zc1).</summary>
public class SkillStatScalingTests
{
    private static CombatStats Stats(double thanPhap = 0, double maxMp = 0)
        => new() { ThanPhapTotal = thanPhap, MaxMp = maxMp };

    [Theory]
    // zVD: mỗi (50 − 2L) Thân pháp +1%, không trần.
    [InlineData(1, 480, 0.10)]   // 480 / 48 = 10
    [InlineData(1, 479, 0.09)]
    [InlineData(10, 600, 0.20)]  // 600 / 30 = 20
    public void VoDangButPhap_PerThanPhap(int level, double tp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "vdb_but_phap", PerStat = StatKey.ThanPhap, StepBase = 50, StepPerLevel = -2 };
        Assert.Equal(expected, def.ValueFor(level, Stats(thanPhap: tp)), 6);
    }

    [Theory]
    // zVS: mỗi 30 Thân pháp +1%, trần .24 + .02L.
    [InlineData(1, 600, 0.20)]
    [InlineData(1, 3000, 0.26)]
    [InlineData(10, 3000, 0.44)]
    public void HuyetDinhCong_CappedPerThanPhap(int level, double tp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "ndcs_huyet_dinh", PerStat = StatKey.ThanPhap, StepBase = 30, CapBase = 0.24, CapPerLevel = 0.02 };
        Assert.Equal(expected, def.ValueFor(level, Stats(thanPhap: tp)), 6);
    }

    [Theory]
    // zxZ: mỗi 700 nội lực tối đa +1%, trần .2 + .04L.
    [InlineData(1, 6999, 0.09)]
    [InlineData(1, 70000, 0.24)]
    [InlineData(10, 70000, 0.60)]
    public void ChanVuThatTiet_PerMaxMp(int level, double maxMp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "vdk_chan_vu", PerStat = StatKey.MaxMp, StepBase = 700, CapBase = 0.2, CapPerLevel = 0.04 };
        Assert.Equal(expected, def.ValueFor(level, Stats(maxMp: maxMp)), 6);
    }

    [Fact]
    public void FlatTagBonus_Unchanged()
    {
        var def = new TagDamageBonusDef { Tag = "loi", Base = 0.15, PerLevel = 0.02 };
        Assert.Equal(0.17, def.ValueFor(1, Stats(thanPhap: 9999)), 6);
    }

    [Theory]
    // zc1: ×(1 + floor(Thân pháp / 15) × 0.01), trần ×2.5. Anh hùng có sẵn 10 điểm mỗi tiềm năng.
    [InlineData(140, 2.0, 1.10)]   // 150 / 15 = 10
    [InlineData(5000, 1.0, 2.5)]
    public void ThienHaVoCau_ProcScalesWithThanPhap(int allocated, double baseMult, double expected)
    {
        var hero = new CombatEntity { IsPlayer = true };
        hero.Potentials.ThanPhap = allocated;
        var proc = new ProcDef { DamageMultiplier = baseMult, DamageStat = StatKey.ThanPhap, DamageStatStep = 15, DamageStatMultCap = 2.5 };
        Assert.Equal(baseMult * expected, proc.DamageMultFor(hero), 6);
    }

    [Fact]
    public void Content_PassivesCarryJassScaling()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var but = db.Skills["vo_dang_tg_03"].TagDamageBonus!;
        Assert.Equal(StatKey.ThanPhap, but.PerStat);
        Assert.Equal(50, but.StepBase); Assert.Equal(-2, but.StepPerLevel);
        foreach (var id in new[] { "vo_dang_tg_04", "vo_dang_tg_09", "vo_dang_tg_10", "vo_dang_tg_12", "vo_dang_tg_13" })
            Assert.Contains("vdb_but_phap", db.Skills[id].Tags);
        Assert.Equal(StatKey.MaxMp, db.Skills["vo_dang_12"].TagDamageBonus!.PerStat);
        Assert.Equal(0.24, db.Skills["ngu_doc_cs_12"].TagDamageBonus!.CapBase, 6);
        var proc = db.Skills["cai_bang_11"].Effects[0].Procs.Single(p => p.Name == "Thiên Hạ Vô Cẩu");
        Assert.Equal(15, proc.DamageStatStep); Assert.Equal(2.5, proc.DamageStatMultCap, 6);
    }
}

/// <summary>Chỉ số buff/bị động cộng theo tiềm năng: Vô Tướng Thần Công (znK), Nê Thu Công (zde).</summary>
public class PassiveModPerStatTests
{
    [Theory]
    // znK: Ngoại phòng = 7+3L + min(floor(Gân cốt/12), 30+5L).
    [InlineData(1, 240, 30)]   // 10 + 20
    [InlineData(1, 1200, 45)]  // 10 + trần 35
    [InlineData(10, 1200, 117)] // 37 + 80 (trần 80 → floor 100 bị chặn)
    public void VoTuong_NgoaiPhongPerGanCot(int level, double ganCot, double expected)
    {
        var m = new PassiveModDef { Stat = StatKey.NgoaiPhong, Base = 7, PerLevel = 3, PerStat = StatKey.GanCot, StepBase = 12, CapBase = 30, CapPerLevel = 5 };
        Assert.Equal(expected, m.ValueFor(level, new CombatStats { GanCotTotal = ganCot }), 6);
    }

    [Fact]
    public void NeThuCong_AddsThanPhapAsNeTranh()
    {
        var m = new PassiveModDef { Stat = StatKey.NeTranh, PerStat = StatKey.ThanPhap, StepBase = 1 };
        Assert.Equal(357, m.ValueFor(3, new CombatStats { ThanPhapTotal = 357 }), 6);
    }

    [Fact]
    public void LearnedPassive_PerStatModAppliesThroughEffectiveStats()
    {
        var sk = new SkillDefinition { Id = "p", IsPassive = true };
        sk.PassiveMods.Add(new PassiveModDef { Stat = StatKey.NgoaiPhong, PerStat = StatKey.GanCot, StepBase = 12, CapBase = 30, CapPerLevel = 5 });
        var hero = new CombatEntity { IsPlayer = true, SkillCatalog = new Dictionary<string, SkillDefinition> { ["p"] = sk } };
        hero.Potentials.GanCot = 230; // + 10 khởi đầu = 240 → 20
        double before = hero.GetEffectiveStats().NgoaiPhong;
        hero.SkillLevels["p"] = 1;
        Assert.Equal(before + 20, hero.GetEffectiveStats().NgoaiPhong, 6);
    }
}

/// <summary>zqd: DIB/DIO (Linh Động Quyết) và B00J (Kim Cang Bất Hoại, hào quang A021).</summary>
public class DamageTakenRulesTests
{
    private static CombatStats Atk() => new() { NgoaiCong = 1000 };

    [Fact]
    public void Block_RollUnderChance_ReducesByBlockPct()
    {
        var def = new CombatStats { NgoaiPhong = 0, BlockChancePct = 15, BlockPct = 0.48 };
        double plain = DamageCalculator.Calculate(Atk(), new CombatStats { NgoaiPhong = 0 }, DamageKind.Physical, 0, 1, false, 0.99, 0.99).FinalDamage;
        double hit = DamageCalculator.Calculate(Atk(), def, DamageKind.Physical, 0, 1, false, 0.99, 0.99, blockRoll: 0.14).FinalDamage;
        double miss = DamageCalculator.Calculate(Atk(), def, DamageKind.Physical, 0, 1, false, 0.99, 0.99, blockRoll: 0.15).FinalDamage;
        Assert.Equal(System.Math.Round(plain * 0.52, 2), hit, 2);
        Assert.Equal(plain, miss, 2);
    }

    [Fact]
    public void DamageTakenDiv_DividesByOnePlusPct()
    {
        double plain = DamageCalculator.Calculate(Atk(), new CombatStats(), DamageKind.Physical, 0, 1, false, 0.99, 0.99).FinalDamage;
        double kc = DamageCalculator.Calculate(Atk(), new CombatStats { DamageTakenDivPct = 0.39 }, DamageKind.Physical, 0, 1, false, 0.99, 0.99).FinalDamage;
        Assert.Equal(System.Math.Round(plain / 1.39, 2), kc, 2);
    }

    private static SkillDefinition KimCang() => new()
    {
        Id = "kc", IsPassive = true,
        Aura = new SkillAuraDef
        {
            Radius = 14.0625,
            Buff = new BuffDefinition
            {
                Id = "kim_cang_bat_hoai", Dispellable = false, Duration = 1e9, ScaledModsLevelSkillId = "kc",
                ScaledMods = { new PassiveModDef { Stat = StatKey.DamageTakenDivPct, PerStat = StatKey.NoiCong, StepBase = 15, PerStep = 0.01, CapBase = 0.09, CapPerLevel = 0.03 } }
            }
        }
    };

    [Fact]
    public void KimCang_AuraUsesWearerNoiCongAndOwnLevelCap()
    {
        var cat = new Dictionary<string, SkillDefinition> { ["kc"] = KimCang() };
        var monk = new CombatEntity { Id = "monk", IsPlayer = true, SkillCatalog = cat };
        monk.SkillLevels["kc"] = 10; monk.Potentials.NoiCong = 590;          // 600/15 = 40 → trần 39%
        var ally = new CombatEntity { Id = "ally", IsPlayer = true, X = 14, SkillCatalog = cat };
        ally.Potentials.NoiCong = 290;                                        // 300/15 = 20 → trần 9% (chưa học)
        var far = new CombatEntity { Id = "far", IsPlayer = true, X = 15, SkillCatalog = cat };
        var mob = new CombatEntity { Id = "mob", Team = 1, X = 1 };
        SkillAuraRules.Apply(new[] { monk, ally, far, mob });
        Assert.Equal(0.39, monk.GetEffectiveStats().DamageTakenDivPct, 6);
        Assert.Equal(0.09, ally.GetEffectiveStats().DamageTakenDivPct, 6);
        Assert.Equal(0, far.GetEffectiveStats().DamageTakenDivPct, 6);
        Assert.Equal(0, mob.GetEffectiveStats().DamageTakenDivPct, 6);
        ally.X = 20;
        SkillAuraRules.Apply(new[] { monk, ally, far, mob });
        Assert.Equal(0, ally.GetEffectiveStats().DamageTakenDivPct, 6);
    }

    [Fact]
    public void Content_KimCangAndLinhDong()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var aura = db.Skills["thieu_lam_tt_07"].Aura!;
        Assert.Equal(14.0625, aura.Radius, 6);
        Assert.Equal(StatKey.DamageTakenDivPct, aura.Buff.ScaledMods.Single().Stat);
        Assert.Contains(db.Skills["thuy_yen_ln_09"].PassiveMods, m => m.Stat == StatKey.BlockChancePct && m.Base == 5 && m.PerLevel == 1);
    }
}

public class PoisonTakenTests
{
    [Fact]
    public void PoisonTakenReduce_MultipliesOneMinusDsW_Cap99()
    {
        var atk = new CombatStats { DocSat = 1000 };
        double plain = DamageCalculator.Calculate(atk, new CombatStats(), DamageKind.Poison, 0, 1, false, 1, 1).FinalDamage;
        double cut = DamageCalculator.Calculate(atk, new CombatStats { PoisonTakenReducePct = 0.33 }, DamageKind.Poison, 0, 1, false, 1, 1).FinalDamage;
        double capped = DamageCalculator.Calculate(atk, new CombatStats { PoisonTakenReducePct = 5 }, DamageKind.Poison, 0, 1, false, 1, 1).FinalDamage;
        Assert.Equal(System.Math.Round(plain * 0.67, 2), cut, 2);
        Assert.Equal(System.Math.Max(1.0, System.Math.Round(plain * 0.01, 2)), capped, 2);
    }

    [Fact]
    public void Content_ThauThienHoanNhat_UsesFixedReduction()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var e = db.Skills["cai_bang_12"].Effects[0];
        Assert.Equal(0, e.DamageNegateBase);
        Assert.Contains(e.BuffMods, m => m.Stat == StatKey.MienDichPct && m.Base == 0.69 && m.PerLevel == 0.03);
        Assert.Contains(e.BuffMods, m => m.Stat == StatKey.PoisonTakenReducePct && m.Base == 0.3 && m.PerLevel == 0.03);
    }
}

public class PctOfStatBuffTests
{
    [Fact]
    public void ThienHoaDiemHuong_AddsFloorPctOfWearerNgoaiCong()
    {
        var ally = new CombatEntity { Id = "a", IsPlayer = true };
        double before = ally.GetEffectiveStats().NgoaiCong;
        var buff = new BuffDefinition { Id = "thd", Duration = 60, ScaledModsLevel = 10,
            ScaledMods = { new PassiveModDef { Stat = StatKey.NgoaiCong, Base = 0.1, PerLevel = 0.01, PctOfStat = true } } };
        ally.Buffs.Apply(buff, "caster");
        Assert.Equal(before + System.Math.Floor(0.2 * before), ally.GetEffectiveStats().NgoaiCong, 6);
    }

    [Fact]
    public void Content_ThienHoaDiemHuong()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var m = db.Skills["thuy_yen_11"].Effects[0].Buff!.ScaledMods.Single();
        Assert.True(m.PctOfStat); Assert.Equal(StatKey.NgoaiCong, m.Stat); Assert.Equal(0.1, m.Base, 6); Assert.Equal(0.01, m.PerLevel, 6);
    }
}

public class CamKhucDurationTests
{
    [Theory]
    [InlineData("nga_my_tg_02", 0, 14)]   // R2I(10 / .7)
    [InlineData("nga_my_tg_02", 10, 21)]  // R2I(15 / .7)
    [InlineData("nga_my_tg_06", 0, 6)]    // R2I(10 / 1.5)
    [InlineData("nga_my_tg_06", 1, 7)]    // R2I(10.5 / 1.5)
    [InlineData("nga_my_tg_12", 4, 12)]   // R2I(12 / 1)
    public void DuAm_ExtendsSongWaves(string songId, int duAmLevel, int expected)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var eff = db.Skills[songId].Effects.First(e => e.DurationWavesSeconds > 0);
        var hero = new CombatEntity { IsPlayer = true };
        if (duAmLevel > 0) hero.SkillLevels["nga_my_tg_07"] = duAmLevel;
        Assert.Equal(expected, eff.BaseWavesFor(hero, 1));
    }
}

public class ManaShieldTests
{
    private static CombatEntity Hero(int lv, double mp)
    {
        var h = new CombatEntity { Id = "h", IsPlayer = true };
        if (lv > 0) h.SkillLevels["vn"] = lv;
        h.CurrentMp = mp;
        h.Buffs.Apply(new BuffDefinition { Id = "vn", Duration = 1e9, ManaShieldAbsorbBase = 0.17, ManaShieldAbsorbPerLevel = 0.03,
            ManaShieldRatioBase = 2, ManaShieldRatioPerLevel = 1, ManaShieldLevelSkillId = "vn" }, "h");
        return h;
    }

    [Fact]
    public void AbsorbsPctAndSpendsManaPerRatio()
    {
        var h = Hero(10, 0); double max = h.GetEffectiveStats().MaxMp; h.CurrentMp = max;
        // L10: hút 47%, 1 nội lực / 12 sát thương. 1200 → hút 564, tốn 47.
        double left = ManaShieldRules.Apply(h, 1200);
        Assert.Equal(636, left, 6);
        Assert.Equal(max - 47, h.CurrentMp, 6);
    }

    [Fact]
    public void NoEffectAtOrBelow30PctMana()
    {
        var h = Hero(10, 0); double max = h.GetEffectiveStats().MaxMp; h.CurrentMp = max * 0.3;
        Assert.Equal(1000, ManaShieldRules.Apply(h, 1000), 6);
    }

    [Fact]
    public void Content_VoNgaAura()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var b = db.Skills["vo_dang_06"].Aura!.Buff;
        Assert.Equal(0.17, b.ManaShieldAbsorbBase, 6); Assert.Equal(1, b.ManaShieldRatioPerLevel, 6); Assert.Equal("vo_dang_06", b.ManaShieldLevelSkillId);
    }
}

public class ReactiveBuffTests
{
    [Fact]
    public void KhiHoaDuLong_OnAttackedAndOnThienKiepPhan_NoRefreshWhileActive()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        hero.SkillLevels["minh_giao_12"] = 5;
        double before = hero.GetEffectiveStats().VoCuPct;
        ReactiveBuffRules.OnCast(hero, "minh_giao_01");
        Assert.Equal(before, hero.GetEffectiveStats().VoCuPct, 6);
        var mob = new CombatEntity { Id = "m", Team = 1 };
        AttackedReactionRules.OnAttacked(mob, hero, new System.Random(1));
        Assert.Equal(before + 0.2, hero.GetEffectiveStats().VoCuPct, 6);
        var buff = hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "khi_hoa_du_long");
        Assert.Equal(5, buff.Def.Duration, 6);
        hero.Buffs.Tick(4.0);
        ReactiveBuffRules.OnCast(hero, "minh_giao_05");
        Assert.Equal(1, hero.Buffs.ActiveBuffs.Count(b => b.Def.Id == "khi_hoa_du_long"));
    }
}

public class TuyDiepTests
{
    [Theory]
    [InlineData(1.0, 1, 1.00)]
    [InlineData(0.8, 1, 1.20)]
    [InlineData(0.2, 1, 1.34)]   // trần .3+.04
    [InlineData(0.2, 10, 1.70)]
    public void TuyDiep_BuffScalesTaggedDamageByMissingHp(double hpFrac, int level, double expected)
    {
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = new Dictionary<string, SkillDefinition>() };
        double max = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = max * hpFrac;
        hero.Buffs.Apply(new BuffDefinition { Id = "td", Duration = 60, ScaledModsLevel = level,
            TagDamageBonus = new TagDamageBonusDef { Tag = "cbq_tuy_diep", PerMissingHp = true, CapBase = 0.3, CapPerLevel = 0.04 } }, "h");
        Assert.Equal(expected, hero.GetTagDamageMultiplier(new[] { "quyen", "cbq_tuy_diep" }), 6);
        Assert.Equal(1.0, hero.GetTagDamageMultiplier(new[] { "quyen" }), 6);
    }
}

public class LowHpReactionTests
{
    [Fact]
    public void TranLieuThuat_AttackedAtHalfHp_HealsTenPctPerSecondForLevelSeconds_ThenCooldown()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        hero.SkillLevels["duong_gia_ck_05"] = 3;
        double max = hero.GetEffectiveStats().MaxHp;
        var mob = new CombatEntity { Id = "m", Team = 1 };
        hero.CurrentHp = max * 0.51;
        AttackedReactionRules.OnAttacked(mob, hero, new System.Random(1));
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "tran_lieu_thuat");
        hero.CurrentHp = max * 0.2;
        AttackedReactionRules.OnAttacked(mob, hero, new System.Random(1));
        Assert.Equal(190 - 30, hero.SkillCooldowns["duong_gia_ck_05"], 6);
        for (int i = 0; i < 40; i++) hero.Tick(0.125); // 5 giây
        Assert.Equal(max * (0.2 + 3 * 0.1), hero.CurrentHp, 3);
        hero.CurrentHp = max * 0.2;
        AttackedReactionRules.OnAttacked(mob, hero, new System.Random(1));
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "tran_lieu_thuat");
    }

    [Fact]
    public void TucMenhQuyet_DamagedAtTwentyPct_NegatesAllDamageForLevelPlusOneSeconds()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        hero.SkillLevels["duong_gia_ck_12"] = 2;
        double max = hero.GetEffectiveStats().MaxHp;
        var rng = new System.Random(1);
        hero.CurrentHp = max * 0.21;
        Assert.Equal(100, DamageNegateRules.Apply(hero, 100, rng), 6);
        hero.CurrentHp = max * 0.2;
        Assert.Equal(0, DamageNegateRules.Apply(hero, 100, rng), 6);
        Assert.Equal(185 - 10, hero.SkillCooldowns["duong_gia_ck_12"], 6);
        Assert.Equal(3, hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "tuc_menh_quyet").Def.Duration, 6);
        hero.Buffs.Tick(3.01);
        Assert.Equal(100, DamageNegateRules.Apply(hero, 100, rng), 6);
    }
}

public class BasicAttackProcTests
{
    [Fact]
    public void ThaiAtTieuDieu_SwingProcsTenPlusTwoLPct_NotOnHit()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["vo_dang_tg_06"];
        Assert.Equal(30, skill.BasicAttackProc!.Chance(10), 6);
        Assert.Equal(1.75 + 0.75 * 10, skill.Effects[0].ScaleAt(10), 6);
        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 10);
        hero.SkillCatalog ??= new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var victim = targets[0];
        victim.X = 1; victim.Z = 0;
        int casts = 0;
        world.OnCast += r => { if (r.SkillId == skill.Id) casts++; };
        for (int i = 0; i < 1000; i++) world.OnHeroBasicAttackSwing(hero, victim);
        Assert.InRange(casts, 250, 350);
        world.OnHeroBasicAttackHit(hero, victim);
        Assert.InRange(casts, 250, 350);
    }

    [Fact]
    public void BachHoaTamKinh_CounterAttacksAttacker()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["thuy_yen_ln_04"];
        Assert.True(skill.BasicAttackProc!.WhenAttacked);
        Assert.Equal(28, skill.BasicAttackProc.Chance(10), 6);
        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 10);
        hero.SkillCatalog ??= new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var mob = targets[0];
        mob.X = 1; mob.Z = 0;
        int casts = 0;
        world.OnCast += r => { if (r.SkillId == skill.Id && r.TargetId == mob.Id) casts++; };
        for (int i = 0; i < 1000; i++) { mob.CurrentHp = 1e12; world.ReactToBasicAttack(mob, hero); }
        Assert.InRange(casts, 230, 330);
        world.OnHeroBasicAttackSwing(hero, mob);
        world.OnHeroBasicAttackHit(hero, mob);
        Assert.InRange(casts, 230, 330);
    }

    [Fact]
    public void LongTraoThu_EverySwingWhileBuffed_DelayedAoEOnly()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["thieu_lam_vt_12"];
        Assert.True(skill.IsProcOnlyEffect(1));
        Assert.False(skill.IsProcOnlyEffect(0));
        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 1);
        hero.SkillCatalog ??= new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var mob = targets[0];
        mob.X = 1; mob.Z = 0;
        var strikes = new List<double>();
        world.OnStrike += s => strikes.Add(world.Time);
        world.OnHeroBasicAttackSwing(hero, mob);
        for (int i = 0; i < 20; i++) world.Tick(1d / 32);
        Assert.Empty(strikes);
        hero.Buffs.Apply(skill.Effects[0].Buff!.CloneDefinition(), hero.Id);
        world.OnHeroBasicAttackSwing(hero, mob);
        for (int i = 0; i < 20; i++) world.Tick(1d / 32);
        Assert.Single(strikes);
        Assert.Equal(12d / 32 + 20d / 32, strikes[0], 6);
    }
}

public class AttackedNoKhiTests
{
    [Fact]
    public void TuKhi_AttackedRegainsOneOnlyWhenNonZero()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        hero.SkillLevels["thieu_lam_vt_06"] = 10;
        var mob = new CombatEntity { Id = "m", Team = 1 };
        var rng = new System.Random(3);
        hero.NoKhi = 0;
        for (int i = 0; i < 200; i++) AttackedReactionRules.OnAttacked(mob, hero, rng);
        Assert.Equal(0, hero.NoKhi);
        int gains = 0;
        for (int i = 0; i < 1000; i++)
        {
            hero.NoKhi = 1;
            AttackedReactionRules.OnAttacked(mob, hero, rng);
            gains += hero.NoKhi - 1;
        }
        Assert.InRange(gains, 210, 310); // 26%
        hero.NoKhi = hero.MaxNoKhi;
        for (int i = 0; i < 50; i++) AttackedReactionRules.OnAttacked(mob, hero, rng);
        Assert.Equal(hero.MaxNoKhi, hero.NoKhi);
    }
}

public class PoisonProcTests
{
    [Fact]
    public void NguDocAttackPoison_EachSwingAddsIndependentTwoTickDot()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["ngu_doc_03"];
        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 3);
        hero.SkillCatalog ??= new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        hero.Potentials.NoiCong = 100;
        hero.BaseStats.DocSat = 50;
        var mob = targets[0];
        world.OnHeroBasicAttackSwing(hero, mob);
        world.OnHeroBasicAttackSwing(hero, mob);
        var dots = mob.Buffs.ActiveBuffs.Where(b => b.Def.Id == "dot_ndth_doc_danh_thuong").ToList();
        Assert.Equal(2, dots.Count);
        Assert.All(dots, d => Assert.Equal((4 + 3) * (100 + JassCombatCurves.StartingPotential) + 50, d.Def.TickDamage, 6));
        Assert.All(dots, d => Assert.Equal(2, d.Def.Duration, 6));
    }

    [Fact]
    public void PhiSaTauThach_DotOnlyOnFirstVictimOfCast()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["ngu_doc_cs_06"];
        Assert.Contains("ndcs_huyet_dinh", skill.Tags);
        int procCasts = 0;
        for (int seed = 1; seed <= 30; seed++)
        {
            var (world, hero, targets) = CombatTestKit.Setup(skill, level: 10, seed: seed);
            hero.FreeCasting = true;
            targets[0].X = 4; targets[0].Z = 0;
            targets[1].X = 4.5; targets[1].Z = 0; // cùng vùng r=1.875m
            Assert.True(world.TryCast(hero, skill, targets[0], 4, 0, out _, out var err), err);
            CombatTestKit.Run(world, hero, targets, 1.0);
            int withDot = targets.Count(t => t.Buffs.ActiveBuffs.Any(b => b.Def.Id == "dot_ndcs_phi_sa"));
            Assert.InRange(withDot, 0, 1);
            procCasts += withDot;
        }
        Assert.InRange(procCasts, 1, 29);
    }
}

public class PeriodicSelfHealTests
{
    [Theory]
    [InlineData(1, 10.5)]
    [InlineData(10, 6.0)]
    public void TylnSlot12_HealsThreePctEveryTwentyTwoMinusLHalfSeconds(int level, double interval)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        hero.SkillLevels["thuy_yen_ln_12"] = level;
        double max = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = max * 0.5;
        int steps = (int)Math.Round((interval - 0.25) / 0.25);
        for (int i = 0; i < steps; i++) hero.Tick(0.25);
        Assert.Equal(max * 0.5, hero.CurrentHp, 3);
        hero.Tick(0.25);
        Assert.Equal(max * 0.53, hero.CurrentHp, 3);
    }
}

public class RecoveredSkillTests
{
    [Fact]
    public void LaHanQuyen_ThreeHitsInCircleFixedAheadOfCaster_CostsOneTuKhi()
    {
        var skill = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir).Skills["thieu_lam_vt_03"];
        Assert.Equal(1, skill.NoKhiCost);
        var e = skill.Effects[0];
        Assert.Equal(2.0, e.ScaleAt(1), 6);
        Assert.Equal(1.25, e.CenterForward, 6);
        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 1);
        hero.NoKhi = 1;
        var near = targets[0]; near.X = 2.5; near.Z = 0;     // cách tâm (1.25, 0) đúng 1.25m: trúng
        var far = targets[1]; far.X = 3.5; far.Z = 0;        // cách tâm 2.25m: trượt
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;
        Assert.True(world.TryCast(hero, skill, null, 10, 0, out _, out var err), err);
        CombatTestKit.Run(world, hero, targets, 1.0, 1d / 32);
        Assert.Equal(3, strikes.Count);
        Assert.All(strikes, s => Assert.Contains(s.Hits, h => h.VictimId == near.Id));
        Assert.All(strikes, s => Assert.DoesNotContain(s.Hits, h => h.VictimId == far.Id));
        Assert.Equal(0, hero.NoKhi);
    }

    [Fact]
    public void VongNguyetTamPhap_PassiveStats()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills };
        var before = hero.GetEffectiveStats();
        hero.SkillLevels["nga_my_tg_01"] = 1;
        var after = hero.GetEffectiveStats();
        Assert.Equal(300, after.MaxMp - before.MaxMp, 6);
        Assert.Equal(0.2, after.HieuLucThuocPct - before.HieuLucThuocPct, 6);
        Assert.Equal(20, after.NeTranh - before.NeTranh, 6);
        Assert.Contains("nga_my_tg_01", db.Sects.Values.SelectMany(s => s.Branches).SelectMany(b => b.SkillIds));
    }
}

public class DanceTests
{
    private static readonly SkillDefinition StunSkill = CombatTestKit.Skill("stun", new SkillEffectDef
    {
        Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.Single, TargetTeam = TargetTeam.Enemy,
        Buff = new BuffDefinition { Id = "st", IsDebuff = true, Duration = 1, Control = ControlStatus.Stun, ControlRatePct = 100 }
    });

    private static (CombatWorld world, CombatEntity hero, List<CombatEntity> dummies) Setup(params string[] ids)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var catalog = ids.ToDictionary(id => id, id => db.Skills[id]);
        catalog[StunSkill.Id] = StunSkill;
        var hero = CombatTestKit.Caster();
        foreach (var id in ids) hero.SkillLevels[id] = 1;
        var dummies = CombatTestKit.Grid();
        var all = new List<CombatEntity> { hero };
        all.AddRange(dummies);
        var world = new CombatWorld(catalog, new System.Random(5)) { EntitySource = () => all };
        foreach (var e in all) world.Register(e);
        return (world, hero, dummies);
    }

    [Fact]
    public void MongXa_FivePulsesFromOneSecond_ManaPerPulse_HealOnEnd_BlocksOtherDances()
    {
        var (world, hero, dummies) = Setup("thuy_yen_10", "thuy_yen_03");
        var skill = world.Catalog["thuy_yen_10"];
        var strikes = new List<double>();
        world.OnStrike += s => strikes.Add(world.Time);
        hero.CurrentHp = 50000;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        Assert.True(hero.IsDancing);
        double mpAfterCast = hero.CurrentMp;
        Assert.False(world.TryCast(hero, world.Catalog["thuy_yen_03"], null, 0, 0, out _, out _));
        CombatTestKit.Run(world, hero, dummies, 0.9, 1d / 32);
        Assert.Empty(strikes);
        CombatTestKit.Run(world, hero, dummies, 4.3, 1d / 32);
        Assert.Equal(5, strikes.Count);
        Assert.Equal(1.0, strikes[0], 1);
        Assert.Equal(mpAfterCast - 5 * 35, hero.CurrentMp, 3);
        Assert.False(hero.IsDancing);
        Assert.Equal(50000 + 0.3 * hero.GetEffectiveStats().MaxHp, hero.CurrentHp, 0);
    }

    [Fact]
    public void Dance_StunEndsDanceAndRemainingPulses_NoManaStillDances()
    {
        var (world, hero, dummies) = Setup("thuy_yen_03");
        var skill = world.Catalog["thuy_yen_03"];
        int strikes = 0;
        world.OnStrike += _ => strikes++;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        hero.CurrentMp = 10; // < 15: nhịp vẫn ra, không trừ nội lực
        CombatTestKit.Run(world, hero, dummies, 2.1, 1d / 32);
        Assert.Equal(2, strikes);
        Assert.Equal(10, hero.CurrentMp, 6);
        Assert.True(hero.IsDancing);
        var mob = dummies[0];
        mob.FreeCasting = true;
        Assert.True(world.TryMobCast(mob, StunSkill, hero));
        Assert.False(hero.IsDancing);
        CombatTestKit.Run(world, hero, dummies, 3, 1d / 32);
        Assert.Equal(2, strikes);
    }
}

public class ComboChainTests
{
    [Fact]
    public void ViDaQuyen_NeedsLaHanQuyenWindow_OpensAfterThreeTicks_LastsFourSeconds()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var lahan = db.Skills["thieu_lam_vt_03"];
        var vida = db.Skills["thieu_lam_vt_07"];
        Assert.Equal(new[] { "thieu_lam_vt_03", "thieu_lam_vt_05" }, vida.RequiresComboFrom);
        var catalog = new Dictionary<string, SkillDefinition> { [lahan.Id] = lahan, [vida.Id] = vida };
        var hero = CombatTestKit.Caster();
        hero.SkillLevels[lahan.Id] = 1; hero.SkillLevels[vida.Id] = 1;
        var dummies = CombatTestKit.Grid();
        var all = new List<CombatEntity> { hero };
        all.AddRange(dummies);
        var world = new CombatWorld(catalog, new System.Random(5)) { EntitySource = () => all };
        foreach (var e in all) world.Register(e);
        hero.NoKhi = 10;

        Assert.False(world.TryCast(hero, vida, null, 1, 0, out _, out var err));
        Assert.Equal("Cần phải phát động La Hán Quyền hoặc Ca Diệp Thối trước đó!", err);

        Assert.True(world.TryCast(hero, lahan, null, 1, 0, out _, out err), err);
        var w = hero.ComboWindows[lahan.Id];
        Assert.Equal(world.Time + 3d / 32, w.From, 6);
        Assert.Equal(world.Time + 3d / 32 + 4, w.Until, 6);
        Assert.False(world.TryCast(hero, vida, null, 1, 0, out _, out err));   // chưa đủ 3 tick
        CombatTestKit.Run(world, hero, dummies, 1.0, 1d / 32);
        Assert.True(world.TryCast(hero, vida, null, 1, 0, out _, out err), err);
        Assert.Equal(w, hero.ComboWindows[lahan.Id]);                           // dùng không tiêu cờ
        CombatTestKit.Run(world, hero, dummies, 3.5, 1d / 32);
        Assert.False(world.TryCast(hero, vida, null, 1, 0, out _, out err));
        Assert.Equal("Cần phải phát động La Hán Quyền hoặc Ca Diệp Thối trước đó!", err);
    }
}


public class MiscSectSkillTests
{
    private static SkillDefinition NoCast(SkillDefinition s) => new()
    {
        Id = s.Id, Name = s.Name, Hotkey = "Q", Slot = 3, Range = 100, Effects = s.Effects, NoKhiCost = s.NoKhiCost
    };

    [Fact]
    public void DaiTuDiChuong_ArmorRatioTimesTwo_CappedAtTwoPointFive()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = NoCast(db.Skills["thieu_lam_vt_11"]);
        for (int seed = 1; seed < 50; seed++)
        {
            var (world, hero, d) = CombatTestKit.Setup(skill, level: 1, seed: seed);
            hero.NoKhi = 10;
            var armored = d.First(x => x.Id == "front");
            armored.BaseStats.NgoaiPhong = 100;                 // tỉ lệ 1/(1+1) = .5 → ×(1 + 2×.5) = ×2
            var plain = d.First(x => x.Id == "left"); plain.X = 4; plain.Z = 1;
            var huge = d.First(x => x.Id == "right"); huge.X = 4; huge.Z = -1;
            huge.BaseStats.NgoaiPhong = 100000;                 // tỉ lệ ≈1 → 3 nhưng trần 2.5
            var hits = new Dictionary<string, HitEntry>();
            world.OnStrike += s => { foreach (var h in s.Hits) hits[h.VictimId] = h; };
            Assert.True(world.TryCast(hero, skill, null, 10, 0, out _, out var err), err);
            CombatTestKit.Run(world, hero, d, 2.0, 1d / 32);
            Assert.Equal(3, hits.Count);
            if (hits.Values.Any(h => h.IsCrit)) continue;        // bạo kích tối thiểu 5%: bỏ lượt có bạo
            double basis = hits[plain.Id].Damage;
            Assert.True(basis > 0);
            Assert.Equal(2.0, hits[armored.Id].Damage / basis, 3);
            Assert.Equal(2.5, hits[huge.Id].Damage / basis, 3);
            return;
        }
        Assert.Fail("không có lượt nào không bạo kích");
    }

    [Fact]
    public void NeThuCong_EveryThreeTicks_RollsToCleanseSlowStunSeal_NotRoot()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = NoCast(db.Skills["cai_bang_05"]);
        var (world, hero, d) = CombatTestKit.Setup(skill, level: 1);
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        var inst = hero.Buffs.ActiveBuffs.First(b => b.Def.Id == "ne_thu_cong");
        Assert.Equal(30, inst.Def.CleanseChancePct, 6);       // 25 + 5L
        Assert.Equal(3d / 32, inst.Def.TickInterval, 9);
        hero.Buffs.Apply(new BuffDefinition { Id = "st", IsDebuff = true, Duration = 10, Control = ControlStatus.Stun }, "x");
        hero.Buffs.Apply(new BuffDefinition { Id = "rt", IsDebuff = true, Duration = 10, Control = ControlStatus.Root }, "x");
        CombatTestKit.Run(world, hero, d, 2.0, 1d / 32);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "st");
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "rt");
    }

    [Fact]
    public void BuffProc_SelfBuffAndAreaStunAroundCaster()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var real = db.Skills["cai_bang_ty_12"].Effects[0].Procs[0];
        Assert.Equal(6.25, real.AreaBuffRadius, 6);
        Assert.Equal(3, real.AreaBuff!.Duration, 6);
        Assert.Equal(ControlStatus.Stun, real.AreaBuff.Control);
        var proc = new ProcDef { Name = "p", ChanceBase = 100, SelfBuff = real.SelfBuff, AreaBuff = real.AreaBuff, AreaBuffRadius = real.AreaBuffRadius };
        var skill = CombatTestKit.Skill("buffproc", new SkillEffectDef
        {
            Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.SelfCircle, TargetTeam = TargetTeam.Self, Radius = 0.1,
            Buff = new BuffDefinition { Id = "b", Duration = 10 }, Procs = new() { proc }
        });
        var (world, hero, d) = CombatTestKit.Setup(skill);
        hero.FreeCasting = true;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "tuy_diep_cuong_vu");
        Assert.Contains(d.First(x => x.Id == "front").Buffs.ActiveBuffs, b => b.Def.Control == ControlStatus.Stun);
        Assert.DoesNotContain(d.First(x => x.Id == "front_far").Buffs.ActiveBuffs, b => b.Def.Control == ControlStatus.Stun);
    }

    [Fact]
    public void CuuVyHoaTien_FixedDamageReductionTenPlusTenL()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var e = db.Skills["thuy_yen_ln_13"].Effects[0];
        Assert.Equal(0, e.DamageNegateBase);
        var m = e.BuffMods.Single(x => x.Stat == StatKey.MienDichPct);
        Assert.Equal(0.2, m.Base + m.PerLevel, 6);
    }
}

public class PassiveCycleTests
{
    [Fact]
    public void QuanTuCong_OnNineSecondsOffOneSecond()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var hero = new CombatEntity { Id = "h", IsPlayer = true, SkillCatalog = db.Skills, CurrentHp = 1, BaseStats = new CombatStats { MaxHp = 100 } };
        double off = hero.GetEffectiveStats().BaoKich;
        hero.SkillLevels["vo_dang_tg_14"] = 1;
        double on = hero.GetEffectiveStats().BaoKich;
        Assert.True(on - off >= 100);                       // 80 + 20L
        void Advance(double sec) { for (int i = 0; i < (int)Math.Round(sec * 32); i++) hero.Tick(1d / 32); }
        Advance(8.9);
        Assert.Equal(on, hero.GetEffectiveStats().BaoKich, 6);
        Advance(0.2);                                       // 9.1s: đang tắt
        Assert.Equal(off, hero.GetEffectiveStats().BaoKich, 6);
        Advance(1.0);                                       // 10.1s: bật lại
        Assert.Equal(on, hero.GetEffectiveStats().BaoKich, 6);
    }
}

public class KimChungTraoTests
{
    [Fact]
    public void Toggle_DrainsFourLManaPerSecond_ReflectsMelee_TurnsOffWhenOutOfMana()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["thieu_lam_04"];
        var (world, hero, d) = CombatTestKit.Setup(skill, level: 2);
        world.Sink.Difficulty = GameDifficulty.HiepKhach;   // phản đòn dùng hệ số thật
        hero.CurrentMp = 100;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        const string id = "buff_thieu_lam_kim_chung_trao";
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == id);
        double mp0 = hero.CurrentMp;
        for (int i = 0; i < 32; i++) hero.Tick(1d / 32);
        Assert.Equal(mp0 - 8, hero.CurrentMp, 6);             // 4L

        var near = d.First(x => x.Id == "front"); near.X = 4.5; near.Z = 0;   // trong 4.6875m
        var far = d.First(x => x.Id == "front_far");
        double gc = hero.GetEffectiveStats().GanCotTotal;
        world.ReactToBasicAttack(near, hero);
        world.ReactToBasicAttack(far, hero);
        Assert.Equal((30 + 12 * 2) * 0.6 * gc, 1_000_000 - near.CurrentHp, 6);
        Assert.Equal(1_000_000, far.CurrentHp, 6);

        hero.SkillCooldowns.Clear();
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out err), err);   // bấm lần nữa để tắt
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == id);

        hero.SkillCooldowns.Clear();
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out err), err);
        hero.CurrentMp = 8;                                    // không > 8 thì tắt
        for (int i = 0; i < 32; i++) hero.Tick(1d / 32);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == id);
    }
}

public class StealthTests
{
    [Fact]
    public void TanAnhLenh_InvisibleAfterFade_MobsIgnore_BrokenByAttackOrCast()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["minh_giao_tb_09"];
        var (world, hero, d) = CombatTestKit.Setup(skill);
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        Assert.False(hero.Buffs.IsStealthed);                 // còn đang mờ dần .6s
        for (int i = 0; i < 20; i++) hero.Tick(1d / 32);
        Assert.True(hero.Buffs.IsStealthed);

        var mob = CombatTestKit.Dummy("mob", 1, 0); mob.IsStaticDummy = false; mob.BaseStats.NgoaiCong = 500; mob.BaseStats.ChinhXac = 1e6;
        var ai = new MobAiController { AttackRange = 3 };
        for (int i = 0; i < 20; i++) ai.Update(mob, new[] { hero }, 0.05, new Random(1));
        Assert.Equal(100000, hero.CurrentHp, 6);              // quái không thấy để đánh

        world.OnHeroBasicAttackSwing(hero, d[0]);
        Assert.False(hero.Buffs.IsStealthed);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mgtb_tan_anh_lenh");
        for (int i = 0; i < 60; i++) ai.Update(mob, new[] { hero }, 0.05, new Random(1));
        Assert.True(hero.CurrentHp < 100000);                  // hiện hình: bị đánh
    }
}

public class PhongBinhLenhTests
{
    [Fact]
    public void SealsNormalMobsThreePlusPointTwoL_LocksBossSkillsTwoPlusL()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["minh_giao_tb_06"];
        var (world, hero, d) = CombatTestKit.Setup(skill, level: 5);
        var mob = d.First(x => x.Id == "front");
        var boss = d.First(x => x.Id == "diag"); boss.X = 4; boss.Z = 1; boss.IsBoss = true;
        boss.BaseStats.ControlImmunePct = 100; // không phụ thuộc 10% boss dính phong bế
        Assert.True(world.TryCast(hero, skill, null, 4, 0, out _, out var err), err);
        CombatTestKit.Run(world, hero, d, 0.1, 1d / 32);
        var seal = mob.Buffs.ActiveBuffs.Single(b => b.Def.Control == ControlStatus.Seal);
        Assert.Equal(4.0, seal.Def.Duration, 6);                      // 3 + .2×5
        Assert.DoesNotContain(boss.Buffs.ActiveBuffs, b => b.Def.Control == ControlStatus.Seal);
        var lk = boss.Buffs.ActiveBuffs.Single(b => b.Def.LocksBossSkills);
        Assert.Equal(7.0, lk.Def.Duration, 6);                        // 2 + 5
        var bossSkill = CombatTestKit.Skill("boss_instant", CombatTestKit.Dmg(SkillShape.SelfCircle));
        ((Dictionary<string, SkillDefinition>)world.Catalog)[bossSkill.Id] = bossSkill;
        boss.FreeCasting = true;
        Assert.False(world.TryMobCast(boss, bossSkill, hero));
        boss.Buffs.Remove(lk.Def.Id);
        Assert.True(world.TryMobCast(boss, bossSkill, hero));
    }
}

public class KhatThienThaoDiaTests
{
    [Fact]
    public void HealsElevenPctPerSecondWhileChanneling_MovingEndsIt()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["cai_bang_08"];
        var (world, hero, d) = CombatTestKit.Setup(skill, level: 1);
        hero.CurrentHp = 10000;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        Assert.True(world.IsChanneling(hero));
        CombatTestKit.Run(world, hero, d, 2.0 + 1d / 64, 1d / 32);
        double max = hero.GetEffectiveStats().MaxHp;
        Assert.Equal(10000 + 2 * 0.11 * max, hero.CurrentHp, 3);
        world.InterruptChannel(hero);                          // lệnh đi
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "khat_thien_thao_dia");
    }
}

public class CastHpLossTests
{
    [Fact]
    public void MinhKinhKhongHuyen_VictimLosesEightyTimesCasterPotentialsPerCast()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var real = db.Skills["minh_giao_tb_04"].Effects[0];
        Assert.True(real.ProcPerWave);
        var rp = real.Procs.Single();
        Assert.Equal(80, rp.TargetCastHpLossPotentialScale, 6);
        Assert.Equal(15, rp.TargetBuff!.Duration, 6);

        var eff = CombatTestKit.Dmg(SkillShape.SelfCircle, radius: 6);
        eff.ProcPerWave = true;
        eff.PreventProcRefresh = true;
        eff.Procs.Add(new ProcDef { Name = "mk", ChanceBase = 100, TargetCastHpLossPotentialScale = 80, TargetBuff = rp.TargetBuff });
        var skill = CombatTestKit.Skill("mk", eff);
        var (world, hero, d) = CombatTestKit.Setup(skill);
        hero.FreeCasting = true;
        Assert.True(world.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(world, hero, d, 0.2);
        var st = hero.GetEffectiveStats();
        double expected = 80 * (st.SucManhTotal + st.NoiCongTotal + st.GanCotTotal + st.ThanPhapTotal);
        var mob = d.First(x => x.Id == "front");
        Assert.Equal(expected, mob.Buffs.ActiveBuffs.Single(b => b.Def.CastHpLoss > 0).Def.CastHpLoss, 6);

        var mobSkill = CombatTestKit.Skill("mob_s", CombatTestKit.Dmg(SkillShape.SelfCircle));
        ((Dictionary<string, SkillDefinition>)world.Catalog)[mobSkill.Id] = mobSkill;
        mob.FreeCasting = true;
        double before = mob.CurrentHp;
        Assert.True(world.TryMobCast(mob, mobSkill, hero));
        Assert.Equal(before - expected, mob.CurrentHp, 6);
        mob.CurrentHp = 10;
        mob.SkillCooldowns.Clear();
        Assert.True(world.TryMobCast(mob, mobSkill, hero));
        Assert.Equal(1, mob.CurrentHp, 6);                     // không xuống dưới 1
    }
}

public class SkillItemCostTests
{
    [Fact]
    public void ArrowSkill_NeedsAndConsumesBaoTen()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["duong_gia_ck_10"];
        var (world, hero, d) = CombatTestKit.Setup(skill);
        hero.BaseStats.IsMounted = true;
        hero.Inventory = new Inventory();
        hero.Inventory.AddItem("orig_12_bao_ten", 5);
        Assert.False(world.TryCast(hero, skill, null, 4, 0, out _, out var err));
        Assert.Equal("Số lượng mũi tên không đủ!", err);
        hero.Inventory.AddItem("orig_12_bao_ten", 2);
        Assert.True(world.TryCast(hero, skill, null, 4, 0, out _, out err), err);
        Assert.Equal(1, hero.Inventory.CountOf("orig_12_bao_ten"));
    }

    [Fact]
    public void CoQuanTrap_ConsumedOnlyWhenChannelCompletes()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["duong_mon_05"];
        var (world, hero, d) = CombatTestKit.Setup(skill);
        hero.Inventory = new Inventory();
        hero.Inventory.AddItem("orig_13_co_quan", 2);
        Assert.True(world.TryCast(hero, skill, null, 3, 0, out _, out var err), err);
        world.InterruptChannel(hero);
        Assert.Equal(2, hero.Inventory.CountOf("orig_13_co_quan"));
        hero.SkillCooldowns.Clear();
        Assert.True(world.TryCast(hero, skill, null, 3, 0, out _, out err), err);
        CombatTestKit.Run(world, hero, d, 3.0);
        Assert.Equal(1, hero.Inventory.CountOf("orig_13_co_quan"));
    }

    [Fact]
    public void NguChuyenChi_SetsElementByLevel_RecastCycles_ForbidsAm()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["thieu_lam_tt_04"];
        var (world, hero, d) = CombatTestKit.Setup(skill, level: 7);   // 7 − 5 = 2 → Mộc, 60s
        var mob = d.First(x => x.Id == "front");
        Assert.True(world.TryCast(hero, skill, mob, 0, 0, out _, out var err), err);
        Assert.Equal(ElementType.Moc, mob.GetEffectiveStats().Element);
        var inst = mob.Buffs.ActiveBuffs.Single(b => b.Def.Id == "debuff_tltt_ngu_chuyen_chi");
        Assert.Equal(60, inst.Def.Duration, 6);
        CombatTestKit.Run(world, hero, d, 1.0);
        hero.SkillCooldowns.Clear();
        Assert.True(world.TryCast(hero, skill, mob, 0, 0, out _, out err), err);
        Assert.Equal(ElementType.Kim, mob.GetEffectiveStats().Element);   // zmi: Mộc → Kim
        Assert.True(mob.Buffs.ActiveBuffs.Single(b => b.Def.Id == "debuff_tltt_ngu_chuyen_chi").Remaining < 59.5);

        var am = d.First(x => x.Id == "back"); am.BaseStats.Element = ElementType.AmHe;
        hero.SkillCooldowns.Clear();
        Assert.False(world.TryCast(hero, skill, am, 0, 0, out _, out err));
        Assert.Equal("Ngũ Chuyển Chỉ không tác dụng lên thuộc tính Âm!", err);
    }
}
