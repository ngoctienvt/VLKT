using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Vòng đời gồng theo JASS: thanh thi triển VaE, ngắt khi đổi lệnh, gồng tích Nộ Khí, vũ đạo có thanh.</summary>
public class ChannelBarLifecycleTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all, List<ChannelRecord> ch) World(string sect, string branch, params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = sect; hero.Branch = branch; hero.CurrentMp = 1e6;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        var ch = new List<ChannelRecord>();
        w.OnChannel += ch.Add;
        return (w, hero, all, ch);
    }

    [Theory]
    [InlineData(0, 10.0)]  // thanh 10 s
    [InlineData(10, 15.0)] // Dư Âm cấp 10: SN6=15
    public void NguyetThuc_StartCarriesSN6Bar(int duAm, double bar)
    {
        var (w, hero, _, ch) = World("nga_my", "tg");
        hero.SkillLevels["nga_my_tg_04"] = 1;
        hero.SkillLevels["nga_my_tg_07"] = duAm;
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_tg_04"], null, 0, 0, out _, out var err), err);
        var start = Assert.Single(ch);
        Assert.Equal("start", start.Phase);
        Assert.Equal(bar, start.Seconds, 5);
        Assert.Equal(bar, start.BarSeconds, 9);
        Assert.Equal("Nguyệt Thực Khúc", Db.Skills["nga_my_tg_04"].Cast!.BarLabel);
    }

    [Theory]
    [InlineData("nga_my_tg_02", "Tùy Ý Khúc")]
    [InlineData("nga_my_tg_06", "Tĩnh Dạ Tư")]
    [InlineData("nga_my_tg_09", "Dương Quan Tam Điệp")]
    [InlineData("nga_my_tg_11", "Ô Dạ Đề")]
    [InlineData("nga_my_tg_12", "Mê Tâm Phiêu Hương")]
    public void EveryCamKhuc_HasSN6Bar(string id, string label)
    {
        var (w, hero, _, ch) = World("nga_my", "tg");
        hero.SkillLevels[id] = 1;
        hero.SkillLevels["nga_my_tg_07"] = 4;
        Assert.Equal(label, Db.Skills[id].Cast!.BarLabel);
        Assert.True(w.TryCast(hero, Db.Skills[id], null, 3, 0, out _, out var err), err);
        Assert.Equal(12.0, ch.Single(c => c.Phase == "start").BarSeconds, 9); // 10 + .5×4
    }

    [Fact]
    public void ThienAm_BarIs12()
    {
        var (w, hero, _, ch) = World("nga_my", "tg");
        hero.SkillLevels["nga_my_tg_13"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_tg_13"], null, 0, 0, out _, out var err), err);
        var s = ch.Single(c => c.Phase == "start");
        Assert.Equal(12.0, s.Seconds, 5);
        Assert.Equal("Thiên Âm Trấn Hồn", Db.Skills["nga_my_tg_13"].Cast!.BarLabel);
    }

    [Fact]
    public void BacDau_GatedTwoSeconds_InterruptGivesNoBuff()
    {
        var (w, hero, all, ch) = World("vo_dang", "tg");
        hero.SkillLevels["vo_dang_tg_11"] = 1;
        var skill = Db.Skills["vo_dang_tg_11"];
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        Assert.True(w.IsChanneling(hero));
        Assert.Equal(2.0, ch.Single().Seconds, 9);
        int buffsBefore = hero.Buffs.ActiveBuffs.Count;
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        Assert.True(w.InterruptChannel(hero));
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0);
        Assert.Equal(buffsBefore, hero.Buffs.ActiveBuffs.Count);
    }

    [Fact]
    public void NguMaThuong_FiresAfter08125_OrAtOnceWhenInterrupted()
    {
        var mob = CombatTestKit.Dummy("m", 2, 0);
        var (w, hero, all, _) = World("duong_gia", "thuong_ky", mob);
        hero.SkillLevels["duong_gia_11"] = 1;
        hero.BaseStats.IsMounted = true;
        var hits = new List<double>();
        w.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.VictimId == "m").Select(h => h.Damage));
        var skill = Db.Skills["duong_gia_11"];
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.4);
        Assert.Empty(hits);
        Assert.True(w.InterruptChannel(hero));
        Assert.Single(hits);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0);
        Assert.Single(hits);
    }

    [Theory]
    [InlineData(0.0, 0.4)]
    [InlineData(1.0, 0.2)]
    [InlineData(2.0, 0.1875)] // .4/3 = .133 < .1875
    public void ThatBao_NoKhiTickPeriod(double haste, double period)
    {
        var spec = Db.Skills["thieu_lam_vt_02"].Cast!;
        Assert.Equal(period, CombatWorld.NoKhiTickPeriod(spec, haste), 9);
    }

    [Fact]
    public void ThatBao_GainsOneNoKhiEveryTick_StopsWhenFull()
    {
        var (w, hero, all, ch) = World("thieu_lam", "vt");
        hero.SkillLevels["thieu_lam_vt_02"] = 1;
        hero.MaxNoKhi = 10;
        hero.NoKhi = 0;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_02"], null, 0, 0, out _, out var err), err);
        Assert.Equal(1, hero.NoKhi); // tjtpe: +1 khi thi triển
        Assert.True(w.IsChanneling(hero));
        CombatTestKit.Run(w, hero, all.Skip(1), 1.25); // 3 nhịp .4 s
        Assert.Equal(4, hero.NoKhi);
        CombatTestKit.Run(w, hero, all.Skip(1), 3.0);
        Assert.Equal(10, hero.NoKhi);
        Assert.False(w.IsChanneling(hero));
        Assert.Equal("end", ch.Last().Phase);
    }

    [Fact]
    public void ThatBao_ChannelEndsAfterSixSeconds()
    {
        // BRDy là ANcl follow-through 6 s: gyvv chỉ tích khi lệnh thunderclap còn → tối đa 6 s dù yếu quyết nâng trần.
        var (w, hero, all, _) = World("thieu_lam", "vt");
        hero.SkillLevels["thieu_lam_vt_02"] = 1;
        hero.MaxNoKhi = 40;
        hero.NoKhi = 0;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_02"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 6.2);
        Assert.False(w.IsChanneling(hero));
        Assert.InRange(hero.NoKhi, 15, 25); // 1 + 15 nhịp .4 s (+ Nhập Thần Tọa Chiếu)
    }

    [Theory]
    [InlineData("thuy_yen_03", "Linh Miêu Vận", 5)]
    [InlineData("thuy_yen_05", "Mị Hoa", 3)]
    [InlineData("thuy_yen_07", "Thu Nguyệt Phú", 6)]
    [InlineData("thuy_yen_08", "Điệp Oán", 5)]
    [InlineData("thuy_yen_10", "Mộng Xà", 5)]
    [InlineData("thuy_yen_13", "Loan Phụng Cửu Thiên", 9)]
    public void Dance_ShowsFixedBar_ClosesWhenDanceEnds(string id, string label, double seconds)
    {
        var (w, hero, all, ch) = World("thuy_yen", "vt");
        hero.SkillLevels[id] = 1;
        Assert.Equal(label, Db.Skills[id].Cast!.BarLabel);
        Assert.True(w.TryCast(hero, Db.Skills[id], null, 0, 0, out _, out var err), err);
        var d = ch.Single(c => c.Phase == "dance");
        Assert.Equal(seconds, d.BarSeconds, 9);
        w.EndDance(hero);
        Assert.Equal("danceend", ch.Last().Phase);
    }

    [Fact]
    public void TuyY_ChannelClipAt1x_ThenAttackAt2xEveryPulse()
    {
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var (w, hero, all, _) = World("nga_my", "tg", mob);
        hero.SkillLevels["nga_my_tg_02"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_tg_02"], null, 3, 0, out _, out var err), err);
        Assert.Equal("Clip:Spell Three*1", hero.AnimState);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.75); // nhịp đầu ở .7 s: SetUnitTimeScale 2 + "attack"
        Assert.Equal("Clip:Attack*2", hero.AnimState);
    }

    [Fact]
    public void NguyetThuc_AttackClipStaysAt1x()
    {
        var (w, hero, all, _) = World("nga_my", "tg");
        hero.SkillLevels["nga_my_tg_04"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_tg_04"], null, 0, 0, out _, out var err), err);
        Assert.Equal("Clip:Spell One*1", hero.AnimState);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.25); // R2I(1/1.2)=0: không đổi time scale
        Assert.Equal("Clip:Attack*1", hero.AnimState);
    }

    [Fact]
    public void VanDoc_AttackAt3x_ThenSpellFiveAt2x()
    {
        var (w, hero, all, _) = World("ngu_doc", "ta_hiep");
        hero.SkillLevels["ngu_doc_07"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_07"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.25);
        Assert.Equal("Clip:Attack - 1*3", hero.AnimState);
        int seq = hero.ActionSeq;
        CombatTestKit.Run(w, hero, all.Skip(1), 0.2);
        Assert.True(hero.ActionSeq > seq); // phát lại "attack" mỗi .2 s
        CombatTestKit.Run(w, hero, all.Skip(1), 0.9); // kMndv nhịp 6 = 42 × 0,03125 = 1,3125 s
        Assert.Equal("Clip:Spell Five*2", hero.AnimState);
    }

    [Fact]
    public void AnimSteps_StopWhenChannelInterrupted()
    {
        var (w, hero, all, _) = World("ngu_doc", "ta_hiep");
        hero.SkillLevels["ngu_doc_07"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_07"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.3);
        Assert.True(w.InterruptChannel(hero));
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        Assert.Equal("Stand", hero.AnimState);
    }

    [Fact]
    public void DaoHoaChuong_PlaysAttackWhenChannelCompletes()
    {
        var (w, hero, all, _) = World("thuy_yen", "linh_nu");
        hero.SkillLevels["thuy_yen_ln_02"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_ln_02"], null, 3, 0, out _, out var err), err);
        Assert.Equal("Clip:Spell One*0.4", hero.AnimState);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.6);
        Assert.Equal("Clip:Attack*1", hero.AnimState);
    }
}
