using Xunit;

namespace VLKT.Core.Tests;

public class PointRateTests
{
    private static readonly Lazy<ContentDatabase> Db = new(() => ContentDatabase.LoadFromDirectory(TestPaths.ContentDir));

    [Theory]
    [InlineData("su_mon", 20)] [InlineData("tang_kiem", 20)] [InlineData("tu_quang", 20)] [InlineData("cong_trang", 20)]
    [InlineData("quan_cong", 20)] [InlineData("hiep_nghia", 20)] [InlineData("su_kien", 20)]
    [InlineData("moc_nhan", 10)] [InlineData("hoat_bat", 10)] [InlineData("ngan_quy", 10)] [InlineData("ngu_sac", 10)]
    public void Earned_points_use_the_rate_of_their_kind(string key, int received)
    {
        var p = new ProgressionState();
        Assert.Equal(received, p.EarnPoint(key, 10));
        Assert.Equal(received, p.GetPoint(key));
        Assert.True(p.TrySpendPoint(key, received));
        Assert.Equal(0, p.EarnPoint(key, -5));
        Assert.Equal(0, p.GetPoint(key));
    }

    [Fact]
    public void Earning_keeps_the_original_caps_and_never_overflows()
    {
        var p = new ProgressionState { HiepNghia = 179_900, CongTrang = 449_900, ChanKhi = 5 };
        p.EarnPoint("hiep_nghia", 100);
        p.EarnPoint("cong_trang", 100);
        EventItemRules.GiveChanKhi(p, long.MaxValue - 1);
        Assert.Equal((180_000, 450_000, long.MaxValue), (p.HiepNghia, p.CongTrang, p.ChanKhi));
        Assert.Equal(int.MaxValue, PointRate.Of(int.MaxValue));
    }

    [Theory]
    [InlineData("5 vàng hoặc 1000 công trạng", "5 vàng hoặc 2000 công trạng")]
    [InlineData("500-1000 tích lũy tử quang các, 3000 chân khí", "1000-2000 tích lũy tử quang các, 6000 chân khí")]
    [InlineData("60.000 chân khí và 1.000 danh vọng", "120.000 chân khí và 2.000 danh vọng")]
    [InlineData("tăng thêm chân khí: 10000 + 4000 x cấp chuyển sinh", "tăng thêm chân khí: 20000 + 8000 x cấp chuyển sinh")]
    [InlineData("đổi lấy 100 điểm cống hiến bang hội", "đổi lấy 200 điểm cống hiến bang hội")]
    [InlineData("Khí Hải thêm 20.000 chân khí", "Khí Hải thêm 20.000 chân khí")]
    [InlineData("nhận được 10 Hiệp Nghĩa Chi Chứng", "nhận được 10 Hiệp Nghĩa Chi Chứng")]
    [InlineData("danh vọng đạt 10000", "danh vọng đạt 10000")]
    public void Descriptions_state_the_amount_received(string source, string shown) => Assert.Equal(shown, PointRate.InText(source));

    [Fact]
    public void Loaded_rewards_are_scaled_once_and_prices_stay()
    {
        var slots = Db.Value.NpcCatalog.ShopSlots;
        Assert.Contains("- 4000 chân khí\n- 200 danh vọng\n- 2000 công trạng", slots["115"].TooltipBbcode);
        Assert.Contains("1600 điểm công trạng", slots["30"].TooltipBbcode);
        Assert.Contains("400000 chân khí", slots["68"].TooltipBbcode);
        Assert.Contains("- 100 điểm sự kiện", slots["540"].TooltipBbcode);
        Assert.Contains("40000 tích lũy Tàng Kiếm", slots["349"].TooltipBbcode);
        Assert.Contains("9000 điểm tích lũy Tàng Kiếm", slots["588"].TooltipBbcode);
    }
}
