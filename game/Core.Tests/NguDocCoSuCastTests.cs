using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Chiêu Cổ của Ngũ Độc Cổ Sư: gồng VaE 1.5s (Huyễn Cổ 2s) rồi mới phát ở hàm cuối kênh (sl992, bbsvn, kuva...).</summary>
public class NguDocCoSuCastTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Theory]
    [InlineData("ngu_doc_cs_03")]
    [InlineData("ngu_doc_cs_04")]
    [InlineData("ngu_doc_cs_05")]
    [InlineData("ngu_doc_cs_07")]
    [InlineData("ngu_doc_cs_08")]
    [InlineData("ngu_doc_cs_09")]
    [InlineData("ngu_doc_cs_10")]
    [InlineData("ngu_doc_cs_11")]
    [InlineData("ngu_doc_cs_13")]
    public void CoSkills_AreGatedChannels(string id)
    {
        var c = Db.Skills[id].Cast!;
        Assert.True(c.Gated);
        Assert.Equal(id == "ngu_doc_cs_10" ? 2 : 1.5, c.ChannelSeconds, 6);
    }

    [Fact]
    public void PhongCo_MissileLeavesOnlyAfterChannel()
    {
        var skill = Db.Skills["ngu_doc_cs_04"];
        var (w, hero, d) = CombatTestKit.Setup(skill);
        var target = d.OrderBy(x => Math.Abs(x.Z) + Math.Abs(x.X - 2)).First();
        double hp0 = target.CurrentHp;
        Assert.True(w.TryCast(hero, skill, null, target.X, target.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, d, 1.4, 1d / 32);
        Assert.True(w.IsChanneling(hero));
        Assert.All(d, x => Assert.Equal(1_000_000, x.CurrentHp, 6));
        CombatTestKit.Run(w, hero, d, 3, 1d / 32);
        Assert.False(w.IsChanneling(hero));
        Assert.Contains(d, x => x.CurrentHp < 1_000_000);
    }

    [Fact]
    public void Prediction_And_Host_RefuseWithoutCo()
    {
        var skill = Db.Skills["ngu_doc_cs_13"];
        var (w, hero, d) = CombatTestKit.Setup(skill);
        hero.CoMau = new CoMauState();
        hero.CoMau.Add(CoKind.VoAnh, 29);
        Assert.Null(CastAnimationPrediction.PredictAnimState(skill, hero, false));
        Assert.False(w.TryCast(hero, skill, null, 3, 0, out _, out var err));
        Assert.Equal("Số lượng Vô Ảnh Cổ không đủ!", err);
        hero.CoMau.Add(CoKind.VoAnh, 1);
        Assert.NotNull(CastAnimationPrediction.PredictAnimState(skill, hero, false));
        Assert.True(w.TryCast(hero, skill, null, 3, 0, out _, out err), err);
        Assert.Equal(0, hero.CoMau.Count(CoKind.VoAnh));
    }
    /// <summary>Linh Cổ (EnNq, targs "friend,self", mw38y chỉ nhận anh hùng): buff đúng một đồng đội được chọn, không chọn thì bản thân.</summary>
    [Fact]
    public void LinhCo_BuffsTheChosenAllyOnly()
    {
        var skill = Db.Skills["ngu_doc_cs_14"];
        Assert.Equal(SkillTargeting.Ally, skill.Cast!.Targeting);
        var catalog = new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var hero = CombatTestKit.Caster();
        hero.SkillLevels[skill.Id] = 1;
        hero.CoMau = new CoMauState();
        hero.CoMau.Add(CoKind.Linh, 2);
        var mate = CombatTestKit.Caster(2, 0);
        mate.Id = "mate";
        var near = CombatTestKit.Caster(0, 2);
        near.Id = "near";
        var mob = CombatTestKit.Dummy("mob", 3, 0);
        var all = new List<CombatEntity> { hero, mate, near, mob };
        var w = new CombatWorld(catalog, new Random(3)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        bool Has(CombatEntity e) => e.Buffs.ActiveBuffs.Any(b => b.Def.Id == "buff_ndcs_linh_co");

        Assert.False(w.TryCast(hero, skill, mob, mob.X, mob.Z, out _, out var err));
        Assert.Equal(2, hero.CoMau.Count(CoKind.Linh));

        Assert.True(w.TryCast(hero, skill, mate, mate.X, mate.Z, out _, out err), err);
        Assert.Equal(1, hero.CoMau.Count(CoKind.Linh));
        CombatTestKit.Run(w, hero, new[] { mate, near, mob }, 2, 1d / 32);
        Assert.True(Has(mate));
        Assert.False(Has(hero));
        Assert.False(Has(near));

        hero.SkillCooldowns.Clear();
        Assert.True(w.TryCast(hero, skill, null, hero.X, hero.Z, out _, out err), err);
        CombatTestKit.Run(w, hero, new[] { mate, near, mob }, 2, 1d / 32);
        Assert.True(Has(hero));
        Assert.False(Has(near));
    }

    [Fact]
    public void BreedLine_ShowsKingBreedWithCaoCap()
    {
        var st = new CoMauState { Doc = 100, Huyet = 100, Linh = 100, Sa = 100 };
        Assert.Equal("Mỗi 40 giây sinh sản: 20 Cổ, 4 cổ tất cả loại Độc, Hương, Thi, Yêu, Tàm, Huyễn, 1 Linh Cổ, 1 Vô Ảnh Cổ",
            CoMauRules.BreedLine(st, 40, uo2: true));
        st.Sa = 0;
        Assert.StartsWith("Mỗi 40 giây sinh sản: 15 Cổ, 5 cổ ngẫu nhiên 3 loại", CoMauRules.BreedLine(st, 40, uo2: true));
        Assert.DoesNotContain("ngẫu nhiên", CoMauRules.BreedLine(st, 40));
    }
}
