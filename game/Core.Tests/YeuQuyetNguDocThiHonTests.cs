using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Ngũ Độc Thi Hồn (B2 = 12): yếu quyết trong hàm chiêu và thú (cao cấp: c2 = 5).</summary>
public class YeuQuyetNguDocThiHonTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, 12);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(MatTichMods m)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "thi_hon"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.SkillLevels["ngu_doc_01"] = 1; hero.SkillLevels["ngu_doc_02"] = 1;
        hero.Potentials.ThanPhap = 500;
        hero.SkillCatalog = Db.Skills;
        hero.MatTich = m;
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(3)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        w.Register(hero);
        return (w, hero, all);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, double x = 0, double z = 0)
    {
        hero.SkillCooldowns.Clear();
        Assert.True(w.TryCast(hero, Db.Skills[id], null, x, z, out _, out var err), err);
    }

    private static CombatEntity Raise(CombatWorld w, CombatEntity hero, List<CombatEntity> all)
    {
        w.AddCorpse(hero, CuongThiData.ByTier(1)!, 2, 0);
        Cast(w, hero, "ngu_doc_02", 2, 0);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.0);
        return w.PetOf(hero, "cuong_thi")!;
    }

    [Fact]
    public void NguThiThuat_PetStats_FromSlot2And6()
    {
        var m = Equip((1, true), (5, false));                           // ô 2 cao cấp: qd/qo; ô 6 W9 qd
        var (w, hero, all) = World(m);
        var pet = Raise(w, hero, all);
        Assert.Equal(Math.Floor(50000 * (1 + m.Qd(2) * 0.01)), pet.BaseStats.MaxHp, 6);
        Assert.Equal(Math.Floor(300 * (1 + m.Qo(2) * 0.01)), pet.BaseStats.NgoaiCong, 6);
        Assert.Equal(30 * (1 + m.Qd(6) * 0.01), pet.BaseStats.NgoaiPhong, 6);
        Assert.Equal(30, m.Qd(2));
        Assert.Equal(30, m.Qo(2));
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((4, true), (6, true), (10, true), (12, true));      // ô 5, 7, 11, 13 cao cấp
        var s5 = MatTichSkillMods.Apply(Db.Skills["ngu_doc_05"], m, () => 0);
        Assert.Equal(16, s5.Effects[0].Duration, 9);
        Assert.Equal(16, s5.Effects[0].Waves);
        Assert.Equal(5 * 1.35, s5.Effects[0].StatScale, 9);
        var s7 = MatTichSkillMods.Apply(Db.Skills["ngu_doc_07"], m, () => 0);
        Assert.Equal(7 + 18, s7.Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(2.8 * 1.35, s7.Effects[1].StatScale, 9);
        var s11 = MatTichSkillMods.Apply(Db.Skills["ngu_doc_11"], m, () => 0);
        var b11 = s11.Effects[0].Buff!;
        Assert.Equal(100, b11.Modifiers.Single(x => x.Stat == StatKey.ConfuseImmunePct).Value, 9);
        Assert.Equal(100, b11.Modifiers.Single(x => x.Stat == StatKey.SealImmunePct).Value, 9);
        Assert.Equal(1, b11.Modifiers.Single(x => x.Stat == StatKey.KnockbackResistPct).Value, 9);
        Assert.Equal(16, b11.DamageNegateChancePct, 9);
        var s13 = MatTichSkillMods.Apply(Db.Skills["ngu_doc_13"], m, () => 0);
        Assert.Equal(1.6, s13.Effects[0].SummonPet!.AttackMult, 9);
        Assert.Equal(1, Db.Skills["ngu_doc_13"].Effects[0].SummonPet!.AttackMult, 9);
    }

    [Fact]
    public void TaLinhDaiPhap_OanHon_HpAttackAndPoisonOncePer5s()
    {
        var m = Equip((9, true));                                         // ô 10: qd 30, qo 45
        var (w, hero, all) = World(m);
        hero.SkillLevels["ngu_doc_10"] = 3;
        hero.Potentials.NoiCong = 90;
        Cast(w, hero, "ngu_doc_10");
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 1.6);
        var oh = w.PetOf(hero, "cuong_thi")!;
        Assert.Equal("n003", oh.UnitTypeId);
        Assert.Equal(Math.Floor((500000 + 40000 * 3) * 1.3), oh.GetEffectiveStats().MaxHp, 6);
        Assert.Equal(1.3, oh.PetAttackMult, 9);
        Assert.Equal(90, oh.GetEffectiveStats().ControlImmunePct, 9);
        var a = CombatTestKit.Dummy("a", oh.X, oh.Z + 1); all.Add(a); w.Register(a);
        w.OnPetAttack(oh, a);
        CombatTestKit.Run(w, hero, new[] { a, oh }, 0.7, 0.01);
        var dot = a.Buffs.ActiveBuffs.Single(x => x.Def.Id == "dot_pet_attack_n003");
        double ni = hero.Potentials.NoiCong + JassCombatCurves.StartingPotential;
        Assert.Equal((30 + 3 * 45) * ni + hero.GetEffectiveStats().DocSat, dot.Def.TickDamage, 6);
        Assert.Equal(5, dot.Def.Duration);
        CombatTestKit.Run(w, hero, new[] { a, oh }, 1.0, 0.01);
        w.OnPetAttack(oh, a);                                             // trong 5s: không thêm độc
        CombatTestKit.Run(w, hero, new[] { a, oh }, 0.7, 0.01);
        Assert.Single(a.Buffs.ActiveBuffs, x => x.Def.Id == "dot_pet_attack_n003");
    }

    [Fact]
    public void AmTaHapHonKhi_UoRestoresMp_W9AddsArmor()
    {
        var m = Equip((7, true));                                         // ô 8: qd 60, qo 6
        var (w, hero, all) = World(m);
        hero.SkillLevels["ngu_doc_08"] = 1;                               // w = .03 + .06
        var pet = Raise(w, hero, all);
        double armor = hero.GetEffectiveStats().NgoaiPhong;
        hero.CurrentMp = 0;
        Cast(w, hero, "ngu_doc_08");
        CombatTestKit.Run(w, hero, new[] { pet }, 1.02, 0.01);
        Assert.Equal(50000 - 0.09 * 50000, pet.CurrentHp, 6);
        Assert.Equal(0.09 * hero.GetEffectiveStats().MaxMp, hero.CurrentMp, 6);
        Assert.Equal(armor + Math.Floor(0.6 * armor), hero.GetEffectiveStats().NgoaiPhong, 6);
    }

    [Fact]
    public void ThoiThiTaKhi_HealsPetOnApply_AndEvery2s()
    {
        var m = Equip((8, true));                                         // ô 9: qd 35, qo 6
        var (w, hero, all) = World(m);
        hero.SkillLevels["ngu_doc_09"] = 1;
        var pet = Raise(w, hero, all);
        pet.CurrentHp = 10000;
        Cast(w, hero, "ngu_doc_09");
        CombatTestKit.Run(w, hero, new[] { pet }, 2.05, 0.01);
        Assert.Equal(10000 + 0.35 * 50000, pet.CurrentHp, 6);
        CombatTestKit.Run(w, hero, new[] { pet }, 2.0, 0.01);
        Assert.Equal(10000 + 0.35 * 50000 + 0.06 * 50000, pet.CurrentHp, 6);
    }

    [Fact]
    public void ThiLietMaCong_UoGivesPetOwnerAttack_NotOanHon()
    {
        var m = Equip((11, true));                                        // ô 12: qo 70
        var (w, hero, all) = World(m);
        hero.SkillLevels["ngu_doc_12"] = 1;
        var pet = Raise(w, hero, all);
        Cast(w, hero, "ngu_doc_12");
        CombatTestKit.Run(w, hero, new[] { pet }, 2.1, 0.01);
        var b = pet.Buffs.ActiveBuffs.Single(x => x.Def.Id == "thi_liet_ma_cong");
        Assert.Equal(Math.Floor(0.7 * hero.GetEffectiveStats().NgoaiCong), b.Def.Modifiers.Single(x => x.Source == "thi_liet_ma_cong:owner").Value, 6);
        Assert.Contains("n003", Db.Skills["ngu_doc_12"].Effects[0].PetBuffOwnerAttackExcludeUnits);
    }

    [Fact]
    public void DanHonMark_MultipliesPetHitsAndDots_OnlyWithCaoCapSlot4()
    {
        var m = Equip((3, true));                                         // ô 4 cao cấp
        var (w, hero, all) = World(m);
        var a = CombatTestKit.Dummy("a", 3, 0); all.Add(a); w.Register(a);
        var b = CombatTestKit.Dummy("b", 5, 0); all.Add(b); w.Register(b);
        Assert.True(m.UO(4));
        Assert.Equal(1.0, CombatWorld.DanHonMult(hero, a), 9);
        w.SetDanHonMark(hero, a);
        Assert.Same(a, w.DanHonTarget(hero));
        Assert.Equal(1 + 0.01 * m.Qo(4), CombatWorld.DanHonMult(hero, a), 9);
        // Độc của Cương Thi qua zF3; độc khác thì không.
        double hp = a.CurrentHp;
        w.Sink.ApplyDotTick(hero.Id, a, 100, "dot_cuong_thi_n001");
        Assert.Equal(hp - 100 * (1 + 0.01 * m.Qo(4)), a.CurrentHp, 6);
        hp = a.CurrentHp;
        w.Sink.ApplyDotTick(hero.Id, a, 100, "dot_other");
        Assert.Equal(hp - 100, a.CurrentHp, 6);
        // Chỉ định lại: dấu chuyển sang b; ra khoảng trống: gỡ hết.
        w.SetDanHonMark(hero, b);
        Assert.DoesNotContain(a.Buffs.ActiveBuffs, x => x.Def.Id == CombatWorld.DanHonMarkBuffId);
        Assert.Contains(b.Buffs.ActiveBuffs, x => x.Def.Id == CombatWorld.DanHonMarkBuffId);
        w.SetDanHonMark(hero, null);
        Assert.Null(w.DanHonTarget(hero));
        Assert.Equal(1.0, CombatWorld.DanHonMult(hero, b), 9);
    }

    [Fact]
    public void DanHonMark_NoBonus_WithoutCaoCap()
    {
        var (w, hero, all) = World(Equip((3, false)));
        var a = CombatTestKit.Dummy("a", 3, 0); all.Add(a); w.Register(a);
        w.SetDanHonMark(hero, a);
        Assert.Equal(1.0, CombatWorld.DanHonMult(hero, a), 9);
    }
}
