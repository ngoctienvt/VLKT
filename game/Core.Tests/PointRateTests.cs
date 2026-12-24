using Xunit;

namespace VLKT.Core.Tests;

public class PointRateTests
{
    private static readonly Lazy<ContentDatabase> Db = new(() => ContentDatabase.LoadFromDirectory(TestPaths.ContentDir));

    [Theory]
    [InlineData("su_mon", 40)] [InlineData("tang_kiem", 40)] [InlineData("tu_quang", 40)] [InlineData("cong_trang", 40)]
    [InlineData("quan_cong", 40)] [InlineData("hiep_nghia", 40)] [InlineData("su_kien", 40)]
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
    [InlineData("5 vàng hoặc 1000 công trạng", "5 vàng hoặc 4000 công trạng")]
    [InlineData("500-1000 tích lũy tử quang các, 3000 chân khí", "2000-4000 tích lũy tử quang các, 12000 chân khí")]
    [InlineData("60.000 chân khí và 1.000 danh vọng", "240.000 chân khí và 4.000 danh vọng")]
    [InlineData("tăng thêm chân khí: 10000 + 4000 x cấp chuyển sinh", "tăng thêm chân khí: 40000 + 16000 x cấp chuyển sinh")]
    [InlineData("đổi lấy 100 điểm cống hiến bang hội", "đổi lấy 400 điểm cống hiến bang hội")]
    [InlineData("Khí Hải thêm 20.000 chân khí", "Khí Hải thêm 20.000 chân khí")]
    [InlineData("nhận được 10 Hiệp Nghĩa Chi Chứng", "nhận được 10 Hiệp Nghĩa Chi Chứng")]
    [InlineData("danh vọng đạt 10000", "danh vọng đạt 10000")]
    public void Descriptions_state_the_amount_received(string source, string shown) => Assert.Equal(shown, PointRate.InText(source));

    [Fact]
    public void Loaded_rewards_are_scaled_once_and_prices_stay()
    {
        var slots = Db.Value.NpcCatalog.ShopSlots;
        Assert.Contains("- 8000 chân khí\n- 400 danh vọng\n- 4000 công trạng", slots["115"].TooltipBbcode);
        Assert.Contains("3200 điểm công trạng", slots["30"].TooltipBbcode);
        Assert.Contains("800000 chân khí", slots["68"].TooltipBbcode);
        Assert.Contains("- 100 điểm sự kiện", slots["540"].TooltipBbcode);
        Assert.Contains("40000 tích lũy Tàng Kiếm", slots["349"].TooltipBbcode);
        Assert.Contains("9000 điểm tích lũy Tàng Kiếm", slots["588"].TooltipBbcode);
    }
}
