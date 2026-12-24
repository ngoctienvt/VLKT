using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Yếu quyết Thiếu Lâm Thiền Tông trong hàm chiêu (B2 = 2, mật tịch cao cấp: c2 = 5).</summary>
public class YeuQuyetThieuLamThienTongTests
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
        return YeuQuyetRules.Compute(p, 2);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] mobs)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thieu_lam"; hero.Branch = "thien_tong"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(mobs);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void PhaMaChuQuyet_LowersTargetNoiPhongByQd()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        mob.BaseStats.Element = ElementType.AmHe;
        mob.BaseStats.NoiPhong = 300;
        var (w, hero, all) = World(mob);
        hero.MatTich = Equip((5, false));
        hero.SkillLevels["thieu_lam_tt_06"] = 1;
        hero.SkillLevels["thieu_lam_tt_04"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_tt_06"], mob, mob.X, mob.Z, out _, out var err), err);
        // qd = 5 + 2 × 5 = 15 → z8A(−R2I(.15 × 300)).
        Assert.Equal(300 - 45, mob.GetEffectiveStats().NoiPhong, 6);
    }

    [Fact]
    public void KimCangYeuQuyet_AttackedUnderAura_GainsThirtyPercentNoiPhong()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["thieu_lam_tt_07"] = 1;
        hero.BaseStats.NoiPhong = 101;
        hero.Buffs.Apply(new BuffDefinition { Id = "kim_cang_bat_hoai", Duration = 100 }, hero.Id);
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.Equal(101, hero.GetEffectiveStats().NoiPhong, 6);     // chưa khảm
        hero.MatTich = Equip((6, false));                              // qd = 2 + 2 × 5 = 12
        var roll = new FixedRandom(0.05);
        ReactiveBuffRules.OnAttacked(hero, roll);
        Assert.Equal(101 + 30, hero.GetEffectiveStats().NoiPhong, 6);
    }

    [Fact]
    public void MinhChuQuyet_InterruptOpensComboWindow_ForCaSa()
    {
        var mobs = new[] { CombatTestKit.Dummy("a", 6, 0), CombatTestKit.Dummy("b", 6, 1), CombatTestKit.Dummy("c", 6, -1),
                           CombatTestKit.Dummy("d", 5, 0), CombatTestKit.Dummy("e", 7, 0) };
        var (w, hero, all) = World(mobs);
        hero.MatTich = Equip((10, false));
        hero.SkillLevels["thieu_lam_tt_11"] = 1;
        hero.SkillLevels["thieu_lam_tt_08"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_tt_11"], null, 6, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        w.InterruptChannel(hero);
        var combo = hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "tltt_minh_chu_phoi_hop");
        Assert.Equal(5, combo.Stacks);
        // Fj = 3 + 5/4 + 2 = 6 → 1 + 6 đợt.
        Assert.Equal(7, Db.Skills["thieu_lam_tt_08"].Effects[0].BaseWavesFor(hero, 1));
        CombatTestKit.Run(w, hero, all.Skip(1), 1.3);
        Assert.Equal(4, Db.Skills["thieu_lam_tt_08"].Effects[0].BaseWavesFor(hero, 1));
    }

    [Fact]
    public void MinhChuQuyet_NormalReleaseOpensNoWindow()
    {
        var (w, hero, all) = World(CombatTestKit.Dummy("a", 6, 0));
        hero.MatTich = Equip((10, false));
        hero.SkillLevels["thieu_lam_tt_11"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_tt_11"], null, 6, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 3);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "tltt_minh_chu_phoi_hop");
    }

    [Fact]
    public void TayTuyYeuQuyetCaoCap_ImmuneShare_AndHealPerSecond()
    {
        var sk = MatTichSkillMods.Apply(Db.Skills["thieu_lam_tt_13"], Equip((12, true)), () => 0);
        var b = sk.Effects[0].Buff!;
        Assert.Equal(0.60, b.TickHealPctMaxHp, 9);     // qd = 10 + 10 × 5
        Assert.Equal(0.75, b.Modifiers.Single(m => m.Stat == StatKey.MienDichPct).Value, 9); // qo = 25 + 10 × 5
        Assert.Equal(0, Db.Skills["thieu_lam_tt_13"].Effects[0].Buff!.Modifiers.Single(m => m.Stat == StatKey.MienDichPct).Value);
    }

    private sealed class FixedRandom(double v) : Random
    {
        public override double NextDouble() => v;
    }
}
