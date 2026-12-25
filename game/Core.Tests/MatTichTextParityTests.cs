using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Câu mô tả mật tịch phải nói đúng con số mà game chạy (yếu quyết và mật tịch giang hồ).</summary>
public class MatTichTextParityTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(int b2, int idx, int level = 100)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = level };
        p.Repeatable.YeuQuyet.Add(idx);
        p.YeuQuyetCaoCap.Add(idx);
        Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        return YeuQuyetRules.Compute(p, b2);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    [Fact]
    public void InertParts_SayTheyDoNothing()
    {
        foreach (var b2 in YeuQuyetData.ByB2.Keys)
            for (int i = 1; i <= 12; i++)
            {
                var r = YeuQuyetRules.Row(b2, i)!;
                Assert.Equal(YeuQuyetRules.IsInert(b2, i, false), r.Effect(5) == "Không có tác dụng");
                Assert.Equal(YeuQuyetRules.IsInert(b2, i, true), r.CaoCapEffect(5) == "Không có tác dụng");
            }
    }

    [Theory]
    [InlineData(3, 7, false, "46%")] [InlineData(12, 9, true, "x165")] [InlineData(19, 1, true, "4000%")] [InlineData(19, 3, true, "500%")]
    [InlineData(16, 8, true, "tăng 500 phòng ngự")] [InlineData(16, 8, true, "giãn cách 25 giây")] [InlineData(16, 8, true, "giảm 50%")]
    [InlineData(2, 1, false, "tối đa 80%")] [InlineData(2, 1, true, "tối đa 100%")] [InlineData(2, 7, true, "thêm 12,7 ô")]
    [InlineData(8, 9, false, "giảm 10 giây")] [InlineData(8, 9, false, "phụ tăng 10%")] [InlineData(8, 9, true, "Lực tấn công kỹ năng tăng 24%")]
    [InlineData(10, 5, false, "trong 3 giây")] [InlineData(18, 7, false, "rút ngắn 40%")] [InlineData(16, 6, true, "30% thân pháp")]
    public void RewrittenSentence_CarriesTheRealNumber(int b2, int index, bool caoCap, string expected)
    {
        var r = YeuQuyetRules.Row(b2, index)!;
        Assert.Contains(expected, caoCap ? r.CaoCapEffect(5) : r.Effect(5));
    }

    [Fact]
    public void RewrittenNumbers_MatchTheSkillDefinitions()
    {
        Assert.Equal(0.46, Mod("duong_gia_08", Equip(3, 7)).Effects[0].BuffMods[2].Base, 9);
        Assert.Equal(165, Mod("ngu_doc_10", Equip(12, 9)).Effects[0].SummonPet!.AttackPoisonScale, 9);
        var ca = Mod("thieu_lam_tt_08", Equip(2, 7)).Effects[0];
        Assert.Equal(Db.Skills["thieu_lam_tt_08"].Effects[0].Length + (6 + 200 / 30.0) * 30 / 64, ca.Length, 9);
        var dance = Mod("thuy_yen_09", Equip(16, 8)).ReactiveBuff!;
        Assert.Equal((500, 25), (dance.Buff.Modifiers[0].Value, dance.CooldownBase));
        var ck = Mod("vo_dang_tg_10", Equip(8, 9)).Effects[1];
        Assert.Equal(17, ck.Procs[0].ChanceBase, 9);
        Assert.Equal(Db.Skills["vo_dang_tg_10"].Effects[1].StatScale * 1.24, ck.StatScale, 9);
        var slow = Mod("minh_giao_06", Equip(19, 5)).Effects[0].Buff!.Modifiers;
        Assert.Equal([StatKey.SlowImmunePct], slow.Select(m => m.Stat));
        Assert.Equal(3, Db.Skills["cai_bang_ty_06"].ReactiveBuff!.Buff.Duration);
        Assert.Equal(40, Equip(19, 1).Stats.Single(s => s.Stat == StatKey.ChinhXacPct).Value, 9);
    }

    /// <summary>Câu ghi "tối đa 100%" khi và chỉ khi phần đó bỏ trần tỉ lệ chiêu thức phụ.</summary>
    [Fact]
    public void CapClaim_MatchesNoCapMods()
    {
        foreach (var skill in Db.Skills.Values)
        {
            int b2 = YeuQuyetData.ByB2.Keys.FirstOrDefault(b => YeuQuyetRules.Row(b, 1) != null && SkillBranch(skill) == b);
            if (b2 == 0 || YeuQuyetRules.Row(b2, skill.Slot - 1) is not { } row) continue;
            foreach (bool cc in new[] { false, true })
            {
                bool lifts = skill.MatTich.Any(m => m.Gate.Length == 0 && m.Slot == 0 && m.CaoCap == cc && m.Path.EndsWith("NoCap"));
                if (lifts) Assert.Contains("ối đa 100%", cc ? row.CaoCapEffect(5) : row.Effect(5));
            }
        }
    }

    private static int SkillBranch(SkillDefinition s) =>
        Db.Sects.Values.SelectMany(x => x.Branches.Select(b => (x, b))).Where(t => t.b.SkillIds.Contains(s.Id)).Select(t => KinhMachCatalog.ResolveWc3SectIndex(t.x.Id, t.b.Id)).FirstOrDefault();

    [Theory]
    [InlineData(20, 0.9, 7, 3)] [InlineData(40, 0.8, 8, 3)] [InlineData(60, 0.7, 10, 4)] [InlineData(100, 0.5, 14, 6)]
    public void NguLoi_WavesFollowTheManualLevel(int level, double interval, int waves, int extra)
    {
        var e = Mod("con_lon_08", Equip(15, 7, level)).Effects[0];
        Assert.Equal(interval, e.WaveInterval, 9);
        Assert.Equal((waves, extra), (e.Waves, e.Procs[0].ExtraWaves));
    }

    [Theory]
    [InlineData(1.0, true)] [InlineData(0.2, false)]
    public void LucHoa_CaoCapPaysThirtyPercentMana(double manaPart, bool given)
    {
        var hero = CombatTestKit.Caster();
        hero.SkillCatalog = Db.Skills; hero.SkillLevels["vo_dang_tg_05"] = 1; hero.FreeCasting = true;
        hero.BaseStats.MaxMp = 10000; hero.MatTich = Equip(8, 4);
        double max = hero.GetEffectiveStats().MaxMp;
        hero.CurrentMp = max * manaPart;
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all };
        w.Register(hero);
        double low = hero.CurrentMp;
        Assert.True(w.TryCast(hero, Db.Skills["vo_dang_tg_05"], hero, 0, 0, out _, out var err), err);
        for (int i = 0; i < 64; i++) { w.Tick(1 / 32.0); low = Math.Min(low, hero.CurrentMp); }
        Assert.Equal(given, hero.Buffs.ActiveBuffs.Any(b => b.Def.Id == "vdb_luc_hoa_giai_doc"));
        Assert.InRange(max * manaPart - low, given ? max * 0.29 : 0, given ? max * 0.31 : max * 0.02);
    }

    [Theory]
    [InlineData(5, 1, "Hồi phục 12% sinh lực")] [InlineData(5, 10, "Hồi phục 30% sinh lực")]
    [InlineData(1, 10, "740% công kích ngoại công")] [InlineData(13, 1, "đẩy lùi / kéo lại +30%")]
    [InlineData(12, 1, "phòng thủ +23%")] [InlineData(8, 3, "Né tránh +190")] [InlineData(20, 1, "Mỗi 1 giây tiêu hao 400 nội lực")]
    [InlineData(16, 1, "Ngoại phòng +20")] [InlineData(19, 10, "Giới hạn bạo kích tối đa +5")]
    public void JianghuText_FollowsLevel(int c8, int level, string expected)
        => Assert.Contains(expected, JianghuTomeText.Body(c8, level));

    [Fact]
    public void JianghuShopTooltip_UsesLevelOneNumbers()
    {
        for (int c8 = 1; c8 <= 15; c8++)
        {
            string text = Db.NpcCatalog.GetShopSlot(JianghuTomeText.ShopSlot(c8))!.TooltipBbcode;
            Assert.EndsWith(JianghuTomeText.Body(c8, 1), text);
            Assert.StartsWith("Yêu cầu", System.Text.RegularExpressions.Regex.Replace(text, @"\[[^\]]*\]", "").TrimStart());
        }
    }
}
