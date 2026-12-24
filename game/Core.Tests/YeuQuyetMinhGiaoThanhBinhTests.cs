using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Minh Giáo Thánh Binh (B2 = 18): yếu quyết trong hàm chiêu, trận pháp tác dụng lên đồng đội (cao cấp: c2 = 5).</summary>
public class YeuQuyetMinhGiaoThanhBinhTests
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
        return YeuQuyetRules.Compute(p, 18);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    private static (CombatWorld w, CombatEntity hero) World(MatTichMods m, params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "minh_giao"; hero.SkillCatalog = Db.Skills; hero.MatTich = m; hero.FreeCasting = true;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(9)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero);
    }

    private static CombatEntity Ally(double x, double z)
    {
        var a = CombatTestKit.Caster(x, z);
        a.Id = a.Name = $"ally{x}_{z}";
        return a;
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((3, true), (4, true), (7, true), (9, true), (10, true));     // ô 4, 5, 8, 10, 11 cao cấp
        Assert.Equal(7 + 20, Mod("minh_giao_tb_04", m).Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(7 + 20, Mod("minh_giao_tb_05", m).Effects[0].Procs[0].ChanceBase, 9);
        var s8 = Mod("minh_giao_tb_08", m);
        Assert.Equal(16, s8.Effects[0].Waves);                                           // R2I(10 / .6)
        Assert.Equal(0.6, s8.Effects[0].WaveInterval, 9);
        Assert.Equal(0.6, s8.Effects[0].Delay, 9);
        Assert.Equal(0.40, s8.Effects[0].AllyPulses[0].Buff!.Modifiers[0].Value, 9);
        Assert.True(s8.Effects[0].AllyPulses[0].NoRefresh);
        var s10 = Mod("minh_giao_tb_10", m);
        Assert.Equal(7 * 1.45, s10.Effects[0].StatScale, 9);
        Assert.Equal(25, s10.Effects[0].AllyPulses[0].CleanseChancePct, 9);
        Assert.True(s10.Effects[0].AllyPulses[0].Enabled);
        var s11 = Mod("minh_giao_tb_11", m);
        Assert.Equal(27, s11.Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(27, s11.Effects[1].Procs[0].ChanceBase, 9);
        Assert.Equal(10, Mod("minh_giao_tb_08", Equip()).Effects[0].Waves);
        Assert.False(Mod("minh_giao_tb_08", Equip()).Effects[0].AllyPulses[0].Enabled);

        var m2 = Equip((8, true), (11, true), (12, true));                               // ô 9, 12, 13
        Assert.Equal(1.0, Mod("minh_giao_tb_09", m2).Effects[0].Buff!.Modifiers.Single(x => x.Stat == StatKey.MienDichPct).Value, 9);
        var s12 = Mod("minh_giao_tb_12", m2);
        Assert.True(s12.Effects[1].Enabled && s12.Effects[2].Enabled);
        Assert.Equal(280, s12.Effects[1].Buff!.Modifiers[0].Value, 9);
        Assert.Equal(0.25, s12.Effects[2].HealPctMaxHp, 9);
        var s13 = Mod("minh_giao_tb_13", m2);
        Assert.Equal(10, s13.Effects[0].BuffDurationBase, 9);                            // 5 + qd
        Assert.Equal(0.5, s13.Effects[0].Buff!.ScaledMods.Last().Base, 9);
    }

    [Fact]
    public void KimToaTran_W9BuffsAlliesInsideEachWave()
    {
        var near = Ally(10, 0);
        var far = Ally(40, 0);
        var (w, hero) = World(Equip((1, false)), near, far);                              // ô 2: qd 30
        hero.SkillLevels["minh_giao_tb_02"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["minh_giao_tb_02"], null, 8, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { near, far }, 2.7);                            // gồng 1.5s + nhịp đầu 1s
        Assert.Equal(0.30, near.GetEffectiveStats().TangStNgoaiPct, 9);
        Assert.Equal(0.30, hero.GetEffectiveStats().TangStNoiPct, 9);
        Assert.Equal(0, far.GetEffectiveStats().TangStNgoaiPct, 9);
        Assert.InRange(near.Buffs.ActiveBuffs.Single(b => b.Def.Id == "mgtb_kim_toa_tran_dong_doi").Remaining, 9.7, 10);
    }

    [Fact]
    public void HuyenThuyTran_W9HealsEverySecondWave()
    {
        var near = Ally(5, 0);
        var (w, hero) = World(Equip((3, false)), near);                                  // ô 4: qd 15
        near.CurrentHp = 1000;
        hero.SkillLevels["minh_giao_tb_04"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["minh_giao_tb_04"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { near }, 3.0);                                   // nhịp 1 lúc 2.5s
        double h1 = near.CurrentHp;
        Assert.InRange(h1, 1000, 1200);                                                     // chỉ hồi tự nhiên
        CombatTestKit.Run(w, hero, new[] { near }, 1.0);
        Assert.InRange(near.CurrentHp - h1 - 0.15 * 100000, 0, 200);                        // nhịp 2: + 15% sinh lực tối đa
    }

    [Fact]
    public void PhongBinhLenh_UoLowersAccuracyDuringLock()
    {
        var foe = CombatTestKit.Dummy("d", 3, 0);
        foe.BaseStats.ChinhXac = 1000;
        var (w, hero) = World(Equip((5, true)), foe);                                    // ô 6: qo 30
        hero.SkillLevels["minh_giao_tb_06"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["minh_giao_tb_06"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { foe }, 0.5);
        Assert.Contains(foe.Buffs.ActiveBuffs, b => b.Def.Id == "lock_mgtb_phong_binh_lenh");
        Assert.Equal(700, foe.GetEffectiveStats().ChinhXac, 6);
        var (w2, hero2) = World(Equip(), foe = CombatTestKit.Dummy("e", 3, 0));
        hero2.SkillLevels["minh_giao_tb_06"] = 1;
        Assert.True(w2.TryCast(hero2, Db.Skills["minh_giao_tb_06"], null, 3, 0, out _, out err), err);
        CombatTestKit.Run(w2, hero2, new[] { foe }, 0.5);
        Assert.Contains(foe.Buffs.ActiveBuffs, b => b.Def.Id == "lock_mgtb_phong_binh_lenh");
    }
}
