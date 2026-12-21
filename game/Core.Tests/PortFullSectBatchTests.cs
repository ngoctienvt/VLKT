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
        Assert.Equal(11, procs.Count);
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
}
