using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Thiếu Lâm Tăng Gia (B2 = 14): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetThieuLamTangGiaTests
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
        return YeuQuyetRules.Compute(p, 14);
    }

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all) World(MatTichMods m)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thieu_lam"; hero.Branch = "tuc_gia"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.SkillCatalog = Db.Skills;
        hero.MatTich = m;
        var mob = CombatTestKit.Dummy("m", 2, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(4)) { EntitySource = () => all };
        w.Register(hero); w.Register(mob);
        return (w, hero, mob, all);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, CombatEntity? target = null)
    {
        hero.SkillLevels[id] = 1;
        hero.SkillCooldowns.Clear();
        Assert.True(w.TryCast(hero, Db.Skills[id], target, target?.X ?? hero.X, target?.Z ?? hero.Z, out _, out var err), err);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((2, true), (4, true), (7, true), (10, true));      // ô 3, 5, 8, 11 cao cấp
        var s3 = Mod("thieu_lam_03", m);
        Assert.Equal(2.45 * 1.35, s3.Effects[0].StatScale, 9);
        Assert.Equal(2, s3.Effects[0].ArmorCompensationCap, 9);
        Assert.Equal(25, s3.Effects[0].ArmorCompensationChancePct, 9);
        Assert.Equal(0.15, s3.Effects[0].ArmorCompensationFactor, 9);
        Assert.Equal(0, Db.Skills["thieu_lam_03"].Effects[0].ArmorCompensationCap, 9);
        var s8 = Mod("thieu_lam_08", m);
        Assert.Equal(4 * 1.35, s8.Effects[0].StatScale, 9);
        Assert.Equal(250 / 64.0 * 1.3, s8.Effects[0].Radius, 9);
        Assert.True(s8.Effects.Last().Enabled);
        Assert.Equal(0.3, s8.Effects.Last().Buff!.Modifiers[0].Value, 9);
        var s10 = Mod("thieu_lam_10", m);
        Assert.Equal(400 / 64.0 * 1.3, s10.Effects[0].Radius, 9);
        Assert.True(s10.Effects.Last().Enabled);                          // W9 ô 5: 2s Ab +qd5
        Assert.Equal(0.4, s10.Effects.Last().Buff!.Modifiers[0].Value, 9);
        Assert.False(s10.Effects[^2].Enabled);                            // ô 10 chưa khảm
        var s11 = Mod("thieu_lam_11", m);
        Assert.Equal(7 + 16, s11.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(s11.Effects[1].Procs[0].NoCap);
        Assert.Equal(10.5 * 1.45, s11.Effects[1].StatScale, 9);
    }

    [Fact]
    public void KimChungTrao_W9InnerArmor_UoHealWhenAttacked()
    {
        var m = Equip((3, true));                                         // ô 4: qd 30, qo 30
        var (w, hero, mob, _) = World(m);
        double noi = hero.GetEffectiveStats().NoiPhong;
        Cast(w, hero, "thieu_lam_04");
        Assert.Equal(noi + 30, hero.GetEffectiveStats().NoiPhong, 6);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "buff_thieu_lam_kim_chung_trao");
        Assert.Equal(30, b.Def.AttackedHealChancePct, 9);
        double max = hero.GetEffectiveStats().MaxHp;
        int heals = 0;
        for (int i = 0; i < 400; i++)
        {
            hero.CurrentHp = 1000;
            w.ReactToBasicAttack(mob, hero);
            if (hero.CurrentHp > 1000) { heals++; Assert.Equal(1000 + 0.05 * max, hero.CurrentHp, 6); }
        }
        Assert.InRange(heals, 80, 160);
    }

    [Fact]
    public void VoThuongCon_W9SpeedBuff_W9Slot5Negate()
    {
        var m = Equip((9, false), (4, false));                            // ô 10, ô 5 W9
        var (w, hero, _, all) = World(m);
        double td = hero.GetEffectiveStats().TocDanh, tc = hero.GetEffectiveStats().TocChay;
        Cast(w, hero, "thieu_lam_10");
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2, 0.01);
        Assert.Equal(td + m.Qd(10), hero.GetEffectiveStats().TocDanh, 6);
        Assert.Equal(m.Qd(5) * 0.01, hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "thieu_lam_vo_thuong_con_ab").Def.Modifiers[0].Value, 9);
        CombatTestKit.Run(w, hero, all.Skip(1), 4.0, 0.05);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "thieu_lam_vo_thuong_con_toc");
    }

    [Fact]
    public void DichCanKinh_W9GanCotFromStrength()
    {
        var m = Equip((12, true));                                        // ô 13: qd 60
        var (w, hero, _, _) = World(m);
        hero.Potentials.SucManh = 200;
        double gc = hero.GetEffectiveStats().GanCotTotal, str = hero.GetEffectiveStats().SucManhTotal;
        Cast(w, hero, "thieu_lam_13");
        Assert.Equal(gc + Math.Floor(0.6 * str), hero.GetEffectiveStats().GanCotTotal, 6);
    }
}
