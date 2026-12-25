using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đợt port 100% chiêu phái: số liệu đúng JASS cho các chỗ trước đây ghi "unmodeled".</summary>
public class PortFullSectBatchTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void ThieuLamVoTong_ProcBase_Includes_z8Q_Five()
    {
        // ysdc = WG + 7 + KP + OV, OV = z8Q(lk) luôn 5 → gốc 12.
        var procs = Db.Skills.Values.Where(s => s.Id.StartsWith("thieu_lam_vt_"))
            .SelectMany(s => s.Effects).SelectMany(e => e.Procs).Select(p => p.ChanceBase).ToList();
        Assert.NotEmpty(procs);
        Assert.Equal(12, procs.Count);   // Văn Thù Xuất Vân Thối khai báo hai hiệu lực chung một lần lăn
        Assert.All(procs, c => Assert.Equal(12, c, 9));
    }

    [Fact]
    public void DotTick_IsNegated_ByTucMenhStyleBuff()
    {
        var victim = CombatTestKit.Dummy("v", 0, 0);
        victim.Buffs.Apply(new BuffDefinition { Id = "neg", Duration = 5, DamageNegateChancePct = 100 }, "x");
        var sink = new CombatDamageSink { Roll = () => 0.5 };
        double hp = victim.CurrentHp;
        sink.ApplyDotTick("", victim, 50, "dot");
        Assert.Equal(hp, victim.CurrentHp, 9);

        var v2 = CombatTestKit.Dummy("v2", 0, 0);
        v2.Buffs.Apply(new BuffDefinition { Id = "half", Duration = 5, DamageHalveChancePct = 100 }, "x");
        double hp2 = v2.CurrentHp;
        sink.ApplyDotTick("", v2, 50, "dot");
        Assert.Equal(hp2 - 25, v2.CurrentHp, 9);
    }

    [Fact]
    public void TuyDiep_Tag_OnCaiBangDamageSkills()
    {
        Assert.Contains("cbq_tuy_diep", Db.Skills["cai_bang_14"].Tags);
        Assert.Contains("cbq_tuy_diep", Db.Skills["cai_bang_ty_03"].Tags);
    }

    [Fact]
    public void MinhGiaoThanhBinh03_QdScalesDamage()
    {
        var sk = Db.Skills["minh_giao_tb_03"];
        Assert.Equal(2.8, sk.Effects[0].StatScale, 9);
        Assert.Contains(sk.MatTich, m => m.Path == "Effects[0].StatScale" && m.Op == "mul");
    }

    [Fact]
    public void TLVT06_AttackedNoKhi_GetsQoWithCaoCap()
    {
        var sk = Db.Skills["thieu_lam_vt_06"];
        Assert.Equal(6, sk.AttackedNoKhi!.ChanceBase, 9);
        Assert.Contains(sk.MatTich, m => m.Path == "AttackedNoKhi.ChanceBase" && m.Op == "add" && m.CaoCap);
    }

    [Fact]
    public void PhongHoaThienDiep_IsEnemyAura_AroundCaster()
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thuy_yen"; hero.Branch = "linh_nu"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.SkillLevels["thuy_yen_ln_14"] = 3;
        var near = CombatTestKit.Dummy("near", 5, 0);
        var far = CombatTestKit.Dummy("far", 12, 0);
        var all = new List<CombatEntity> { hero, near, far };
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        var events = new List<BuffRecord>();
        w.OnBuff += events.Add;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_ln_14"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { near, far }, 0.6);
        Assert.Contains(near.Buffs.ActiveBuffs, b => b.Def.Id == "debuff_tyln_phong_hoa");
        Assert.DoesNotContain(far.Buffs.ActiveBuffs, b => b.Def.Id == "debuff_tyln_phong_hoa");
        Assert.Contains(near.Buffs.ActiveBuffs.Single(b => b.Def.Id == "debuff_tyln_phong_hoa").Def.Modifiers, m => m.Stat == StatKey.TocDanhPct && m.Value == -0.3);
        Assert.Contains(events, e => e.EntityId == "near" && e.BuffId == "debuff_tyln_phong_hoa" && e.Applied);
        // Ra khỏi vùng 600wc3: mất buff ngay sau ≤ 2 nhịp làm mới.
        near.X = 20;
        CombatTestKit.Run(w, hero, new[] { near, far }, 0.8);
        Assert.DoesNotContain(near.Buffs.ActiveBuffs, b => b.Def.Id == "debuff_tyln_phong_hoa");
        Assert.Contains(events, e => e.EntityId == "near" && e.BuffId == "debuff_tyln_phong_hoa" && !e.Applied);
    }

    [Fact]
    public void LinhDieuSkills_VWz_ScaleWithSlot14Level()
    {
        foreach (var id in new[] { "thuy_yen_ln_03", "thuy_yen_ln_04", "thuy_yen_ln_07", "thuy_yen_ln_10", "thuy_yen_ln_11" })
        {
            var e = Db.Skills[id].Effects[0];
            Assert.Equal("debuff_tyln_phong_hoa", e.BonusVsTargetBuff);
            Assert.Equal(1.1, e.BonusVsTargetBuffMult, 9);
            Assert.Equal(0.02, e.BonusVsTargetBuffMultPerLevel, 9);
            Assert.Equal("thuy_yen_ln_14", e.BonusVsTargetBuffLevelSkill);
        }
        // Đòn thử: cùng mục tiêu, có B043 thì ×(1.1 + .02 × 5).
        double Hit(bool marked)
        {
            var sk = CombatTestKit.Skill("t", new SkillEffectDef
            {
                Kind = SkillEffectKind.Damage, Shape = SkillShape.Single, DamageKind = DamageKind.Internal, StatScale = 1, IgnoreDodge = true,
                BonusVsTargetBuff = "debuff_tyln_phong_hoa", BonusVsTargetBuffMult = 1.1, BonusVsTargetBuffMultPerLevel = 0.02,
                BonusVsTargetBuffLevelSkill = "thuy_yen_ln_14",
            });
            var hero = CombatTestKit.Caster();
            hero.SkillLevels["thuy_yen_ln_14"] = 5; hero.SkillLevels["t"] = 1; hero.FreeCasting = true;
            hero.BaseStats.BaoKich = -1e9;
            var v = CombatTestKit.Dummy("v", 1, 0);
            if (marked) v.Buffs.Apply(new BuffDefinition { Id = "debuff_tyln_phong_hoa", Duration = 5 }, hero.Id);
            var all = new List<CombatEntity> { hero, v };
            var w = new CombatWorld(new Dictionary<string, SkillDefinition> { ["t"] = sk }, new Random(2)) { EntitySource = () => all };
            w.Register(hero); w.Register(v);
            double hp = v.CurrentHp;
            Assert.True(w.TryCast(hero, sk, v, 1, 0, out _, out var err), err);
            CombatTestKit.Run(w, hero, new[] { v }, 0.3);
            return hp - v.CurrentHp;
        }
        Assert.Equal(1.2, Hit(true) / Hit(false), 6);
    }

    private static MatTichMods Gates(params (string k, double v)[] g)
        => new MatTichMods().WithGates(g.Select(x => new KeyValuePair<string, double>(x.k, x.v)));

    [Fact]
    public void XaThanThanhPhat_Nx30_FollowsWithDatMa_AtLevelThreeNx()
    {
        var bare = MatTichSkillMods.Apply(Db.Skills["thieu_lam_06"], Gates(), () => 0);
        Assert.False(bare.Effects[2].Enabled);
        Assert.False(bare.Effects[3].Enabled);
        var sk = MatTichSkillMods.Apply(Db.Skills["thieu_lam_06"], Gates(("Nx30", 2)), () => 0);
        Assert.True(sk.Effects[2].Enabled && sk.Effects[3].Enabled);
        Assert.Equal(5.6 + 2.4 * 6, sk.Effects[2].StatScale, 9);
        Assert.Equal(10.5 + 4.5 * 6, sk.Effects[3].StatScale, 9);
        Assert.True(sk.Effects[2].AfterDash);
        Assert.Equal(200 / 64.0, sk.Effects[2].DashForwardOffset, 9);
        Assert.Equal(0.35 + 0.40625, sk.Effects[3].Delay, 9);
        Assert.Equal("thieu_lam_11", sk.Effects[2].Procs[0].ChanceLevelSkillId);
        Assert.Equal(sk.Effects[2].SharedProcKey, sk.Effects[3].SharedProcKey);
        Assert.Equal(Db.Skills["thieu_lam_11"].Effects[0].SharedProcKey, Db.Skills["thieu_lam_11"].Effects[1].SharedProcKey);
    }

    [Fact]
    public void TamCo_Nx30_BoostsDocCoAndThiCo()
    {
        var doc = MatTichSkillMods.Apply(Db.Skills["ngu_doc_cs_03"], Gates(("Nx30", 5)), () => 0).Effects[1];
        Assert.Equal("tam_co", doc.BonusVsTargetBuff);
        Assert.Equal(1.2, doc.BonusVsTargetBuffMult, 9);
        Assert.Equal(1.0, Db.Skills["ngu_doc_cs_03"].Effects[1].BonusVsTargetBuffMult, 9);
        var thi = MatTichSkillMods.Apply(Db.Skills["ngu_doc_cs_07"], Gates(("Nx30", 5)), () => 0).Effects[0];
        Assert.Equal(1.2, thi.BonusVsTargetBuffMult, 9);
    }

    [Fact]
    public void TheVanTung_StacksDodgePerHit_ForVoDangTucGia()
    {
        var hero = CombatTestKit.Caster();
        hero.IsPlayer = true; hero.SectId = "vo_dang"; hero.Branch = "tuc_gia";
        hero.BaseStats.NeTranh = 1000;
        hero.MatTich = Gates(("Nx15", 5));
        double ne0 = hero.GetEffectiveStats().NeTranh;
        TheVanTungRules.OnDamaged(hero);
        double add1 = Math.Truncate(0.05 * ne0);
        Assert.Equal(ne0 + add1, hero.GetEffectiveStats().NeTranh, 9);
        TheVanTungRules.OnDamaged(hero);
        Assert.Equal(ne0 + add1 + Math.Truncate(0.05 * (ne0 + add1)), hero.GetEffectiveStats().NeTranh, 9);
        hero.Tick(5.01);
        Assert.Equal(ne0, hero.GetEffectiveStats().NeTranh, 9);
        var other = CombatTestKit.Caster();
        other.IsPlayer = true; other.SectId = "vo_dang"; other.Branch = "dao_gia"; other.MatTich = Gates(("Nx15", 5));
        TheVanTungRules.OnDamaged(other);
        Assert.Empty(other.Buffs.ActiveBuffs);
    }

    [Fact]
    public void ThanhChien_Nx15_CritDamageWhileNoKhiAtLeastThree()
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "minh_giao"; hero.Branch = "thanh_chien"; hero.MatTich = Gates(("Nx15", 4));
        double baseCd = hero.GetEffectiveStats().StBaoKichPct;
        hero.AddNoKhi(2);
        Assert.Equal(baseCd, hero.GetEffectiveStats().StBaoKichPct, 9);
        hero.AddNoKhi(1);
        Assert.Equal(baseCd + 0.24, hero.GetEffectiveStats().StBaoKichPct, 9);
    }

    [Theory]
    [InlineData("cai_bang_11", 0)] [InlineData("cai_bang_ty_14", 1)] [InlineData("con_lon_05", 0)]
    [InlineData("duong_gia_ck_08", 0)] [InlineData("duong_gia_09", 0)] [InlineData("duong_mon_12", 0)]
    [InlineData("minh_giao_07", 0)] [InlineData("nga_my_tg_02", 0)] [InlineData("thieu_lam_vt_03", 0)]
    [InlineData("thieu_lam_vt_12", 1)] [InlineData("thieu_lam_06", 0)] [InlineData("vo_dang_tg_02", 0)]
    public void FzSkills_DealVoHeDamage(string id, int eff)
    {
        // bIfx8 chỉ đổi DAMAGE_TYPE_NORMAL sang hệ người đánh; VrK(..., fZ) giữ DAMAGE_TYPE_UNKNOWN → zqi Vô hệ.
        Assert.Equal(ElementType.VoHe, Db.Skills[id].Effects[eff].Element);
    }

    [Fact]
    public void FzSkills_KeepCasterElementWhereJassUsesIt()
    {
        // Xả Thân: chỉ đòn lướt hVzv là fZ; thức Đạt Ma theo sau (zcv) dùng z8c.
        Assert.Null(Db.Skills["thieu_lam_06"].Effects[2].Element);
        Assert.Equal(ElementType.VoHe, Db.Skills["ngu_doc_05"].Effects[0].PetDetonate!.Element);
        Assert.Equal(DamageKind.Poison, Db.Skills["ngu_doc_05"].Effects[0].DamageKind);
    }

    [Fact]
    public void VoHeStrike_IsPointEightVsFiveElements()
    {
        var atk = new CombatStats { Element = ElementType.VoHe };
        var def = new CombatStats { Element = ElementType.Moc };
        Assert.Equal(0.8, DamageCalculator.GetElementMultiplier(atk.Element, def.Element), 9);
        Assert.Equal(1.25, DamageCalculator.GetElementMultiplier(ElementType.Kim, ElementType.Moc), 9);
    }

    [Fact]
    public void ThatBaoQuyen_LastsUntilTuKhiEmpty_AndSwingsHitAfterTenFlaj()
    {
        var skill = Db.Skills["thieu_lam_vt_02"];
        var buff = skill.Effects[0].Buff!;
        Assert.True(buff.EndsWhenNoKhiZero);
        Assert.False(buff.Dispellable);
        int pi = skill.BasicAttackProc!.EffectIndices.Single();
        var hitEff = skill.Effects[pi];
        Assert.Equal(ElementType.VoHe, hitEff.Element);
        Assert.Equal(0.7, hitEff.StatScale, 9);
        Assert.Equal(0.3, hitEff.StatScalePerLevel, 9);
        Assert.Equal(10 / 32.0, hitEff.Delay, 9);

        var (world, hero, targets) = CombatTestKit.Setup(skill, level: 1);
        hero.SkillCatalog ??= new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var mob = targets[0];
        mob.X = 1; mob.Z = 0;
        hero.AddNoKhi(1);
        hero.Buffs.Apply(buff.CloneDefinition(), hero.Id);
        hero.Tick(60);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == buff.Id);
        var strikes = new List<double>();
        world.OnStrike += s => strikes.Add(world.Time);
        world.OnHeroBasicAttackSwing(hero, mob);
        for (int i = 0; i < 12; i++) world.Tick(1d / 32);
        Assert.Single(strikes);
        Assert.Equal(10d / 32, strikes[0], 6);
        hero.AddNoKhi(-hero.NoKhi);
        hero.Tick(1d / 32);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == buff.Id);
    }

    [Fact]
    public void JianghuBasicAttackBonus_IsVoHe() => Assert.Equal(ElementType.VoHe, JianghuTomeRules.BasicAttackElement);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PhongCo_Xg_ChasesUnitNearAimPoint(bool steer)
    {
        var real = MatTichSkillMods.Apply(Db.Skills["ngu_doc_cs_04"], Gates(("Xg", 1)), () => 0).Effects[0];
        Assert.True(real.SteerToAimTarget);
        Assert.False(Db.Skills["ngu_doc_cs_04"].Effects[0].SteerToAimTarget);
        Assert.Equal(4, real.TravelSpeed, 9);
        var eff = new SkillEffectDef
        {
            Kind = SkillEffectKind.Projectile, Shape = SkillShape.Line, DamageKind = DamageKind.Internal, StatScale = 1,
            SampleMissileDisc = true, TravelSpeed = 4, Length = 690 / 64.0, MissileStartOffset = 50 / 64.0, LineWidth = 240 / 64.0,
            Delay = 1 / 32.0, SteerToAimTarget = steer,
        };
        var sk = CombatTestKit.Skill("phong_co", eff);
        var (w, hero, d) = CombatTestKit.Setup(sk);
        var mob = d[0];
        mob.X = 4; mob.Z = 0;
        w.EntitySource = () => new[] { hero, mob };
        var hits = new List<string>();
        w.OnStrike += r => hits.AddRange(r.Hits.Select(h => h.VictimId));
        Assert.True(w.TryCast(hero, sk, null, 4, 0, out _, out var err), err);
        w.Tick(1 / 32.0);
        mob.Z = 5;   // né sang ngang ngay khi đạn bay
        for (int i = 0; i < 300; i++) w.Tick(1 / 32.0);
        if (steer) Assert.Contains(mob.Id, hits);
        else Assert.DoesNotContain(mob.Id, hits);
        Assert.Equal(0, w.PendingCount);
    }

    [Fact]
    public void LienHoaTamKinh_CasterGainsKpFromEachXgReceiver()
    {
        var sk = Db.Skills["nga_my_07"];
        Assert.Equal(0.15, sk.Effects[0].CasterKpPerReceiverXg, 9);
        var (w, hero, d) = CombatTestKit.Setup(sk, level: 1);
        hero.SkillCatalog = new Dictionary<string, SkillDefinition> { [sk.Id] = sk };
        hero.FreeCasting = true;
        var ally = CombatTestKit.Caster(1, 0);
        ally.Id = "ally";
        ally.BaseStats.SectGearSpecial = 2;
        w.EntitySource = () => new[] { hero, ally };
        w.Register(ally);
        double kp0 = hero.GetEffectiveStats().TiLePhatDongPhuPct;
        Assert.True(w.TryCast(hero, sk, null, 0, 0, out _, out var err), err);
        for (int i = 0; i < 64; i++) { hero.Tick(1 / 32.0); w.Tick(1 / 32.0); }
        Assert.Equal(kp0 + 0.3, hero.GetEffectiveStats().TiLePhatDongPhuPct, 9);
        Assert.Equal(0, ally.GetEffectiveStats().TiLePhatDongPhuPct, 9);
    }
}
