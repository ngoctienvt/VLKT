using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Yếu quyết Dương Gia Thương trong hàm chiêu (B2 = 3, mật tịch cao cấp: c2 = 5).</summary>
public class YeuQuyetDuongGiaThuongTests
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
        return YeuQuyetRules.Compute(p, 3);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] mobs)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "duong_gia"; hero.Branch = "thuong"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.IsMounted = true;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(mobs);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    private static bool Has(CombatEntity e, string id) => e.Buffs.ActiveBuffs.Any(b => b.Def.Id == id);

    [Fact]
    public void ThienHoanh_TimingFromZghsn_AndW9LowersTargetNgoaiCong()
    {
        var mob = CombatTestKit.Dummy("m", 2, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["duong_gia_06"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_06"], null, 0, 0, out _, out var err), err);
        Assert.True(Has(hero, "buff_dgt_thien_hoanh_mien"));
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        Assert.False(Has(mob, "dgt_thien_hoanh_giam_cong"));      // đòn lớn ở 1.5625s
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        Assert.False(Has(mob, "dgt_thien_hoanh_giam_cong"));      // chưa khảm: mH = 0

        var mob2 = CombatTestKit.Dummy("m2", 2, 0);
        var (w2, hero2, all2) = World(mob2);
        hero2.SkillLevels["duong_gia_06"] = 1;
        hero2.MatTich = Equip((5, false));                          // qd = 6 + 4 × 5 = 26
        Assert.True(w2.TryCast(hero2, Db.Skills["duong_gia_06"], null, 0, 0, out _, out err), err);
        CombatTestKit.Run(w2, hero2, all2.Skip(1), 1.7);
        Assert.Equal(0.26, mob2.GetEffectiveStats().ReduceNgoaiDmgOutPct, 6);
    }

    [Fact]
    public void ChienDinh_W9DurationReduceAndMp_UoKnockbackImmune()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_08"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_08"], null, 0, 0, out _, out var err), err);
        var s = hero.GetEffectiveStats();
        Assert.Equal(0, s.StunDurationReducePct, 6);
        Assert.Equal(0, s.KnockbackResistPct, 6);

        var (w2, hero2, _) = World();
        hero2.SkillLevels["duong_gia_08"] = 1;
        hero2.MatTich = Equip((7, true));                           // qd = 38, qo = 15
        Assert.True(w2.TryCast(hero2, Db.Skills["duong_gia_08"], null, 0, 0, out _, out err), err);
        s = hero2.GetEffectiveStats();
        Assert.Equal(0.46, s.StunDurationReducePct, 6);             // D4u = .08 + 38%
        Assert.Equal(0.46, s.WoundDurationReducePct, 6);
        Assert.Equal(0.46, s.ConfuseDurationReducePct, 6);
        Assert.Equal(15, s.ControlImmunePct, 6);
        Assert.Equal(1, s.KnockbackResistPct, 6);
    }

    [Fact]
    public void NguMa_W9TakeExtra_UoFourTicksOfSixtyFivePercent()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["duong_gia_11"] = 1;
        hero.MatTich = Equip((10, true));                           // qd = 30, qo = 65
        var hits = new List<double>();
        w.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.VictimId == "m").Select(h => h.Damage));
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_11"], null, 0, 0, out _, out var err), err);
        Assert.Empty(hits); // nb2tk: gồng 2 × 13 × flaj = .8125 s rồi mới nổ
        CombatTestKit.Run(w, hero, all.Skip(1), 0.85);
        Assert.Equal(0.30, mob.GetEffectiveStats().TakeExtraNgoaiPct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 4.5);
        Assert.Equal(5, hits.Count);
        // Đòn chính chưa dính Og (gắn sau VrK); mỗi nhịp = Dpf × 65%, chịu thêm 30% (Og), không nhân phụ hiệu.
        foreach (var t in hits.Skip(1)) Assert.Equal(hits[0] * 0.65 * 1.3, t, 3);
    }

    [Fact]
    public void BichNguyet_NeedsMount_AndAbOnlyWithW9()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_12"] = 1;
        hero.BaseStats.IsMounted = false;
        Assert.False(w.TryCast(hero, Db.Skills["duong_gia_12"], null, 0, 0, out _, out _));
        hero.BaseStats.IsMounted = true;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_12"], null, 0, 0, out _, out var err), err);
        Assert.Equal(0, hero.GetEffectiveStats().MienDichPct, 6);

        var (w2, hero2, _) = World();
        hero2.SkillLevels["duong_gia_12"] = 1;
        hero2.MatTich = Equip((11, false));
        Assert.True(w2.TryCast(hero2, Db.Skills["duong_gia_12"], null, 0, 0, out _, out err), err);
        Assert.Equal(1, hero2.GetEffectiveStats().MienDichPct, 6);
    }

    [Fact]
    public void DaoHai_UoImmuneToBadStatusAfterDash()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["duong_gia_09"] = 1;
        hero.MatTich = Equip((8, true));                            // qo = 5
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_09"], null, 4, 0, out _, out var err), err);
        Assert.False(Has(hero, "buff_dgt_dao_hai_mien"));
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "buff_dgt_dao_hai_mien");
        Assert.Equal(ControlStatus.Slow | ControlStatus.Stun | ControlStatus.Root | ControlStatus.Wounded | ControlStatus.Seal | ControlStatus.Confuse,
            b.Def.ImmuneControls);
        Assert.Equal(5, b.Def.Duration, 6);
    }
}
