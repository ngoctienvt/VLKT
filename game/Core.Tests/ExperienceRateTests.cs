using Xunit;

namespace VLKT.Core.Tests;

public class ExperienceRateTests
{
    [Fact]
    public void Hero_below_level_100_receives_double()
    {
        var hero = new CombatEntity { Level = 50 };
        new ProgressionState().AddExp(hero, 1_234, out int levels);
        Assert.Equal((2_468L, 0), (hero.Exp, levels));
    }

    [Fact]
    public void Level_100_hero_receives_double_hoa_canh_experience()
    {
        var prog = new ProgressionState();
        prog.AddExp(new CombatEntity { Level = 100 }, 5_000, out _);
        Assert.Equal(100, prog.HoaCanhExp);
    }

    [Theory]
    [InlineData("Nhận 20 vạn kinh nghiệm, 5 vàng", "Nhận 40 vạn kinh nghiệm, 5 vàng")]
    [InlineData("nhận được 5-10 vạn kinh nghiệm", "nhận được 10-20 vạn kinh nghiệm")]
    [InlineData("50.000–100.000 kinh nghiệm", "100.000–200.000 kinh nghiệm")]
    [InlineData("Gia tăng 10000 kinh nghiệm Hóa Cảnh", "Gia tăng 20000 kinh nghiệm Hóa Cảnh")]
    [InlineData("tăng 30% kinh nghiệm", "tăng 30% kinh nghiệm")]
    [InlineData("10.000 bạc, kinh nghiệm và quà", "10.000 bạc, kinh nghiệm và quà")]
    public void Descriptions_state_the_amount_received(string source, string shown)
        => Assert.Equal(shown, ExperienceRate.InText(source));

    [Fact]
    public void Loaded_content_is_scaled_exactly_once()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        Assert.Contains("40 vạn kinh nghiệm", db.NpcCatalog.MenuOptions["53"].Description);
        Assert.Contains("40 vạn kinh nghiệm", db.NpcCatalog.ShopSlots["79"].TooltipBbcode);
        string runtimeId = db.Sandbox!.Links.First(l => l.ItemId == 454).RuntimeId!;
        Assert.Contains("100.000–200.000 kinh nghiệm", db.Items[runtimeId].Description);
    }
}
