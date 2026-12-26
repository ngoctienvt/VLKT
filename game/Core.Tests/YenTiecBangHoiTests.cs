using System;
using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class YenTiecBangHoiTests
{
    [Fact]
    public void SetupNeedsThreeToolsAndOneFeast()
    {
        var bag = new Dictionary<int, int> { [1] = 1, [2] = 1 };
        var taken = new List<int>();
        bool Take(int item) { taken.Add(item); return true; }
        Assert.Equal("Cần Bàn Tiệc, Bộ Nấu Bếp và Bộ Đồ Ăn trong Hành Trang hoặc Túi Dụng Cụ để thiết lập yến tiệc bang hội!",
            YenTiecRules.TrySetup(bag, false, _ => 0, Take));
        Assert.Equal((1, 1), (bag[1], bag[2]));
        bag[3] = 2;
        Assert.Equal("Yến tiệc vẫn đang được mở!", YenTiecRules.TrySetup(bag, true, _ => 0, Take));
        Assert.Null(YenTiecRules.TrySetup(bag, false, _ => 1, Take));
        Assert.Equal((0, 0, 1), (bag[1], bag[2], bag[3]));
        Assert.Empty(taken); // đã đủ trong túi thì không đụng Hành Trang
    }

    [Fact]
    public void SetupTakesMissingToolsFromInventory()
    {
        var bag = new Dictionary<int, int> { [2] = 1 };
        var taken = new List<int>();
        bool Take(int item) { taken.Add(item); return true; }
        // Thiếu Bộ Đồ Ăn (184) ở cả hai nơi: không trừ món nào.
        Assert.NotNull(YenTiecRules.TrySetup(bag, false, item => item == 182 ? 1 : 0, Take));
        Assert.Equal(1, bag[2]);
        Assert.Empty(taken);
        Assert.Null(YenTiecRules.TrySetup(bag, false, _ => 1, Take));
        Assert.Equal(new[] { 182, 184 }, taken);
        Assert.Equal(0, bag[2]);
    }

    [Fact]
    public void ToolBagListsAllEightSlotsAndSetupStatusTheThreeTools()
    {
        var bag = new Dictionary<int, int> { [2] = 1, [8] = 3 };
        Assert.Equal("Bộ Nấu Bếp: 0/50\nBàn Tiệc: 1/50\nBộ Đồ Ăn: 0/50\nMinh Mạng Chi Tửu: 0/50\n" +
            "Lợn Cắp Nách: 0/50\nBò Kobe: 0/50\nThịt Nguội: 0/50\nDê Bảy Nở: 3/50", YenTiecRules.ToolBagText(bag));
        Assert.Equal("Đang có: Bộ Nấu Bếp 0, Bàn Tiệc 3, Bộ Đồ Ăn 0.",
            YenTiecRules.SetupStatus(bag, item => item == 183 ? 2 : 0));
    }

    [Fact]
    public void TablePositionsCircleLa()
    {
        var (x, y) = YenTiecRules.TablePosition(3); // 180°
        Assert.Equal(-22112 - 300, x, 6);
        Assert.Equal(-28192, y, 6);
    }

    [Fact]
    public void TickRewardFollowsYwtc7()
    {
        var f = new YenTiecFeast { DishCount = 2, Bonus = .3 };
        var r = YenTiecRules.TickReward(f, 4, 0.25);
        Assert.Equal((long)(19 * 1000 * 1.3 * 1.25), r.Exp);
        Assert.Equal((long)(1400 * 1.3), r.ChanKhi);
        Assert.Equal(65, r.CongHien);
    }

    [Fact]
    public void OfferPrefersToolBagThenInventoryInDishOrder()
    {
        var f = new YenTiecFeast();
        var bag = new Dictionary<int, int> { [5] = 1 };
        var taken = new List<int>();
        Assert.Equal("Bạn đã dâng lên Lợn Cắp Nách, số món ăn đã dâng: 1", YenTiecRules.Offer(f, bag, i => { taken.Add(i); return false; }));
        Assert.Equal(new[] { 185 }, taken);
        Assert.Equal("Bạn đã dâng lên Minh Mạng Chi Tửu, số món ăn đã dâng: 2", YenTiecRules.Offer(f, bag, i => i == 185));
        Assert.Equal(4, YenTiecRules.EndReward(new YenTiecFeast { DishCount = 3 }, new Random(1)).GuildTokens);
        Assert.Equal(0, YenTiecRules.EndReward(new YenTiecFeast(), new Random(1)).GuildTokens);
    }

    [Fact]
    public void ExchangeCosts() =>
        Assert.Equal(new[] { (10, true, 105, 111), (40, true, 112, 118), (2, false, 193, 193) },
            new[] { YenTiecRules.Exchange(1), YenTiecRules.Exchange(2), YenTiecRules.Exchange(3) });
}
