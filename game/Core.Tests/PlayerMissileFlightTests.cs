using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đường đạn của các kỹ năng người chơi đối chiếu với hàm bay trong map gốc (1 flaj = 0,03125 s, 64wc3 = 1 m).</summary>
public sealed class PlayerMissileFlightTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private sealed class FixedRandom(double sample) : Random
    {
        protected override double Sample() => sample;
        public override double NextDouble() => sample;
        public override int Next() => (int)(sample * int.MaxValue);
        public override int Next(int max) => (int)(sample * max);
        public override int Next(int min, int max) => min + (int)(sample * (max - min));
    }

    private const double NoProc = 1 - 1e-9;

    private sealed record Hit(string Id, int Effect, double Time, double Damage);

    private static (List<Hit> Hits, List<(double Time, MissileLaunchDto Launch)> Launches) Cast(string id, Random rng, params double[] distancesWc3)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = Db.Skills[id].SectId; hero.Branch = Db.Skills[id].Branch;
        hero.CurrentMp = 1e6; hero.FreeCasting = true; hero.BaseStats.BaoKich = 0; hero.BaseStats.IsMounted = id.StartsWith("duong_gia");
        hero.SkillCatalog = Db.Skills; hero.SkillLevels[id] = 1;
        var foes = distancesWc3.Select(d => CombatTestKit.Dummy($"d{d}", d / 64, 0)).ToList();
        foreach (var f in foes) f.BaseStats.KnockbackResistPct = 1;
        var all = foes.Prepend(hero).ToList();
        var w = new CombatWorld(Db.Skills, rng) { EntitySource = () => all };
        SatisfyCombo(hero, id);
        foreach (var e in all) w.Register(e);
        var hits = new List<Hit>();
        var launches = new List<(double, MissileLaunchDto)>();
        w.OnStrike += r => hits.AddRange(r.Hits.Select(h => new Hit(h.VictimId, r.EffectIndex, w.Time, h.Damage)));
        w.OnMissileLaunch += l => launches.Add((w.Time, l));
        Assert.True(w.TryCast(hero, Db.Skills[id], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, foes, 6, 0.03125);
        return (hits, launches);
    }

    private static void SatisfyCombo(CombatEntity hero, string id)
    {
        hero.NoKhi = 10;
        foreach (var opener in Db.Skills[id].RequiresComboFrom) hero.ComboWindows[opener] = (0, 5);
    }

    [Theory]
    // Bước bay chạm mục tiêu gần và xa: chênh số bước × 0,03125 s.
    [InlineData("vo_dang_11", 0, 285, 685, 20)]     // zBE/jE7u: 70 + 20k, r120: bước 5 và 25
    [InlineData("thuy_yen_ln_10", 0, 225, 825, 20)] // zm8/vGk6: 30k, r200: bước 1 và 21
    [InlineData("ngu_doc_07", 1, 180, 740, 16)]     // zn6/iSys: 50 + 35k, r100: bước 1 và 17
    [InlineData("duong_mon_09", 2, 170, 970, 32)]   // znk/xvfu: 50 + 25k, r100: bước 1 và 33
    [InlineData("cai_bang_ty_13", 3, 390, 1290, 29)] // zEM/zvtn: 30k, r400: bước 1 và 30
    [InlineData("duong_gia_ck_13", 0, 390, 1590, 24)] // zFX/bEw0: 50k, r350: bước 1 và 25
    [InlineData("duong_mon_13", 0, 250, 1050, 79)]   // zEJ/rOgx: 50 + 10k, r200: bước 1 và 80
    [InlineData("minh_giao_08", 0, 230, 870, 20)]    // zFS/sEbzf: 50 + 32k, r150
    [InlineData("nga_my_tg_10", 0, 200, 1100, 30)]   // zm0/fp198: 30k, r180
    [InlineData("thieu_lam_vt_11", 0, 210, 510, 15)] // zcN/zcu2g: 20k, r200
    [InlineData("thieu_lam_vt_13", 2, 420, 1320, 30)] // zmX/jG1f: 100 + 30k, r300
    [InlineData("vo_dang_tg_04", 0, 170, 1070, 30)]  // zBT/uur29: 50 + 30k, r100
    [InlineData("vo_dang_04", 0, 120, 1020, 30)]     // zOF/cWu6v: 30k, r100
    public void MissileCrossesTheGapInTheOriginalNumberOfSteps(string id, int effect, double near, double far, int steps)
    {
        var hits = Cast(id, new FixedRandom(NoProc), near, far).Hits.Where(h => h.Effect == effect).ToList();
        double t0 = hits.Where(h => h.Id == $"d{near}").Min(h => h.Time), t1 = hits.Where(h => h.Id == $"d{far}").Min(h => h.Time);
        Assert.Equal(steps * 0.03125, t1 - t0, 6);
    }

    [Theory]
    // Tầm trúng = khoảng lệch xuất phát + số bước × bước + bán kính.
    [InlineData("vo_dang_11", 0, 1090)]     // 70 + 45 × 20 + 120
    [InlineData("thuy_yen_ln_10", 0, 1100)] // 30 × 30 + 200
    [InlineData("ngu_doc_07", 1, 850)]      // 50 + 20 × 35 + 100
    [InlineData("duong_mon_09", 2, 1150)]   // 50 + 40 × 25 + 100
    [InlineData("cai_bang_ty_13", 3, 1900)]  // 50 × 30 + 400
    [InlineData("duong_gia_ck_13", 0, 1850)] // 30 × 50 + 350
    [InlineData("duong_mon_13", 0, 1750)]    // 50 + 150 × 10 + 200
    [InlineData("minh_giao_08", 0, 1096)]    // 50 + 28 × 32 + 150
    [InlineData("nga_my_tg_10", 0, 1380)]    // 40 × 30 + 180
    [InlineData("thieu_lam_vt_11", 0, 600)]  // 20 × 20 + 200
    [InlineData("thieu_lam_vt_13", 2, 1900)] // 100 + 50 × 30 + 300
    [InlineData("vo_dang_tg_04", 0, 1140)]   // 50 + 33 × 30 + 100
    [InlineData("vo_dang_04", 0, 1090)]      // 33 × 30 + 100
    public void MissileReachMatchesTheOriginal(string id, int effect, double reach)
    {
        Assert.Contains(Cast(id, new FixedRandom(NoProc), reach - 5).Hits, h => h.Effect == effect);
        Assert.DoesNotContain(Cast(id, new FixedRandom(NoProc), reach + 5).Hits, h => h.Effect == effect);
    }

    [Fact]
    public void PoisonBladesLeaveEverySevenTicks()
    {
        // kMndv: bộ đếm .2 s trừ dần 0,03125 nên mỗi nhịp dài 7 flaj; nhịp 1-5 đao nhỏ, nhịp 7 đao lớn. iSys quét sau một flaj.
        var hits = Cast("ngu_doc_07", new FixedRandom(NoProc), 180).Hits;
        Assert.Equal(new[] { 8, 15, 22, 29, 36, 50 }, hits.Select(h => (int)Math.Round(h.Time / 0.03125)).ToArray());
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 1 }, hits.Select(h => h.Effect).ToArray());
    }

    [Fact]
    public void PearBlossomNeedlesSpreadPerStageAndTheLastFliesStraight()
    {
        // jQzce: mZ = -2..2; 8 mũi đầu lệch mZ × 4°, 3 mũi sau mZ × 2°, mũi cuối đúng hướng.
        var angles = new[] { new HashSet<double>(), new HashSet<double>(), new HashSet<double>() };
        for (int seed = 0; seed < 40; seed++)
        {
            var launches = Cast("duong_mon_09", new Random(seed)).Launches;
            Assert.Equal(new[] { 8, 3, 1 }, launches.GroupBy(l => l.Launch.EffectIndex).OrderBy(g => g.Key).Select(g => g.Count()).ToArray());
            foreach (var (_, l) in launches) angles[l.EffectIndex].Add(Math.Round(l.AngleDeg, 6) + 0.0);
        }
        Assert.Equal(new double[] { -8, -4, 0, 4, 8 }, angles[0].Order());
        Assert.Equal(new double[] { -4, -2, 0, 2, 4 }, angles[1].Order());
        Assert.Equal(new double[] { 0 }, angles[2]);
    }

    [Fact]
    public void PearBlossomProcStillMultipliesItsNeedle()
    {
        double Last(double sample) => Cast("duong_mon_09", new FixedRandom(sample), 170).Hits.Single(h => h.Effect == 2).Damage;
        Assert.Equal(1.75, Last(0.05) / Last(NoProc), 6);
    }

    [Theory]
    [InlineData("duong_mon_09")]
    [InlineData("duong_gia_ck_03")]
    [InlineData("duong_gia_ck_04")]
    [InlineData("duong_gia_ck_13")]
    [InlineData("cai_bang_ty_13")]
    public void LockedVolleyFollowsTheAim(string id)
    {
        // Nhắm lên trục -Z: góc WC3 90 độ.
        var hero = CombatTestKit.Caster();
        hero.SectId = Db.Skills[id].SectId; hero.Branch = Db.Skills[id].Branch;
        hero.CurrentMp = 1e6; hero.FreeCasting = true; hero.BaseStats.IsMounted = id.StartsWith("duong_gia");
        hero.SkillCatalog = Db.Skills; hero.SkillLevels[id] = 1;
        var w = new CombatWorld(Db.Skills, new FixedRandom(NoProc)) { EntitySource = () => new[] { hero } };
        w.Register(hero);
        var angles = new List<double>();
        w.OnMissileLaunch += l => angles.Add(l.AngleDeg);
        Assert.True(w.TryCast(hero, Db.Skills[id], null, 0, -5, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 4, 0.03125);
        Assert.NotEmpty(angles);
        // Hồi Long Tiễn quay đầu bắn: điểm ngắm là hướng mặt, tên bay ngược lại.
        double want = id == "duong_gia_ck_04" ? 270 : 90;
        Assert.All(angles, a => Assert.InRange((a % 360 + 360) % 360, want - 25, want + 25));
    }

    private static int[] Ticks(IEnumerable<Hit> hits) => hits.Select(h => (int)Math.Round(h.Time / 0.03125)).ToArray();

    [Fact]
    public void FirstScanComesOneTickAfterLaunch()
    {
        // Mọi hàm bay chạy Vfw(flaj): bước đầu ở nhịp kế tiếp, không trúng ngay lúc phóng.
        Assert.Equal(1, Ticks(Cast("thieu_lam_vt_11", new FixedRandom(NoProc), 100).Hits)[0]);
        Assert.Equal(1, Ticks(Cast("nga_my_tg_10", new FixedRandom(NoProc), 100).Hits)[0]);
    }

    [Fact]
    public void PhoenixArrowLeavesAfterTwoSeconds() =>
        // spvl5: 4 × 16 flaj rồi zFX; bEw0 quét ở flaj 65.
        Assert.Equal(65, Ticks(Cast("duong_gia_ck_13", new FixedRandom(NoProc), 200).Hits)[0]);

    [Fact]
    public void KasayaHitsOnceThenThreeMoreTimesOnTheSameVictim()
    {
        // iM80c trúng ở bước 1, zFp thêm 3 đòn mỗi 4 flaj; kẻ địch xa trúng muộn hơn 20 bước.
        var hits = Cast("thieu_lam_tt_08", new FixedRandom(NoProc), 320, 920).Hits;
        Assert.Equal(new[] { 1, 5, 9, 13 }, Ticks(hits.Where(h => h.Id == "d320")));
        Assert.Equal(new[] { 21, 25, 29, 33 }, Ticks(hits.Where(h => h.Id == "d920")));
        Assert.Single(hits.Select(h => Math.Round(h.Damage, 6)).Distinct());
    }

    [Fact]
    public void ShieldFiresNineArrowsEverySecondForFiveSeconds()
    {
        // pGt3: nhịp 1, 33, 65, 97, 129, mỗi lần 9 tên cách nhau 10 độ.
        var launches = Cast("duong_gia_ck_10", new FixedRandom(NoProc)).Launches;
        Assert.Equal(new[] { 1, 33, 65, 97, 129 }, launches.Select(l => (int)Math.Round(l.Time / 0.03125)).Distinct().ToArray());
        Assert.All(launches.GroupBy(l => l.Time), g => Assert.Equal(
            new double[] { -40, -30, -20, -10, 0, 10, 20, 30, 40 }, g.Select(l => Math.Round(l.Launch.AngleDeg - g.Average(x => x.Launch.AngleDeg), 6) + 0.0).Order()));
    }

    [Fact]
    public void PurifyingArrowOpensItsZoneAtTheFirstEnemy()
    {
        // zEo/il1z0: 100 + 30k, quét r80; địch ở 460 bị chạm ở bước 10 (400): vùng r300 trúng địch ở 690, không tới 710.
        var hits = Cast("duong_gia_ck_07", new FixedRandom(NoProc), 460, 690, 710).Hits;
        Assert.Equal(11, Ticks(hits)[0]); // vùng mở ở bước 10, jhlwc quét sau một flaj
        Assert.Contains(hits, h => h.Id == "d690");
        Assert.DoesNotContain(hits, h => h.Id == "d710");
    }

    [Fact]
    public void EighteenPalmsSwayByMultiplesOfSevenDegrees()
    {
        // nfk4z: GetRandomInt(-3,3) × 7 cho 17 chưởng đầu, mỗi chưởng cách 5 flaj.
        var angles = new HashSet<double>();
        for (int seed = 0; seed < 12; seed++)
        {
            var launches = Cast("cai_bang_ty_13", new Random(seed)).Launches;
            Assert.Equal(Enumerable.Range(1, 17).Select(k => k * 5), launches.Select(l => (int)Math.Round(l.Time / 0.03125)));
            foreach (var (_, l) in launches) angles.Add(Math.Round(l.AngleDeg, 6) + 0.0);
        }
        Assert.Equal(new double[] { -21, -14, -7, 0, 7, 14, 21 }, angles.Order());
    }

    [Fact]
    public void StreamingArrowsFlyThirtyPerTick()
    {
        // zdy/uOil: góc lệch 0 → xuất phát 100, 30wc3/flaj × 30, r150.
        var rng = new FixedRandom(.5);
        var hits = Cast("duong_gia_ck_11", rng, 290, 770).Hits;
        double near = hits.Where(h => h.Id == "d290").Min(h => h.Time), far = hits.Where(h => h.Id == "d770").Min(h => h.Time);
        Assert.Equal(16 * 0.03125, far - near, 6);
        Assert.NotEmpty(Cast("duong_gia_ck_11", rng, 1149).Hits);
        Assert.Empty(Cast("duong_gia_ck_11", rng, 1151).Hits);
    }
}
