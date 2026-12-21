using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Chiêu gồng mà JASS chỉ phát ở hàm cuối kênh (if not lx ...): Cái Bang, Thúy Yên.
/// Và chiêu bút Võ Đang Bút đánh ngay trước mặt theo hướng chuột (zL7), không nổ ở điểm xa.</summary>
public class ChannelEndEffectTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Theory]
    [InlineData("cai_bang_04")] [InlineData("cai_bang_07")] [InlineData("cai_bang_10")] [InlineData("cai_bang_12")]
    [InlineData("cai_bang_ty_04")] [InlineData("cai_bang_ty_07")] [InlineData("cai_bang_ty_10")] [InlineData("cai_bang_ty_11")]
    [InlineData("thuy_yen_ln_02")] [InlineData("thuy_yen_ln_08")] [InlineData("thuy_yen_ln_10")] [InlineData("thuy_yen_ln_11")]
    [InlineData("thuy_yen_ln_13")] [InlineData("thuy_yen_11")]
    public void EndOfChannelSkills_AreGated(string id) => Assert.True(Db.Skills[id].Cast!.Gated);

    [Fact]
    public void BaVuongTaGiap_DebuffOnlyAfterChannel()
    {
        var skill = Db.Skills["cai_bang_10"];
        var (w, hero, d) = CombatTestKit.Setup(skill);
        var target = d.OrderBy(x => Math.Abs(x.X - 3) + Math.Abs(x.Z)).First();
        Assert.True(w.TryCast(hero, skill, target, target.X, target.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, d, 0.8, 1d / 32);
        Assert.DoesNotContain(target.Buffs.ActiveBuffs, b => b.Def.Id == "ba_vuong_ta_giap");
        CombatTestKit.Run(w, hero, d, 0.5, 1d / 32);
        Assert.Contains(target.Buffs.ActiveBuffs, b => b.Def.Id == "ba_vuong_ta_giap");
    }

    [Fact]
    public void ThienHoaDiemHuong_TeamBuffAtEnd()
    {
        var skill = Db.Skills["thuy_yen_11"];
        Assert.True(skill.Effects[1].FireAtCastStart); // Vũ Đạo (mật tịch) bảo hộ ngay lúc bắt đầu múa
        var (w, hero, d) = CombatTestKit.Setup(skill);
        Assert.True(w.TryCast(hero, skill, null, hero.X, hero.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, d, 0.1, 1d / 32);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "thien_hoa_diem_huong");
        CombatTestKit.Run(w, hero, d, 2.1, 1d / 32);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "thien_hoa_diem_huong");
    }

    [Theory]
    [InlineData("vo_dang_tg_09", 0.5)]
    [InlineData("vo_dang_tg_12", 1.5)]
    public void VoDangBut_StrikesRightInFront(string id, double seconds)
    {
        var skill = Db.Skills[id];
        Assert.Equal(SkillTargeting.Facing, skill.Cast!.Targeting);
        var hero = CombatTestKit.Caster();
        hero.SkillLevels[id] = 1;
        var near = CombatTestKit.Dummy("near", 2, 0);
        var far = CombatTestKit.Dummy("far", 7.5, 0);
        var w = new CombatWorld(Db.Skills, new Random(7)) { EntitySource = () => new[] { hero, near, far } };
        Assert.True(w.TryCast(hero, skill, null, 8, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { near, far }, seconds, 1d / 32);
        Assert.True(near.CurrentHp < 1_000_000);
        Assert.Equal(1_000_000, far.CurrentHp, 6);
    }
}
