using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Cái Bang Tịnh Y (B2 = 10): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetCaiBangTinhYTests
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
        return YeuQuyetRules.Compute(p, 10);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "cai_bang"; hero.Branch = "tinh_y"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void BaVuong_W9ChanceTimesOnePointFive_UoDamage_SecondStrikeFromSlot5()
    {
        var m = Equip((2, true), (4, true));                               // ô 3 qd 25 qo 30; ô 5 qo 25
        var sk = Db.Skills["cai_bang_ty_03"];
        var pass = MatTichSkillMods.Apply(sk, m, () => 25);
        Assert.Equal(3.78 * 1.5 * 1.3, pass.Effects[0].StatScale, 9);
        Assert.Equal(1.62 * 1.5 * 1.3, pass.Effects[0].StatScalePerLevel, 9);
        Assert.Equal(sk.Effects[0].SecondStrikeScale + 0.25, pass.Effects[0].SecondStrikeScale, 9);
        var miss = MatTichSkillMods.Apply(sk, m, () => 25.01);
        Assert.Equal(3.78 * 1.3, miss.Effects[0].StatScale, 9);
    }

    [Fact]
    public void LucHop_W9LifeSteal_UoHalfArmorCompensation()
    {
        var mob = CombatTestKit.Dummy("m", 1.5 + 100.0 / 64, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["cai_bang_ty_10"] = 1;
        hero.MatTich = Equip((9, false));                                  // qd = 5 + 5×0? (W9 thường)
        double qd = hero.MatTich.Qd(10);
        hero.CurrentHp = 1000;
        double dealt = 0;
        w.OnStrike += r => dealt += r.Hits.Where(h => h.VictimId == "m").Sum(h => h.Damage);
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_ty_10"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0);
        Assert.True(dealt > 0);
        Assert.Equal(1000 + dealt * qd / 100, hero.CurrentHp, 3);
        var c = MatTichSkillMods.Apply(Db.Skills["cai_bang_ty_10"], Equip((9, true)), () => 0);
        Assert.Equal(35, c.Effects[0].ArmorCompensationChancePct, 9);
        Assert.Equal(3, c.Effects[0].ArmorCompensationCap, 9);
        Assert.Equal(0.5, c.Effects[0].ArmorCompensationFactor, 9);
    }

    [Fact]
    public void TuyDiep_W9LowHpBonus_UoPhaDich()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["cai_bang_ty_12"] = 1;
        hero.MatTich = Equip((11, true));                                  // qd 40, qo 20
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_ty_12"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.0);
        Assert.Equal(0.20, hero.GetEffectiveStats().PhaDichPct, 9);
        double max = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = 0.6 * max;
        Assert.Equal(1 + 0.34, hero.GetTagDamageMultiplier(new[] { "cbq_tuy_diep" }), 9);
        hero.CurrentHp = 0.4 * max;
        Assert.Equal(1 + 0.34 + 0.40, hero.GetTagDamageMultiplier(new[] { "cbq_tuy_diep" }), 9);
    }

    [Fact]
    public void KhatThien_W9AddsArmorFractions()
    {
        var (w, hero, all) = World();
        hero.BaseStats.NgoaiPhong = 333; hero.BaseStats.NoiPhong = 101;
        hero.SkillLevels["cai_bang_ty_08"] = 1;
        hero.MatTich = Equip((7, true));                                   // qd 60
        var s0 = hero.GetEffectiveStats();
        double n0 = s0.NgoaiPhong, i0 = s0.NoiPhong;
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_ty_08"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        var s = hero.GetEffectiveStats();
        Assert.Equal(n0 + Math.Floor(0.6 * n0), s.NgoaiPhong, 6);
        Assert.Equal(i0 + Math.Floor(0.6 * i0), s.NoiPhong, 6);
    }

    [Fact]
    public void GiangLong_TuyQuyen_DieuThu_Values()
    {
        var m = Equip((12, true), (10, true), (3, true));                 // ô 13 qd 15 qo 60; ô 11 qd 18 qo 35; ô 4 qo 8
        var g = MatTichSkillMods.Apply(Db.Skills["cai_bang_ty_13"], m, () => 0);
        Assert.Equal(45, g.Effects[1].Buff!.Duration, 9);
        Assert.Equal(2.8 * 1.6, g.Effects[2].StatScale, 9);
        Assert.Equal(16.8 * 1.6, g.Effects[3].StatScale, 9);
        var t = MatTichSkillMods.Apply(Db.Skills["cai_bang_ty_11"], m, () => 0);
        Assert.Equal(25, t.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(t.Effects[0].Procs[0].NoCap);
        Assert.Equal(17.5 * 1.35, t.Effects[0].StatScale, 9);
        var d = MatTichSkillMods.Apply(Db.Skills["cai_bang_ty_04"], m, () => 0);
        Assert.Equal(25 + 8, d.Effects[0].StealItemChancePct, 9);
    }
}
