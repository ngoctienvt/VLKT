using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đường Môn Ám Khí (B2 = 9): yếu quyết trong hàm chiêu và phần dựng lại theo JASS (cao cấp: c2 = 5).</summary>
public class YeuQuyetDuongMonTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private const double WC = 1.0 / 64;

    private static MatTichMods Equip(params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, 9);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "duong_mon"; hero.Branch = "am_khi"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    private static BuffInstance? Buff(CombatEntity e, string id) => e.Buffs.ActiveBuffs.FirstOrDefault(b => b.Def.Id == id);

    /// <summary>Đặt bẫy về phía +X; bẫy nằm ở người thi triển + 50wc3, kẻ địch ở 1.5m giẫm vào.</summary>
    private static BuffInstance? TrapHit(string skillId, MatTichMods? m, string buffId, Action<CombatEntity, CombatWorld>? setup = null, double run = 2.6)
    {
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels[skillId] = 1;
        if (m != null) hero.MatTich = m;
        setup?.Invoke(hero, w);
        Assert.True(w.TryCast(hero, Db.Skills[skillId], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), run);
        Assert.Empty(w.Traps);
        return Buff(mob, buffId);
    }

    [Fact]
    public void DocThichCot_W9AddsTicks_UoScalesPoison()
    {
        var plain = TrapHit("duong_mon_03", null, "dot_dmak_doc_thich_cot")!;
        var yq = TrapHit("duong_mon_03", Equip((2, true)), "dot_dmak_doc_thich_cot")!;   // qd = 6, qo = 35
        Assert.Equal(6, plain.Def.Duration, 9);
        Assert.Equal(12, yq.Def.Duration, 9);
        Assert.Equal(1.35, yq.Def.TickDamage / plain.Def.TickDamage, 9);
    }

    [Fact]
    public void Traps_CapPerSkill_RefuseExtraCast()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_mon_07"] = 1;
        for (int i = 0; i < 2; i++)
        {
            Assert.True(w.TryCast(hero, Db.Skills["duong_mon_07"], null, 5, 0, out _, out var err), err);
            CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 2.2);
        }
        Assert.Equal(2, w.Traps.Count);
        Assert.All(w.Traps, t => { Assert.Equal(50 * WC, t.X, 6); Assert.Equal(0, t.Z, 6); Assert.Equal(90 * WC, t.Radius, 6); });
        Assert.False(w.TryCast(hero, Db.Skills["duong_mon_07"], null, 5, 0, out _, out var err2));
        Assert.Equal("Chỉ được đặt tối đa 2 Cạm Bẫy!", err2);
    }

    [Fact]
    public void TrapItemCost_TakesCoQuanOnRelease()
    {
        var (w, hero, _) = World();
        hero.FreeCasting = false;
        hero.Inventory = new Inventory();
        hero.Inventory.AddItem("orig_13_co_quan", 3);
        hero.SkillLevels["duong_mon_11"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_11"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 2.5);
        Assert.Equal(0, hero.Inventory.CountOf("orig_13_co_quan"));
        Assert.False(w.TryCast(hero, Db.Skills["duong_mon_11"], null, 5, 0, out _, out var err2));
        Assert.Equal("Yêu cầu 3 Cơ Quan để đặt cạm bẫy!", err2);
    }

    [Fact]
    public void CauHonTinh_YeuQuyetRaisesPoisonAndNgoaiTaken_SlowAuraReachesNeighbours()
    {
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var near = CombatTestKit.Dummy("n", 1.5, 10);
        var (w, hero, all) = World(mob, near);
        hero.SkillLevels["duong_mon_05"] = 1;
        hero.MatTich = Equip((4, true));                                    // qd = 30, qo = 25
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_05"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.6);
        var s = mob.GetEffectiveStats();
        Assert.Equal(0.30, s.TakeExtraPoisonPct, 9);
        Assert.Equal(0.25, s.TakeExtraNgoaiPct, 9);
        Assert.NotNull(Buff(near, "aura_slow_dmak_cau_hon_tinh"));
        Assert.Equal(0, near.GetEffectiveStats().TakeExtraPoisonPct, 9);
    }

    [Fact]
    public void XuyenTam_W9FasterTicks_DoatPhachMarkBoostsTicks()
    {
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["duong_mon_07"] = 1; hero.SkillLevels["duong_mon_08"] = 4;
        hero.MatTich = Equip((6, true));                                    // qd = 30 → 0.7s, 8 nhịp
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_07"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.3);
        var dot = Buff(mob, "dot_dmak_xuyen_tam_thich")!;
        Assert.Equal(0.7, dot.Def.TickInterval, 9);
        Assert.Equal(1.12 + 0.03 * 4, dot.Def.TickBonusMult, 9);
        double hp0 = mob.CurrentHp;
        mob.Buffs.Apply(new BuffDefinition { Id = "dmak_doat_phach_mark", IsDebuff = true, Duration = 30 }, hero.Id);
        CombatTestKit.Run(w, hero, all.Skip(1), 6.2);
        double perTick = dot.Def.TickDamage * 1.24;
        Assert.Equal(8 * perTick, hp0 - mob.CurrentHp, 3);
    }

    [Fact]
    public void DoatPhach_UoMarkCutsDodgeAndSpeed_W9WidensBurst()
    {
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var edge = CombatTestKit.Dummy("e", 50 * WC + 250 * WC * 1.3, 0);
        var (w, hero, all) = World(mob, edge);
        mob.BaseStats.NeTranh = 101;
        hero.SkillLevels["duong_mon_08"] = 1;
        hero.MatTich = Equip((7, true));                                    // qd = 40, qo = 60
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_08"], null, 5, 0, out _, out var err), err);
        double ne0 = mob.GetEffectiveStats().NeTranh;
        CombatTestKit.Run(w, hero, all.Skip(1), 2.6);
        Assert.NotNull(Buff(mob, "seal_dmak_doat_phach_phien"));
        Assert.NotNull(Buff(edge, "seal_dmak_doat_phach_phien"));
        Assert.Equal(ne0 - Math.Floor(0.6 * ne0), mob.GetEffectiveStats().NeTranh, 6);
        Assert.Equal(-0.3, Buff(mob, "dmak_doat_phach_mark")!.Def.Modifiers.Single(x => x.Stat == StatKey.TocChayPct).Value, 9);
    }

    [Fact]
    public void ToaMenh_RootFiveSeconds_PoisonThreeTicks_UoCutsDamageOut()
    {
        var plain = TrapHit("duong_mon_11", null, "dot_dmak_toa_menh_cham")!;
        Assert.Equal(3, plain.Def.Duration, 9);
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["duong_mon_11"] = 1;
        hero.MatTich = Equip((10, true));                                   // qd = 80, qo = 30
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_11"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.6);
        Assert.Equal(5, Buff(mob, "root_dmak_toa_menh_cham")!.Def.Duration, 9);
        Assert.Equal(1.8, Buff(mob, "dot_dmak_toa_menh_cham")!.Def.TickDamage / plain.Def.TickDamage, 9);
        Assert.Equal(0.3, mob.GetEffectiveStats().ReduceNgoaiDmgOutPct, 9);
        Assert.Equal(0.3, mob.GetEffectiveStats().ReduceNoiDmgOutPct, 9);
    }

    [Fact]
    public void BaoVu_JassStepTiming_ThirdStageDoubled()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["duong_mon_09"] = 1;
        var due = new List<(int eff, double t)>();
        w.OnStrike += r => due.Add((r.EffectIndex, Math.Round(w.Time, 4)));
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_09"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.6, 1.0 / 64);
        Assert.Equal(8, due.Count(d => d.eff == 0));
        Assert.Equal(3, due.Count(d => d.eff == 1));
        Assert.Equal(1, due.Count(d => d.eff == 2));
        var e = Db.Skills["duong_mon_09"].Effects;
        Assert.Equal(3.0 / 32, e[0].Delay, 9);
        Assert.Equal(30.0 / 32, e[1].Delay, 9);
        Assert.Equal(42.0 / 32, e[2].Delay, 9);
        Assert.Equal(2 * (4.2 + 1.8 * 1), e[2].StatScale + e[2].StatScalePerLevel * 1, 9);
        Assert.All(e, x => Assert.Equal(1.75, x.Procs[0].DamageMultiplier, 9));
    }

    [Fact]
    public void BaoVu_UoArmorCompensation_W9DamageAndProcFromSlot10()
    {
        var m = Equip((8, true), (9, false), (5, false));                   // ô 9 qd 50 qo 18; ô 10 qd 5; ô 6 W9
        var c = MatTichSkillMods.Apply(Db.Skills["duong_mon_09"], m, () => 0);
        foreach (var e in c.Effects)
        {
            Assert.Equal(18, e.ArmorCompensationChancePct, 9);
            Assert.Equal(3, e.ArmorCompensationCap, 9);
            Assert.Equal(0.75, e.ArmorCompensationFactor, 9);
            Assert.Equal(7 + m.Qd(10), e.Procs[0].ChanceBase, 9);
            Assert.Equal(15, e.CoatingChancePct, 9);
        }
        Assert.Equal(1.4 * 1.5, c.Effects[0].StatScale, 9);
    }

    [Fact]
    public void MuiTenVaManThien_ProcBonuses()
    {
        var m = Equip((3, true), (11, true));                                // ô 4 qd 30 qo 20; ô 12 qd 50 qo 16
        var c4 = MatTichSkillMods.Apply(Db.Skills["duong_mon_04"], m, () => 0);
        Assert.Equal(27, c4.Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(2.1 * 1.3, c4.Effects[0].StatScale, 9);
        var c12 = MatTichSkillMods.Apply(Db.Skills["duong_mon_12"], m, () => 0);
        Assert.Equal(23, c12.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(c12.Effects[0].Procs[0].NoCap);
        Assert.Equal(2.8 * 1.5, c12.Effects[0].StatScale, 9);
        Assert.Equal(5, Db.Skills["duong_mon_12"].ItemCost!.Count);
        Assert.Equal("orig_14_am_khi", Db.Skills["duong_mon_09"].ItemCost!.ItemId);
    }

    [Fact]
    public void HamSa_UoPoisonsBasicAttacker()
    {
        var mob = CombatTestKit.Dummy("m", 1, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["duong_mon_10"] = 1;
        var hits = new List<double>();
        w.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.VictimId == "m").Select(h => h.Damage));
        w.ReactToBasicAttack(mob, hero);
        Assert.Empty(hits);
        hero.MatTich = Equip((9, true));                                    // qo = 18
        w.ReactToBasicAttack(mob, hero);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.1);
        Assert.Single(hits);
        var st = hero.GetEffectiveStats();
        double flat = 18 * (hero.Potentials.NoiCong + JassCombatCurves.StartingPotential);
        Assert.Equal(Math.Round((flat + st.DocSat) * (1 + st.TiLeDocSatPct) / (1 + Math.Max(0, mob.GetEffectiveStats().KhangDocPct)), 2), hits[0], 2);
    }

    [Fact]
    public void HapTinh_FiveBlades_DotDrainsAndHealsCaster()
    {
        var a = CombatTestKit.Dummy("a", 3, 0);
        var b = CombatTestKit.Dummy("b", 3 * Math.Cos(36 * Math.PI / 180), -3 * Math.Sin(36 * Math.PI / 180));
        var (w, hero, all) = World(a, b);
        hero.SkillLevels["duong_mon_13"] = 1;
        hero.FreeCasting = false; hero.Inventory = new Inventory(); hero.Inventory.AddItem("orig_13_co_quan", 5);
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_13"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.75);
        Assert.Equal(0, hero.Inventory.CountOf("orig_13_co_quan"));
        var dot = Buff(a, "dot_dmak_hap_tinh")!;
        Assert.NotNull(Buff(b, "dot_dmak_hap_tinh"));
        Assert.Equal(8, dot.Def.Duration, 9);
        Assert.Equal(1.5, dot.Def.NonBossTickMult, 9);
        hero.CurrentHp = 1; hero.CurrentMp = 0;
        double hpA = a.CurrentHp;
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0);
        var hs = hero.GetEffectiveStats();
        Assert.True(hero.CurrentHp >= 1 + 0.15 * hs.MaxHp - 1e-6);
        Assert.True(hero.CurrentMp >= 0.15 * hs.MaxMp - 1e-6);
        int n = a.Buffs.ActiveBuffs.Count(x => x.Def.Id == "dot_dmak_hap_tinh");
        Assert.Equal(5, n);
        Assert.Equal(n * dot.Def.TickDamage * 1.5, hpA - a.CurrentHp, 3);
    }
}
