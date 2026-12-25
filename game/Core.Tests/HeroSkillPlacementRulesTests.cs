using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Các luật đặt đòn đọc từ JASS mà phép so hình nộm đứng yên không thấy: nạn nhân di chuyển, phụ hiệu, đòn nối tiếp.</summary>
public class HeroSkillPlacementRulesTests
{
    private const double Step = 1 / 32.0;
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private sealed class FixedRoll : Random
    {
        private readonly double _value;
        public FixedRoll(double value) => _value = value;
        protected override double Sample() => _value;
        public override double NextDouble() => _value;
    }

    private static PathingMap Blocked() => new(4, 4, -128, -128, 64, Enumerable.Repeat((byte)PathingMap.NoWalkBit, 16).ToArray());

    [Fact]
    public void SteeringTurnsWithCursorAndUnlocksAfter128Steps()
    {
        var (w, hero, _) = World("duong_gia_12", NoProc, CombatTestKit.Dummy("far", 50, 0));
        Cast(w, hero, "duong_gia_12", 50, 0);
        w.Tick(1);
        Assert.Equal(9, hero.X, 8);
        Assert.False(w.TryCast(hero, Db.Skills["duong_gia_12"], null, 0, 0, out _, out _));
        w.SetSteeringAim(hero, 9, -50);
        w.Tick(3 - Step);
        Assert.True(hero.IsSteering);
        w.Tick(Step);
        Assert.Equal(-27, hero.Z, 8);
        Assert.False(hero.IsSteering);
    }

    [Fact]
    public void SteeringResetAndDeathReleaseControl()
    {
        var (w, hero, _) = World("duong_gia_12", NoProc, CombatTestKit.Dummy("far", 50, 0));
        Cast(w, hero, "duong_gia_12", 50, 0);
        w.SetSteeringAim(hero, double.NaN, -1);
        w.Tick(Step);
        Assert.Equal(18.0 / 64, hero.X, 8);
        w.ResetTransient();
        Assert.False(hero.IsSteering);
        Cast(w, hero, "duong_gia_12", 50, 0);
        hero.CurrentHp = 0;
        w.Tick(Step);
        Assert.False(hero.IsSteering);
        Assert.Equal(18.0 / 64, hero.X, 8);
    }

    private const double NoProc = 1 - 1e-9;

    private static (CombatWorld W, CombatEntity Hero, List<CombatEntity> All) World(string id, double roll, params CombatEntity[] foes)
    {
        var hero = CombatTestKit.Caster();
        hero.FreeCasting = true; hero.SkillCatalog = Db.Skills; hero.SkillLevels[id] = 1; hero.NoKhi = 10;
        hero.BaseStats.IsMounted = id.StartsWith("duong_gia");
        hero.BaseStats.BaoKich = 0;
        var all = new List<CombatEntity> { hero };
        all.AddRange(foes);
        foreach (var f in foes) { f.BaseStats.MaxHp = f.CurrentHp = 1e9; f.BaseStats.Element = ElementType.QuangHe; f.BaseStats.NgoaiPhong = f.BaseStats.NoiPhong = f.BaseStats.NeTranh = 0; }
        var w = new CombatWorld(Db.Skills, new FixedRoll(roll)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, string id, double x, double z, CombatEntity? target = null)
        => Assert.True(w.TryCast(hero, Db.Skills[id], target, x, z, out _, out var err), err);

    /// <summary>Chạy và ghi (giờ, máu mất) của một mục tiêu.</summary>
    private static List<(double T, double Loss)> Run(CombatWorld w, List<CombatEntity> all, CombatEntity watched, double seconds, Action<double>? each = null)
    {
        var losses = new List<(double, double)>();
        double hp = watched.CurrentHp;
        for (double t = 0; t < seconds; t += Step)
        {
            each?.Invoke(w.Time);
            foreach (var e in all.Take(1)) e.Tick(Step);
            w.Tick(Step);
            foreach (var e in all.Skip(1)) e.Tick(Step);
            if (hp - watched.CurrentHp > 1e-6) losses.Add((w.Time, hp - watched.CurrentHp));
            hp = watched.CurrentHp;
        }
        return losses;
    }

    private static double[] Times(List<(double T, double Loss)> hits) => hits.Select(h => Math.Round(h.T, 2)).ToArray();

    [Fact]
    public void DaiBiChu_KeepsHittingTheEnemiesCaughtAtTheEndOfTheChannel()
    {
        var caught = CombatTestKit.Dummy("caught", 3, 0);
        var late = CombatTestKit.Dummy("late", 40, 0);
        var (w, hero, all) = World("nga_my_12", NoProc, caught, late);
        Cast(w, hero, "nga_my_12", 3, 0);
        bool swapped = false;
        var hits = Run(w, all, caught, 16, t =>
        {
            if (swapped || t < 4.3) return;
            swapped = true;
            caught.X = 40; late.X = 3;      // người đã dính chạy khỏi vùng, kẻ khác bước vào
        });
        Assert.Equal(10, hits.Count);
        Assert.All(hits.Zip(hits.Skip(1)), p => Assert.Equal(1.0, p.Second.T - p.First.T, 3));
        Assert.Equal(1e9, late.CurrentHp);
    }

    [Fact]
    public void BichNguyet_SixHalfSecondHits_FinisherAheadAtFourSeconds_ThenSixRepeatsWhenItProcs()
    {
        var near = CombatTestKit.Dummy("near", 1, 0);
        var (w, hero, all) = World("duong_gia_12", NoProc, near);
        hero.FacingDeg = 0;
        // Đo riêng tâm đòn khi cả đường chạy bị chặn.
        w.Pathing = Blocked();
        Cast(w, hero, "duong_gia_12", 0, 0);
        var hits = Run(w, all, near, 12);
        Assert.Equal(new[] { .5, 1, 1.5, 2, 2.5, 3, 4 }, Times(hits));
        Assert.Equal(30.0 / 4.0, hits[6].Loss / hits[0].Loss, 6);

        // Tâm đòn kết cách 150wc3 = 2,34 m trước mặt, bán kính 3,90625 m: đứng xa 6 m trước mặt trúng, 2 m sau lưng thì không.
        var front = CombatTestKit.Dummy("front", 6, 0);
        var back = CombatTestKit.Dummy("back", -2, 0);
        (w, hero, all) = World("duong_gia_12", NoProc, front, back);
        w.Pathing = Blocked();
        hero.FacingDeg = 0;
        Cast(w, hero, "duong_gia_12", 0, 0);
        double backBefore = 0;
        Run(w, all, front, 5, t => { if (t < 3.6) backBefore = back.CurrentHp; });
        Assert.True(front.CurrentHp < 1e9);
        Assert.Equal(backBefore, back.CurrentHp);

        var proc = CombatTestKit.Dummy("proc", 1, 0);
        (w, hero, all) = World("duong_gia_12", 1e-9, proc);
        w.Pathing = Blocked();
        hero.FacingDeg = 0;
        Cast(w, hero, "duong_gia_12", 0, 0);
        var withProc = Run(w, all, proc, 12);
        Assert.Equal(new[] { .5, 1, 1.5, 2, 2.5, 3, 4, 5, 6, 7, 8, 9, 10 }, Times(withProc));
        Assert.All(withProc.Skip(7), h => Assert.Equal(withProc[6].Loss, h.Loss, 3));
    }

    [Fact]
    public void TayTuyKinh_EachSecondAddsATenthOfTheBaseHit()
    {
        var foe = CombatTestKit.Dummy("foe", 2, 0);
        var (w, hero, all) = World("thieu_lam_tt_13", NoProc, foe);
        Cast(w, hero, "thieu_lam_tt_13", 0, 0);
        var hits = Run(w, all, foe, 12);
        Assert.Equal(10, hits.Count);
        // Từ nhịp 2 mục tiêu còn chịu thêm 40% nội công của chính chiêu này.
        for (int k = 1; k < 10; k++) Assert.Equal((1 + 0.1 * k) * 1.4, hits[k].Loss / hits[0].Loss, 6);
    }

    [Theory]
    [InlineData("thieu_lam_06", "buff_thieu_lam_xa_than_thanh_phat")]
    [InlineData("vo_dang_tg_10", "buff_vdb_can_khon")]
    public void DashProc_MakesTheCasterImmune_NotTheVictim(string id, string buff)
    {
        foreach (var (roll, expected) in new[] { (1e-9, true), (NoProc, false) })
        {
            var foe = CombatTestKit.Dummy("foe", 5, 0);
            var (w, hero, all) = World(id, roll, foe);
            Cast(w, hero, id, 5, 0);
            Run(w, all, foe, 1);
            var held = hero.Buffs.ActiveBuffs.FirstOrDefault(b => b.Def.Id == buff);
            Assert.Equal(expected, held != null);
            if (held != null) Assert.Contains(held.Def.Modifiers, m => m.Stat == StatKey.MienDichPct && m.Value == 1);
            Assert.DoesNotContain(foe.Buffs.ActiveBuffs, b => b.Def.Id == buff);
        }
    }

    [Fact]
    public void GiangLong_PalmsIgnoreTheBuffTheyStart_ButKeepOtherDamageBonuses()
    {
        double FirstPalm(double otherBonus)
        {
            var foe = CombatTestKit.Dummy("foe", 4, 0);
            var (w, hero, all) = World("cai_bang_ty_13", NoProc, foe);
            hero.BaseStats.TangStNgoaiPct = otherBonus;
            double attack = hero.GetEffectiveStats().NgoaiCong;
            Cast(w, hero, "cai_bang_ty_13", 4, 0);
            var hits = Run(w, all, foe, 1);
            Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "khang_long_huu_hoi");
            return hits[0].Loss / attack;
        }
        double plain = FirstPalm(0);
        Assert.Equal(4.0 * 1.5, plain, 6);                 // 400% ×1,5 quái thường, không có +23%
        Assert.Equal(1.5, FirstPalm(0.5) / plain, 6);
    }

    [Fact]
    public void ConTran_OverlappingPillarsBothHit_AndTheCentreIsSafe()
    {
        // Giữa hai trụ vòng trong (60° và 120°): cách mỗi trụ 2,34 m; tâm trận cách trụ gần nhất 4,69 m.
        double y = 4.6875 * Math.Sin(Math.PI / 3);
        var between = CombatTestKit.Dummy("between", 0, -y);
        var single = CombatTestKit.Dummy("single", 9.375 + 2.5, 0);
        var centre = CombatTestKit.Dummy("centre", 0.1, 0);
        var (w, hero, all) = World("cai_bang_13", NoProc, between, single, centre);
        Cast(w, hero, "cai_bang_13", 0, 0);
        var hits = Run(w, all, between, 8);
        Assert.Equal(6, hits.Count);
        Assert.Equal(1e9, centre.CurrentHp);
        Assert.Equal(2.0, (1e9 - between.CurrentHp) / (1e9 - single.CurrentHp), 6);
    }

    [Fact]
    public void ToaTam_ExplodesWhereTheTargetStandsThen_AndNotAtAllIfItDied()
    {
        var target = CombatTestKit.Dummy("target", 4, 0);
        var bystander = CombatTestKit.Dummy("bystander", 20, 0);
        var (w, hero, all) = World("thuy_yen_ln_07", NoProc, target, bystander);
        Cast(w, hero, "thuy_yen_ln_07", 4, 0, target);
        target.X = 19;
        Assert.Equal(0.625, Run(w, all, bystander, 1)[0].T, 6);

        target = CombatTestKit.Dummy("target", 4, 0);
        bystander = CombatTestKit.Dummy("bystander", 5, 0);
        (w, hero, all) = World("thuy_yen_ln_07", NoProc, target, bystander);
        Cast(w, hero, "thuy_yen_ln_07", 4, 0, target);
        target.CurrentHp = 0;
        Assert.Empty(Run(w, all, bystander, 1));
    }

    [Fact]
    public void MiHoa_PushesAlongTheLiveFacing()
    {
        var foe = CombatTestKit.Dummy("foe", -2, 0);
        var (w, hero, all) = World("thuy_yen_05", NoProc, foe);
        Cast(w, hero, "thuy_yen_05", 0, 0);
        hero.FacingDeg = 90;                                // WC3 90° = −Z
        Run(w, all, foe, 1.9);
        Assert.Equal(-2, foe.X, 6);
        Assert.Equal(-2.34, foe.Z, 2);
    }

    [Theory]
    [InlineData("duong_mon_03", 6)]
    [InlineData("duong_mon_07", 12)]
    [InlineData("duong_mon_11", 30)]
    public void Traps_PoisonScalesWithTheNoiCongPotential_AndScanEverySevenTicks(string id, double scale)
    {
        var foe = CombatTestKit.Dummy("foe", 1, 0);
        var (w, hero, all) = World(id, NoProc, foe);
        hero.Potentials.NoiCong = 90;
        double docSat = hero.GetEffectiveStats().DocSat;
        Cast(w, hero, id, 5, 0);
        double placed = 0, tripped = 0;
        w.OnTrap += (_, what) => { if (what == "created") placed = w.Time; if (what == "triggered") tripped = w.Time; };
        var hits = Run(w, all, foe, 6);
        Assert.Equal(0.21875, tripped - placed, 6);
        Assert.Equal(scale * (90 + JassCombatCurves.StartingPotential) + docSat, hits[0].Loss, 6);
    }
}
