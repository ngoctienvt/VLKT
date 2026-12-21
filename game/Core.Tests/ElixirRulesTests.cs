using Xunit;
namespace VLKT.Core.Tests;

public class ElixirRulesTests
{
    [Theory]
    [InlineData(325, 1, 1, .15, 300)]
    [InlineData(329, 1, 5, .35, 300)]
    [InlineData(331, 2, 2, .09, 300)]
    [InlineData(339, 3, 5, .35, 300)]
    [InlineData(345, 5, 1, .35, 180)]
    [InlineData(349, 5, 5, .75, 180)]
    [InlineData(350, 6, 1, 120, 300)]
    [InlineData(351, 7, 1, .3, 300)]
    [InlineData(353, 9, 1, .35, 300)]
    [InlineData(354, 10, 1, 0, 180)]
    public void KindValueAndDurationMatchXvawTooltips(int item, int fg, int c2, double v, double secs)
    {
        Assert.Equal((fg, c2), ElixirRules.Kind(item));
        Assert.Equal(v, ElixirRules.Value(fg, c2), 9);
        Assert.Equal(secs, ElixirRules.Seconds(fg));
    }

    [Fact]
    public void OnePerKindAndStatsApplied()
    {
        var e = new CombatEntity();
        double baseDmg = e.GetEffectiveStats().TangStNgoaiPct;
        Assert.True(ElixirRules.Use(e.Buffs, 327, "Bách Chuyển Đan (Cấp 3)").used);
        Assert.Equal(baseDmg + .25, e.GetEffectiveStats().TangStNgoaiPct, 9);
        var again = ElixirRules.Use(e.Buffs, 329, "x");
        Assert.False(again.used);
        Assert.Equal("Dược phẩm vẫn còn hiệu quả!", again.msg);
        Assert.True(ElixirRules.Use(e.Buffs, 354, "Bích Ba Đan").used);
        var m = ElixirRules.Modifiers(10, 1);
        Assert.Contains(m, x => x.Stat == StatKey.NeTranh && x.Value == 800);
        Assert.Contains(m, x => x.Stat == StatKey.BaoKich && x.Value == 80);
        Assert.Null(ElixirRules.Kind(324));
    }

    [Fact]
    public void TinhQuangLoBlockedByToaYeuChung()
    {
        var e = new CombatEntity();
        e.Buffs.Replace(EventNpcRules.ToaYeuChungBuff(), "");
        Assert.False(ElixirRules.Use(e.Buffs, 345, "Tinh Quang Lộ").used);
    }
}
