using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Cái Bang Ô Y (B2 = 11): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetCaiBangOYTests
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
        return YeuQuyetRules.Compute(p, 11);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "cai_bang"; hero.Branch = "o_y"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((2, true), (6, true), (10, true), (12, true));      // ô 3 qd40 qo60; ô 7 qo10; ô 11 qd25 qo40; ô 13 qd75 qo60
        var s3 = MatTichSkillMods.Apply(Db.Skills["cai_bang_03"], m, () => 0);
        Assert.Equal(1.68 * 1.4, s3.Effects[0].StatScale, 9);
        Assert.Equal(150.0 / 64 * 1.6, s3.Effects[0].Radius, 9);
        var s7 = MatTichSkillMods.Apply(Db.Skills["cai_bang_07"], m, () => 0);
        Assert.Equal(20, s7.Effects[0].CopyBuff!.DurationBase, 9);
        var s11 = MatTichSkillMods.Apply(Db.Skills["cai_bang_11"], m, () => 0);
        Assert.Equal(32, s11.Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(32, s11.Effects[1].Procs[0].ChanceBase, 9);
        Assert.True(s11.CastImmunity!.Enabled);
        Assert.Equal(ControlStatus.Seal | ControlStatus.Confuse, s11.CastImmunity.Controls);
        Assert.Equal(8.4 * 1.4, s11.Effects[1].StatScale, 9);
        Assert.False(Db.Skills["cai_bang_11"].CastImmunity!.Enabled);
        var s13 = MatTichSkillMods.Apply(Db.Skills["cai_bang_13"], m, () => 0);
        Assert.Equal(Db.Skills["cai_bang_13"].Effects[1].Radius + 0.75 * 200 / 64.0, s13.Effects[1].Radius, 9);
        Assert.Equal(10.5 * 1.6, s13.Effects[1].StatScale, 9);
        Assert.Contains("cbq_tuy_diep", Db.Skills["cai_bang_11"].Tags);
    }

    [Fact]
    public void NeThu_W9DodgeAndCap_UoNegateChance()
    {
        var (w, hero, all) = World();
        hero.BaseStats.NeTranh = 200;
        hero.SkillLevels["cai_bang_05"] = 1;
        hero.MatTich = Equip((4, true));                                    // qd 10 qo 10
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_05"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "ne_thu_cong");
        Assert.Equal(0.1 + 0.03 + 0.10, b.Def.Modifiers.Single(x => x.Stat == StatKey.NeTranhPct).Value, 9);
        Assert.Equal(10, b.Def.Modifiers.Single(x => x.Stat == StatKey.DodgeCapBonus).Value, 9);
        Assert.Equal(10, b.Def.DamageNegateChancePct, 9);
    }

    [Fact]
    public void TaGiap_LevelledOg_W9AddsOgAndOf_UoCutsCritDefense()
    {
        var mob = CombatTestKit.Dummy("m", 2, 0);
        mob.BaseStats.PhongThuBaoKich = 77;
        var (w, hero, all) = World(mob);
        hero.SkillLevels["cai_bang_10"] = 3;
        hero.MatTich = Equip((9, true));                                    // qd 25 qo 40
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_10"], mob, 2, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        var s = mob.GetEffectiveStats();
        Assert.Equal(0.1 + 0.02 * 3 + 0.25, s.TakeExtraNgoaiPct, 9);
        Assert.Equal(0.25, s.TakeExtraNoiPct, 9);
        Assert.Equal(77 - Math.Floor(0.4 * 77), s.PhongThuBaoKich, 9);
    }

    [Fact]
    public void ThauThien_UoImmunityBuffAndPoisonReduce()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["cai_bang_12"] = 1;
        hero.MatTich = Equip((11, true));                                   // qd 60 qo 30
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_12"], null, 0, 0, out _, out var err), err);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "cast_immunity_cai_bang_12");
        CombatTestKit.Run(w, hero, all.Skip(1), 2.0);
        Assert.Equal(0.3 + 0.03 + 0.30, hero.GetEffectiveStats().PoisonTakenReducePct, 9);
        var imm = hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "thau_thien_hoan_nhat_uo");
        Assert.Equal(ControlStatus.Stun | ControlStatus.Root | ControlStatus.Seal | ControlStatus.Confuse, imm.Def.ImmuneControls);
    }
}
