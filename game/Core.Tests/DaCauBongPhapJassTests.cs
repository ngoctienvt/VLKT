using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đả Cẩu Bổng Pháp (aaqjk / ft9k8 / zc1): tâm đòn, nhịp đánh và Thiên Hạ Vô Cẩu nhân cả hai thức.</summary>
public class DaCauBongPhapJassTests
{
    private const string Id = "cai_bang_11";
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    /// <summary>procBonus -1: không bao giờ phát động; +1: chạm trần 80%.</summary>
    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all, List<string> names) World(
        int seed, double procBonus, params CombatEntity[] dummies)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "cai_bang"; hero.Branch = "o_y"; hero.FreeCasting = true;
        hero.SkillCatalog = Db.Skills;
        hero.SkillLevels[Id] = 1;
        hero.Potentials.ThanPhap = 140;                       // +10 có sẵn = 150 → floor(150/15) = 10%
        hero.BaseStats.TiLePhatDongPhuPct = procBonus;
        var all = new List<CombatEntity> { hero };
        all.AddRange(dummies);
        var w = new CombatWorld(Db.Skills, new Random(seed)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        var names = new List<string>();
        w.OnProcText += p => names.Add(p.Text);
        return (w, hero, all, names);
    }

    private static double Lost(CombatEntity e) => 1_000_000 - e.CurrentHp;

    /// <summary>Tổng sát thương thức 1 (4 đợt) và thức 2 lên hình nộm đứng ngay tâm.</summary>
    private static (double form1, double form2, int procs) Cast(int seed, double procBonus)
    {
        var d = CombatTestKit.Dummy("d", 4, 0);
        var (w, hero, all, names) = World(seed, procBonus, d);
        // Bạo kích luôn còn tối thiểu 5% (zql) và nhân 1,5: chia lại để so hệ số chiêu.
        var forms = new double[2];
        w.OnStrike += s => forms[s.EffectIndex] += s.Hits.Sum(h => h.IsCrit ? h.Damage / 1.5 : h.Damage);
        Assert.True(w.TryCast(hero, Db.Skills[Id], null, 7, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.7, 0.01);
        return (forms[0], forms[1], names.Count(n => n == "Thiên Hạ Vô Cẩu"));
    }

    [Fact]
    public void ThienHaVoCau_RollsOnce_AndMultipliesBothForms()
    {
        var plain = Cast(1, -1);
        Assert.Equal(0, plain.procs);
        Assert.Equal(plain.form1 / 4 * 12 / 8, plain.form2, 3);   // 800% × 4 đợt, 1200% × 1 đợt
        int hit = 0, miss = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            var c = Cast(seed, 1);
            double mult = c.procs == 1 ? 1.10 : 1.0;
            Assert.InRange(c.procs, 0, 1);
            Assert.Equal(plain.form1 * mult, c.form1, 3);
            Assert.Equal(plain.form2 * mult, c.form2, 3);
            if (c.procs == 1) hit++; else miss++;
        }
        Assert.True(hit > 0 && miss > 0, $"{hit}/{miss}");
    }

    [Fact]
    public void Hits_StartAt024_ThenFinisherAt144()
    {
        var d = CombatTestKit.Dummy("d", 4, 0);
        var (w, hero, all, _) = World(1, -1, d);
        Assert.True(w.TryCast(hero, Db.Skills[Id], null, 4, 0, out _, out var err), err);
        var times = new List<double>();
        double before = Lost(d);
        for (int i = 1; i <= 170; i++)
        {
            CombatTestKit.Run(w, hero, all.Skip(1), 0.01, 0.01);
            if (Lost(d) > before) { times.Add(i * 0.01); before = Lost(d); }
        }
        Assert.Equal(5, times.Count);
        var expected = new[] { 0.24, 0.48, 0.72, 0.96, 1.44 };
        for (int i = 0; i < 5; i++) Assert.InRange(times[i], expected[i] - 1e-6, expected[i] + 0.0201);
    }

    [Theory]
    [InlineData(1)]    // chuột sát người
    [InlineData(20)]   // chuột rất xa: tâm vẫn cố định
    public void Centers_AreFixedAheadOfCaster(double aimX)
    {
        // Thức 1: tâm 3,90625 m, r 4,375 → tới 8,28 m. Thức 2: tâm 5,234375 m, r 5,625 → tới 10,86 m, sau lưng 0,39 m.
        var both = CombatTestKit.Dummy("both", 8.2, 0);
        var finisherOnly = CombatTestKit.Dummy("finisher", 10.8, 0);
        var outside = CombatTestKit.Dummy("outside", 10.95, 0);
        var formOneBack = CombatTestKit.Dummy("back", -0.43, 0);
        var (w, hero, all, _) = World(1, -1, both, finisherOnly, outside, formOneBack);
        Assert.True(w.TryCast(hero, Db.Skills[Id], null, aimX, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.2, 0.01);
        Assert.True(Lost(both) > 0);
        Assert.True(Lost(formOneBack) > 0);
        Assert.Equal(0, Lost(finisherOnly));
        double backAfterForm1 = Lost(formOneBack);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5, 0.01);
        Assert.True(Lost(finisherOnly) > 0);
        Assert.Equal(0, Lost(outside));
        Assert.Equal(backAfterForm1, Lost(formOneBack));
    }

    [Fact]
    public void Content_StunAndTooltip_FollowJass()
    {
        var sk = Db.Skills[Id];
        Assert.Equal((1.0, 30.0), (sk.Effects[0].HitBuffs[0].Duration, sk.Effects[0].HitBuffs[0].ControlRatePct));
        Assert.Equal((2.0, 100.0), (sk.Effects[1].HitBuffs[0].Duration, sk.Effects[1].HitBuffs[0].ControlRatePct));
        Assert.Contains("tỉ lệ 30% khiến kẻ địch bị choáng trong 1 giây", sk.Description);
        Assert.Contains("1200% công kích ngoại công, khiến kẻ địch bị choáng trong 2 giây", sk.Description);
    }

    [Fact]
    public void KimChungTrao_SectGear_ReflectsAtAnyRange_TwentyPercentStronger()
    {
        // mdsy L65347: Xg > 0 bỏ điều kiện 300wc3 và nhân (1 + .2 Xg).
        var skill = Db.Skills["thieu_lam_04"];
        var (w, hero, d) = CombatTestKit.Setup(skill, level: 1);
        w.Sink.Difficulty = GameDifficulty.HiepKhach;   // phản đòn dùng hệ số thật
        hero.MatTich = MatTichMods.None.WithGates(new Dictionary<string, double> { ["Xg"] = 1 });
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        var far = d.Single(x => x.Id == "far");               // 40 m
        w.ReactToBasicAttack(far, hero);
        Assert.Equal((30 + 12) * 0.6 * 1.2 * hero.GetEffectiveStats().GanCotTotal, Lost(far), 6);
    }

    [Fact]
    public void VoNga_CaoCap_CutsManaButNotAbsorb()
    {
        // zqd L105952, cấp 1: hút 20% của 1000 = 200, tốn 200/3 nội lực × (1 − qo%).
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        p.Repeatable.YeuQuyet.Add(5); p.YeuQuyetCaoCap.Add(5);
        Assert.Equal("", YeuQuyetRules.Equip(p, 5));
        var hero = CombatTestKit.Caster();
        hero.SkillCatalog = Db.Skills;
        hero.SkillLevels["vo_dang_06"] = 1;
        hero.Buffs.Apply(Db.Skills["vo_dang_06"].Aura!.Buff, hero.Id);
        hero.MatTich = YeuQuyetRules.Compute(p, 7);
        Assert.True(hero.MatTich.Qo(6) > 0);
        double max = hero.CurrentMp = hero.GetEffectiveStats().MaxMp;
        Assert.Equal(800, ManaShieldRules.Apply(hero, 1000), 6);
        Assert.Equal(200.0 / 3 * (1 - hero.MatTich.Qo(6) * 0.01), max - hero.CurrentMp, 6);
    }
}
