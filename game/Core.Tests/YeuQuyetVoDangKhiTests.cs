using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Võ Đang Khí (B2 = 8): yếu quyết trong hàm chiêu và phần dựng lại theo JASS (cao cấp: c2 = 5).</summary>
public class YeuQuyetVoDangKhiTests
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
        return YeuQuyetRules.Compute(p, 8);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "vo_dang"; hero.Branch = "khi"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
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
    public void ThatTinh_W9CompoundsFromFirstStrike_UoGivesSelfIgnoreDodge()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["vo_dang_tg_02"] = 1;
        var m = Equip((1, true));                   // qd = 35, qo = 100
        hero.MatTich = m;
        var hits = Hits(w, "m");
        var clone = MatTichSkillMods.Apply(Db.Skills["vo_dang_tg_02"], m, () => 0);
        Assert.Equal(1.75 * 1.35, clone.Effects[0].StatScale, 9);
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_02"], mob, 3, 0, out _, out var err), err);
        Assert.Equal(100, hero.GetEffectiveStats().BoQuaNeTranhPct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 1);
        Assert.Equal(3, hits.Count);
        Assert.Equal(1.35, hits[1] / hits[0], 2);
        Assert.Equal(1.35 * 1.35, hits[2] / hits[0], 2);
        Assert.Equal(0, hero.GetEffectiveStats().BoQuaNeTranhPct, 6);
    }

    [Fact]
    public void ThieuDuong_ProcFansThreeMissiles()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["vo_dang_tg_04"] = 1;
        hero.BaseStats.TiLePhatDongPhuPct = 1;
        var angles = new List<double>();
        w.OnMissileLaunch += l => angles.Add(Math.Round(l.AngleDeg - hero.FacingDeg, 6));
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_04"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.2);
        Assert.Equal(new[] { -10.0, 0, 10 }, angles.OrderBy(a => a).ToArray());
    }

    [Fact]
    public void TanAnh_VoDich_AccuracyTimesTen_W9CritFromCurrent_UoCritDamage()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["vo_dang_tg_08"] = 1;
        hero.SkillLevels["vo_dang_tg_10"] = 1;
        hero.BaseStats.ChinhXac = 100; hero.BaseStats.BaoKich = 200;
        var m = Equip((7, true));                   // qd = 33, qo = 30
        hero.MatTich = m;
        var before = hero.GetEffectiveStats();
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_08"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        // Vô Địch (zB2) chỉ phát khi Càn Khôn Quyết thi triển lúc còn dấu Tàn Ảnh (bmlk9).
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_10"], null, 5, 0, out _, out err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        var s = hero.GetEffectiveStats();
        Assert.Equal(before.ChinhXac + Math.Floor(9 * before.ChinhXac), s.ChinhXac, 6);
        Assert.Equal(before.BaoKich + 999 + Math.Floor(0.33 * before.BaoKich), s.BaoKich, 6);
        Assert.Equal(before.StBaoKichPct + 0.30, s.StBaoKichPct, 6);
        Assert.Equal(100, s.ControlImmunePct, 6);
    }

    [Fact]
    public void ThuongThanh_W9LifeSteal()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["vo_dang_tg_12"] = 1;
        hero.MatTich = Equip((11, false));          // qd = 5 + 5 × 1 = 10?
        var q = hero.MatTich.Qd(12);
        hero.CurrentHp = 1;
        var hits = Hits(w, "m");
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_12"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        Assert.True(hits.Count >= 2);
        Assert.Equal(Math.Min(hero.GetEffectiveStats().MaxHp, 1 + hits.Sum() * q * 0.01), hero.CurrentHp, 3);
    }

    [Fact]
    public void CanKhon_ButPhapUoGivesSelfBuffAfterDash()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["vo_dang_tg_10"] = 1;
        var m = Equip((2, true));                   // ô 3 qo = 40
        hero.MatTich = m;
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_10"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        var s = hero.GetEffectiveStats();
        Assert.Equal(0.2, s.TakeExtraNgoaiPct, 6);
        Assert.Equal(m.Qo(3) * 0.01, s.TangStNgoaiPct - CombatTestKit.Caster().GetEffectiveStats().TangStNgoaiPct, 6);
    }

    [Fact]
    public void VoNga_UoSlot6CutsManaShieldCost()
    {
        var hero = CombatTestKit.Caster();
        hero.SkillCatalog = Db.Skills;
        hero.SkillLevels["vo_dang_06"] = 1;
        hero.Buffs.Apply(Db.Skills["vo_dang_06"].Aura!.Buff, hero.Id);
        double max = hero.GetEffectiveStats().MaxMp;
        hero.CurrentMp = max;
        ManaShieldRules.Apply(hero, 1000);
        double plainCost = max - hero.CurrentMp;
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        p.Repeatable.YeuQuyet.Add(5); p.YeuQuyetCaoCap.Add(5);
        Assert.Equal("", YeuQuyetRules.Equip(p, 5));
        hero.MatTich = YeuQuyetRules.Compute(p, 7);
        hero.CurrentMp = max;
        ManaShieldRules.Apply(hero, 1000);
        Assert.Equal(plainCost * (1 - hero.MatTich.Qo(6) * 0.01), max - hero.CurrentMp, 6);
    }
}
