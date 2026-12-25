using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class LinhDieuTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all, List<(double t, StrikeRecord r)> strikes)
        World(LinhDieuState? ld, int seed = 5, double hoaGiai = 0)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thuy_yen"; hero.Branch = "linh_nu";
        hero.LinhDieu = ld;
        hero.CurrentMp = 1e6;
        var mob = CombatTestKit.Dummy("m", 4, 0);
        mob.BaseStats.HoaGiaiNguHanhPct = hoaGiai;
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(seed)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        w.Register(hero); w.Register(mob);
        var strikes = new List<(double, StrikeRecord)>();
        w.OnStrike += r => strikes.Add((w.Time, r));
        return (w, hero, mob, all, strikes);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, CombatEntity target, int lv = 1)
    {
        hero.SkillLevels[id] = lv;
        Assert.True(w.TryCast(hero, Db.Skills[id], target, target.X, target.Z, out _, out var err), err);
    }

    [Fact]
    public void Rules_MatQuaBands_ElementFruit_Hunger()
    {
        var st = new LinhDieuState();
        Assert.Equal(1, st.Level); Assert.Equal(100, st.Hunger); Assert.Equal(ElementType.VoHe, st.ElementType);
        Assert.Equal(30, LinhDieuRules.Bonus(st));
        Assert.Equal("Bạch Linh Điêu", LinhDieuRules.Title(st));   // DMy[0] = "Bạch "

        // Mật Quả cấp 2 khi cấp 1: chỉ +20 đói, không lên cấp.
        Assert.Null(LinhDieuRules.Feed(st, 385, out _));
        Assert.Equal(1, st.Level); Assert.Equal(120, st.Hunger);

        st.Level = 19;
        Assert.Equal("Linh đã phục dụng Mật Quả tăng đến cấp độ: 20", LinhDieuRules.Feed(st, 384, out bool evolved));
        Assert.True(evolved);
        Assert.Equal("e00C", LinhDieuRules.UnitId(st));
        Assert.Equal(20 * 30 + 2 * 200, LinhDieuRules.Bonus(st));
        LinhDieuRules.Feed(st, 384, out evolved);                 // 20 → 21 vẫn bằng Mật Quả cấp 1 (c2 <= 20)
        Assert.Equal(21, st.Level); Assert.False(evolved);
        Assert.Null(LinhDieuRules.Feed(st, 384, out _));          // 21: ngoài khoảng cấp 1
        st.Level = 99;
        Assert.NotNull(LinhDieuRules.Feed(st, 388, out _));       // c2 <= 99 → tối đa cấp 100
        Assert.Null(LinhDieuRules.Feed(st, 388, out _));
        Assert.Equal(100, st.Level);
        Assert.Equal("e00I", LinhDieuRules.UnitId(st));

        LinhDieuRules.Feed(st, 391, out _);                       // Quế Hoa Ngư → Thủy
        Assert.Equal(ElementType.Thuy, st.ElementType);
        Assert.Equal("Huyền Sương Thất Thải Linh Điêu", LinhDieuRules.Title(st));

        st.Hunger = 1;
        for (int i = 0; i < 179; i++) Assert.False(LinhDieuRules.Second(st));
        Assert.True(LinhDieuRules.Second(st));
        Assert.Equal(0, st.Hunger);
        Assert.Equal(0, LinhDieuRules.Bonus(st));
    }

    [Fact]
    public void HasLinhDieu_OnlyThuyYenLinhNu()
    {
        var e = new CombatEntity { SectId = "thuy_yen", Branch = "linh_nu" };
        Assert.True(LinhDieuRules.HasLinhDieu(e, Db.Skills));
        e.Branch = "khac";
        Assert.False(LinhDieuRules.HasLinhDieu(e, Db.Skills));
        e.LinhDieu = new LinhDieuState(); e.SkillCatalog = Db.Skills;
        Assert.Null(e.ActiveLinhDieu);
    }

    private static List<double> WaveDamage(LinhDieuState? ld, int seed, out List<double> times, out List<bool> crits)
    {
        var (w, hero, mob, all, strikes) = World(ld, seed);
        Cast(w, hero, "thuy_yen_ln_03", mob);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.2, 0.01);
        times = strikes.Select(s => s.t).ToList();
        crits = strikes.Select(s => s.r.Hits.Single().IsCrit).ToList();
        return strikes.Select(s => s.r.Hits.Single().Damage).ToList();
    }

    [Fact]
    public void LuuThuy_FourHitsEverySevenTicks_LinhDieuAddsToInternalAttack_ProcOnlyOnLast()
    {
        var plain = WaveDamage(null, 5, out var times, out var crits);
        Assert.Equal(4, plain.Count);
        for (int i = 0; i < 4; i++) Assert.InRange(times[i], 0.21875 * (i + 1) - 1e-6, 0.21875 * (i + 1) + 0.0101);

        // Linh Điêu cấp 25, còn no: z8y cộng 25×30 + 2×200 = 1150 vào công kích nội công.
        var ld = new LinhDieuState { Level = 25, Hunger = 50 };
        var withLd = WaveDamage(ld, 5, out _, out _);
        // Mục tiêu không phòng thủ: mỗi đòn thêm đúng hệ số (1.4 + .6×1 = 2.0) × 1150.
        for (int i = 0; i < 4; i++) Assert.Equal(plain[i] + 2.0 * 1150, withLd[i], 1);
        var hungry = WaveDamage(new LinhDieuState { Level = 25, Hunger = 0 }, 5, out _, out _);
        Assert.Equal(plain, hungry);

        // Phụ hiệu Lưu Thủy Vô Tình (×2) chỉ nhân vào đòn thứ 4.
        bool sawProc = false;
        for (int seed = 1; seed <= 60; seed++)
        {
            var d = WaveDamage(null, seed, out _, out var c);
            double basis = d.Where((x, i) => i < 3 && !c[i]).DefaultIfEmpty(-1).First();
            if (basis < 0) continue;
            for (int i = 0; i < 3; i++) if (!c[i]) Assert.Equal(basis, d[i], 1);
            if (!c[3] && Math.Abs(d[3] - 2 * basis) < 1) sawProc = true;
            else if (!c[3]) Assert.Equal(basis, d[3], 1);
        }
        Assert.True(sawProc);
    }

    [Fact]
    public void ElementFromLinhDieu_TuKimCounter_Times1_5()
    {
        // Hóa giải ngũ hành 50% chỉ áp khi đòn mang hệ: Vô hệ không giảm, Kim thì giảm.
        double Hit(int element)
        {
            var (w, hero, mob, all, strikes) = World(new LinhDieuState { Level = 1, Hunger = 0, Element = element }, 9, hoaGiai: 0.5);
            Cast(w, hero, "thuy_yen_ln_07", mob);
            CombatTestKit.Run(w, hero, all.Skip(1), 0.7);   // nổ 20 flaj sau khi thi triển
            return strikes.Where(s => s.r.EffectIndex == 0 && s.r.Wave == 0).Select(s => s.r.Hits.Single()).Single().Damage;
        }
        double vo = Hit(0), moc = Hit(2), kim = Hit(1);
        Assert.Equal(vo * 0.5 * DamageCalculator.GetElementMultiplier(ElementType.Kim, ElementType.VoHe), kim, 1);
        Assert.Equal(vo * 0.5 * 1.3 * DamageCalculator.GetElementMultiplier(ElementType.Moc, ElementType.VoHe), moc, 1);   // Thanh Mộc ×1.3
    }

    [Fact]
    public void TamLoan_PoisonTenTicks_NoiCongPlusDocSatPlusLinhDieu_MocTimes1_3()
    {
        double Poison(int element)
        {
            var (w, hero, mob, all, _) = World(new LinhDieuState { Level = 25, Hunger = 50, Element = element }, 4);
            hero.Potentials.NoiCong = 90;
            Cast(w, hero, "thuy_yen_ln_07", mob);
            CombatTestKit.Run(w, hero, all.Skip(1), 0.7);
            double after = mob.CurrentHp;
            CombatTestKit.Run(w, hero, all.Skip(1), 10.2);
            return after - mob.CurrentHp;
        }
        var h = CombatTestKit.Caster();
        double tick = (35 + 5) * (90 + JassCombatCurves.StartingPotential) + h.GetEffectiveStats().DocSat + 1150;
        Assert.Equal(10 * tick, Poison(0), 4);
        Assert.Equal(10 * tick * 1.3, Poison(2), 4);
    }

    [Fact]
    public void LuuThuyHoiSinh_HuyenSuongHeals5Pct()
    {
        double Heal(int element)
        {
            var (w, hero, mob, all, _) = World(new LinhDieuState { Element = element });
            hero.SkillLevels["thuy_yen_ln_12"] = 1;
            double max = hero.GetEffectiveStats().MaxHp;
            hero.CurrentHp = max * 0.5;
            CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 10.55, 0.05);   // (22 − 1) × 0,5 giây
            return (hero.CurrentHp - max * 0.5) / max;
        }
        Assert.Equal(0.03, Heal(0), 6);
        Assert.Equal(0.05, Heal(3), 6);
    }
}
