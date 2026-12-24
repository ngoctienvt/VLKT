using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Võ Đang Kiếm (B2 = 7): yếu quyết trong hàm chiêu và phần dựng lại theo JASS (cao cấp: c2 = 5).</summary>
public class YeuQuyetVoDangKiemTests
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
        return YeuQuyetRules.Compute(p, 7);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "vo_dang"; hero.Branch = "kiem"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    private static List<double> Hits(CombatWorld w, string id)
    {
        var hits = new List<double>();
        w.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.VictimId == id && h.Damage > 0).Select(h => h.Damage));
        return hits;
    }

    [Fact]
    public void KiemPhap_LaterStrikesGetUoOnceAndW9Compounding()
    {
        var mob = CombatTestKit.Dummy("m", 4, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["vo_dang_02"] = 1;
        hero.MatTich = Equip((1, true));            // qd = 60, qo = 35
        var hits = Hits(w, "m");
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_02"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        Assert.Equal(3, hits.Count);
        Assert.Equal(1.35 * 1.6, hits[1] / hits[0], 2);
        Assert.Equal(1.35 * 1.6 * 1.6, hits[2] / hits[0], 2);
    }

    [Fact]
    public void BonLoi_W9RaisesInternalDamageTaken_KiemTranUoBoostsDamage()
    {
        var mob = CombatTestKit.Dummy("m", 5, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["vo_dang_05"] = 1;
        var m = Equip((4, false), (7, true));       // ô 5 qd = 9+3×1? (W9 thường), ô 8 qo = 30
        hero.MatTich = m;
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_05"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        Assert.Equal(m.Qd(5) * 0.01, mob.GetEffectiveStats().TakeExtraNoiPct, 6);
        var plain = MatTichSkillMods.Apply(Db.Skills["vo_dang_05"], m, () => 0, _ => false);
        var inTran = MatTichSkillMods.Apply(Db.Skills["vo_dang_05"], m, () => 0, id => id == "vdk_kiem_tran");
        Assert.Equal(plain.Effects[0].StatScale * (1 + m.Qo(8) * 0.01), inTran.Effects[0].StatScale, 9);
    }

    [Fact]
    public void KiemTran_BuffLasts10Plus2LPlusQd()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["vo_dang_08"] = 2;
        var m = Equip((7, false));
        hero.MatTich = m;
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_08"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "vdk_kiem_tran");
        Assert.Equal(10 + 2 * 2 + m.Qd(8), b.Def.Duration, 6);
    }

    [Fact]
    public void LacSuong_FirstTickAfterOneSecond_W9AddsTicks()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["vo_dang_09"] = 1;
        var m = Equip((8, true));                   // qd = 5, qo = 30
        hero.MatTich = m;
        var hits = Hits(w, "m");
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_09"], mob, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.9);
        Assert.Empty(hits);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        Assert.Equal(0.30, mob.GetEffectiveStats().ReduceNoiDmgOutPct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 14);
        Assert.Equal(8 + m.Qd(9), hits.Count);
    }

    [Fact]
    public void VoThuong_SeventyPulsesOf300Mana_SixtySixMissiles()
    {
        var (w, hero, all) = World();
        hero.FreeCasting = false;
        hero.SkillLevels["vo_dang_13"] = 1;
        double cost = Db.Skills["vo_dang_13"].ManaAtLevel(1);
        hero.CurrentMp = cost + 70 * 300;
        var waves = new HashSet<int>();
        w.OnStrike += r => { if (r.EffectIndex == 1) waves.Add(r.Wave); };
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_13"], null, 5, 0, out _, out var err), err);
        Assert.Equal(70 * 10 * .03125, w.ChannelOf(hero)!.Hold, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 23);
        Assert.Equal(66, waves.Count);
        Assert.Equal(0, hero.CurrentMp, 6);
        Assert.False(w.IsChanneling(hero));
    }
}
