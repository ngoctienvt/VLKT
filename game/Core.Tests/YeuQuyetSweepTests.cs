using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Các ref yếu quyết nằm ngoài hàm chiêu chính, tìm lại khi rà JASS (VuO/kWqj, zEE, zOz, lJup6, kNyg).</summary>
public class YeuQuyetSweepTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(int b2, params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 1 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, b2);
    }

    private static (CombatWorld w, CombatEntity hero) World(MatTichMods m, string sect)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = sect; hero.SkillCatalog = Db.Skills; hero.MatTich = m; hero.FreeCasting = true;
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(2)) { EntitySource = () => all };
        w.Register(hero);
        return (w, hero);
    }

    [Fact]
    public void VoDangKiem_Uo12IsZeroInJass_NoEmptyImmunityBuff()
    {
        var m = Equip(7, (11, true));
        Assert.True(m.UO(12));
        Assert.Equal(0, m.Qo(12));                                                        // zoN: qo 0 + 0c2
        var s4 = MatTichSkillMods.Apply(Db.Skills["vo_dang_04"], m, () => 0);
        Assert.True(s4.CastImmunity!.Enabled);
        var (w, hero) = World(m, "vo_dang");
        hero.SkillLevels["vo_dang_04"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_04"], null, 1, 0, out _, out var err), err);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, x => x.Def.Id == "cast_immunity_vo_dang_04");
    }

    [Fact]
    public void CastImmunity_ControlImmunePctAddsModifier()
    {
        var eff = new SkillEffectDef { Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.SelfCircle, TargetTeam = TargetTeam.Self, Radius = 0.1,
            Buff = new BuffDefinition { Id = "x", Duration = 1 } };
        var sk = CombatTestKit.Skill("ci", eff);
        sk.CastImmunity = new CastImmunityDef { ControlImmunePct = 35 };
        var (w, hero, _) = CombatTestKit.Setup(sk);
        Assert.True(w.TryCast(hero, w.Catalog["ci"], null, 0, 0, out _, out var err), err);
        Assert.Equal(35, hero.GetEffectiveStats().ControlImmunePct, 9);
    }

    [Fact]
    public void DuongGiaThuong_AnhHungKhiGetsAbAndAccuracy()
    {
        var m = Equip(3, (9, true));
        var b = MatTichSkillMods.Apply(Db.Skills["duong_gia_10"], m, () => 0).Effects[0].Buff!;
        Assert.Equal(m.Qd(10) * 0.01, b.Modifiers.Single(x => x.Stat == StatKey.MienDichPct).Value, 9);
        Assert.Equal(m.Qo(10), b.Modifiers.Single(x => x.Stat == StatKey.ChinhXac).Value, 9);
    }

    [Fact]
    public void CaiBangTinhY_Slot5BuffAndSlot6Reaction()
    {
        var m = Equip(10, (4, false), (5, false));
        var b = MatTichSkillMods.Apply(Db.Skills["cai_bang_ty_05"], m, () => 0).Effects[0].Buff!;
        Assert.Equal(m.Qd(5) * 0.01, b.Modifiers.Single(x => x.Stat == StatKey.TangStNgoaiPct).Value, 9);
        var (_, hero) = World(m, "cai_bang");
        hero.SkillLevels["cai_bang_ty_06"] = 1;
        Assert.Equal(20, m.Qd(6));
        var rng = new Random(1);
        for (int i = 0; i < 100 && !hero.Buffs.ActiveBuffs.Any(x => x.Def.Id == "cbq_thien_can_hap_yeu_quyet"); i++) ReactiveBuffRules.OnAttacked(hero, rng);
        var r = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "cbq_thien_can_hap_yeu_quyet").Def;
        Assert.Equal(ControlStatus.Slow | ControlStatus.Stun | ControlStatus.Confuse, r.ImmuneControls);
        Assert.Equal(3, r.Duration, 9);
    }

    [Fact]
    public void ThuyYen_ThienLaiUoDefenseWhenLowWhileDancing()
    {
        var m = Equip(16, (8, true));                                                    // ô 9 cao cấp: qo 50
        var (w, hero) = World(m, "thuy_yen");
        hero.SkillLevels["thuy_yen_03"] = 1;
        hero.SkillLevels["thuy_yen_09"] = 1;
        hero.CurrentHp = 30000;
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, x => x.Def.Id == "thuy_yen_thien_lai_yeu_quyet");   // chưa múa
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_03"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 0.2);
        double np = hero.GetEffectiveStats().NgoaiPhong;
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.Equal(np + 500, hero.GetEffectiveStats().NgoaiPhong, 6);
        Assert.Equal(25, hero.SkillCooldowns["thuy_yen_09_thien_lai"], 9);
    }
}
