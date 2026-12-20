using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class CoMauTests
{
    private static List<string> Breed(CoMauState st, int seed = 1)
    {
        var say = new List<string>();
        CoMauRules.Breed(st, new Random(seed), say);
        return say;
    }

    [Fact]
    public void Breed_SingleLineage_GivesCoAndLineageCo()
    {
        var st = new CoMauState { Doc = 40, Hunger = 50 };
        var say = Breed(st);
        Assert.Equal(5, st.Count(CoKind.Co));      // 40/32 + 4
        Assert.Equal(2, st.Count(CoKind.Doc));     // 40/20
        Assert.Equal(49, st.Hunger);
        Assert.Equal(new[] { "Cổ Mẫu đã sinh ra 5 Cổ", "Cổ Mẫu đã sinh ra 2 Độc Cổ" }, say);
    }

    [Fact]
    public void Breed_DocEqualsHuyet_GivesTamCo()
    {
        var st = new CoMauState { Doc = 60, Huyet = 60 };
        Breed(st);
        Assert.Equal(7, st.Count(CoKind.Co));      // 120/32 + 4
        Assert.Equal(3, st.Count(CoKind.Doc));     // ưu tiên Độc khi bằng nhau
        Assert.Equal(0, st.Count(CoKind.Thi));
        Assert.Equal(3, st.Count(CoKind.Tam));
    }

    [Fact]
    public void Breed_LinhAndSaFull_GivesHuyenLinhVoAnh()
    {
        var st = new CoMauState { Linh = 100, Sa = 100 };
        Breed(st);
        Assert.Equal(10, st.Count(CoKind.Co));     // 200/32 + 4
        Assert.Equal(5, st.Count(CoKind.Huong));
        Assert.Equal(0, st.Count(CoKind.Yeu));
        Assert.Equal(5, st.Count(CoKind.Huyen));
        Assert.Equal(1, st.Count(CoKind.Linh));
        Assert.Equal(1, st.Count(CoKind.VoAnh));
    }

    [Fact]
    public void Second_BreedsEveryInterval_OnlyWhenHungerAtLeast30()
    {
        var st = new CoMauState { Hunger = 30 };
        var say = new List<string>();
        var rng = new Random(1);
        for (int i = 0; i < 66; i++) CoMauRules.Second(st, 67, rng, say);
        Assert.Empty(say);
        CoMauRules.Second(st, 67, rng, say);
        Assert.Equal(4, st.Count(CoKind.Co));
        Assert.Equal(29, st.Hunger);
        say.Clear();
        for (int i = 0; i < 67; i++) CoMauRules.Second(st, 67, rng, say);
        Assert.Equal(new[] { "Độ đói khát của Cổ Mẫu thấp hơn 30, không thể sinh sản!" }, say);
        Assert.Equal(4, st.Count(CoKind.Co));
    }

    [Fact]
    public void Feed_DropsNegativeBelowZero_CapsAt100_HungerByItem()
    {
        var st = new CoMauState { Linh = 100, Hunger = 95 };
        CoMauRules.FeedOne(st, 12);                // Đuôi Thỏ: Độc −1, Linh +1
        Assert.Equal(0, st.Doc);
        Assert.Equal(100, st.Linh);
        Assert.Equal(96, st.Hunger);
        CoMauRules.FeedOne(st, 216);               // Trẩm Huyết Liên +12 → chặn ở 100
        Assert.Equal(100, st.Hunger);
        st.Hunger = 10;
        CoMauRules.FeedOne(st, 152);               // Đại Nhân Sâm Quả +5
        CoMauRules.FeedOne(st, 151);               // Tiểu Nhân Sâm Quả +3
        Assert.Equal(18, st.Hunger);
        Assert.False(CoMauRules.CanFeed(1));       // dược phẩm không cho ăn
    }

    [Fact]
    public void FeedMany_TakesOneEach_AtMostEight()
    {
        var st = new CoMauState { Hunger = 50 };
        var inv = new Inventory();
        inv.AddItem("map_item_13", 10);
        var ids = Enumerable.Repeat("map_item_13", 9).ToList();
        string msg = CoMauRules.FeedMany(st, ids, id => id == "map_item_13" ? 13 : null, id => inv.RemoveItem(id, 1));
        Assert.Equal(2, inv.CountOf("map_item_13"));
        Assert.Equal(58, st.Hunger);
        Assert.Equal(8, st.Sa);                    // Thiên Tửu: Huyết −1 (bỏ), Sa +1
        Assert.StartsWith("[ Cổ Hệ ] Độc hệ: 0/100", msg);
    }

    [Fact]
    public void Title_FollowsLineage()
    {
        Assert.Equal("Cổ Mẫu", CoMauRules.Title(new CoMauState()));
        Assert.Equal("Thanh Cổ Mẫu", CoMauRules.Title(new CoMauState { Doc = 20 }));
        Assert.Equal("Dương Xích Cổ Mẫu", CoMauRules.Title(new CoMauState { Huyet = 80 }));
        Assert.Equal("Tiểu Ma Vương Cổ Mẫu", CoMauRules.Title(new CoMauState { Linh = 60, Sa = 60 }));
        Assert.Equal("Mỗi 67 giây sinh sản: 4 Cổ, 1 Độc Cổ", CoMauRules.BreedLine(new CoMauState { Doc = 20 }, 67));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    public void DocCo_CostByLevel(int level, int cost)
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = db.Skills["ngu_doc_cs_03"];
        var (world, hero, d) = CombatTestKit.Setup(skill, level: level);
        hero.CoMau = new CoMauState();
        hero.CoMau.Add(CoKind.Doc, cost - 1);
        var mob = d.First(x => x.Id == "front");
        Assert.False(world.TryCast(hero, skill, mob, 0, 0, out _, out var err));
        Assert.Equal("Số lượng Độc Cổ không đủ!", err);
        hero.CoMau.Add(CoKind.Doc, 1);
        Assert.True(world.TryCast(hero, skill, mob, 0, 0, out _, out err), err);
        Assert.Equal(0, hero.CoMau.Count(CoKind.Doc));
    }

    [Fact]
    public void VoAnhMaCo_Costs30_ThiCo_BlocksTwoChuyenSinhAbove()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var vo = db.Skills["ngu_doc_cs_13"];
        var (world, hero, d) = CombatTestKit.Setup(vo);
        hero.CoMau = new CoMauState();
        hero.CoMau.Add(CoKind.VoAnh, 31);
        Assert.True(world.TryCast(hero, vo, null, 4, 0, out _, out var err), err);
        Assert.Equal(1, hero.CoMau.Count(CoKind.VoAnh));

        var thi = db.Skills["ngu_doc_cs_07"];
        var (w2, h2, d2) = CombatTestKit.Setup(thi);
        h2.CoMau = new CoMauState();
        h2.CoMau.Add(CoKind.Thi, 5);
        var mob = d2.First(x => x.Id == "front");
        mob.ChuyenSinh = h2.ChuyenSinh + 2;
        Assert.False(w2.TryCast(h2, thi, mob, 0, 0, out _, out err));
        Assert.Equal("Thi Cổ không thể thi triển lên mục tiêu cao hơn bản thân 2 cấp chuyển sinh!", err);
        mob.ChuyenSinh = h2.ChuyenSinh + 1;
        Assert.True(w2.TryCast(h2, thi, mob, 0, 0, out _, out err), err);
        Assert.Equal(4, h2.CoMau.Count(CoKind.Thi));
    }

    [Fact]
    public void BreederSkill_GivesInterval()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var e = new CombatEntity { SectId = "ngu_doc", Branch = "co_su" };
        Assert.True(CoMauRules.HasCoMau(e, db.Skills));
        Assert.Null(CoMauRules.IntervalFor(e, db.Skills));
        e.SkillLevels["ngu_doc_cs_02"] = 1;
        Assert.Equal(67, CoMauRules.IntervalFor(e, db.Skills));
        e.SkillLevels["ngu_doc_cs_02"] = 10;
        Assert.Equal(40, CoMauRules.IntervalFor(e, db.Skills));
    }

    [Theory]
    [InlineData(0, 0, 0, 0, false, "Cổ Mẫu", "CoMau_0")]
    [InlineData(85, 10, 0, 0, false, "Độc Thanh Cổ Mẫu", "CoMau_doc3")]
    [InlineData(10, 45, 0, 0, false, "Chu Xích Cổ Mẫu", "CoMau_huyet2")]
    [InlineData(0, 0, 0, 25, false, "Bạch Cổ Mẫu", "CoMau_ma1")]
    [InlineData(60, 60, 0, 0, false, "Tiểu Huyết Vương Cổ Mẫu", "CoMau_huyetdoc1")]
    [InlineData(0, 0, 100, 100, false, "Đại Ma Tôn Cổ Mẫu", "CoMau_linhma2")]
    [InlineData(100, 100, 100, 100, true, "Cổ Thần", "CoMau_cothan")]
    [InlineData(100, 100, 100, 0, true, "Kim Cổ Vương", "CoMau_kimcovuong")]
    [InlineData(100, 100, 100, 0, false, "Đại Huyết Tôn Cổ Mẫu", "CoMau_huyetdoc2")]
    [InlineData(100, 0, 100, 0, false, "Đại Linh Tôn Cổ Mẫu", "CoMau_doclinh2")]
    public void Look_TitleAndPortraitFollowZFP(int doc, int huyet, int linh, int sa, bool uo2, string title, string portrait)
    {
        var st = new CoMauState { Doc = doc, Huyet = huyet, Linh = linh, Sa = sa };
        Assert.Equal((title, portrait), CoMauRules.Look(st, uo2));
    }
}
