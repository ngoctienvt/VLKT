using System;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class TuLinhTests
{
    [Fact]
    public void PlantOnlyInCitiesAndOncePerPlayer()
    {
        Assert.Null(TuLinhRules.CanPlant(null, 5000, 4000));                 // rect in
        Assert.Null(TuLinhRules.CanPlant(null, 3424 - 31, 2176 - 31));       // VeO nới 32
        Assert.Equal("Cây Tứ Linh chỉ có thể trồng ở các thành thị!", TuLinhRules.CanPlant(null, 0, 0));
        Assert.Equal("Trong mỗi khoảng thời gian chỉ có thể trồng 1 cây Tứ Linh!", TuLinhRules.CanPlant(new TuLinhTree(), 5000, 4000));
    }

    [Fact]
    public void TreeLives900sAndNotifiesEveryMinute()
    {
        var t = new TuLinhTree();
        string? n1 = null;
        for (int i = 0; i < 60; i++) n1 = TuLinhRules.Tick(t, 1).notice ?? n1;
        Assert.Equal("Thời gian tồn tại Cây Tứ Linh còn lại 841 giây! [Tưới: 0/5]", n1); // mU91: Ak về 0 ở giây 60, At = 841
        Assert.False(TuLinhRules.Tick(t, 839).died);
        Assert.True(TuLinhRules.Tick(t, 1).died);
    }

    [Fact]
    public void FifthNourishHarvests()
    {
        var t = new TuLinhTree();
        var rng = new Random(2);
        for (int i = 1; i < 5; i++) Assert.Null(TuLinhRules.Nourish(t, 3, rng));
        var h = TuLinhRules.Nourish(t, 3, rng)!.Value;
        Assert.InRange(h.Bac, 5000, 10000);
        Assert.Equal(0, h.Bac % 1000);
        Assert.Equal(150_000, h.Exp);                 // 15 × FZ
        Assert.Equal(2000 + 3 * 800, h.ChanKhi);      // 2Fh + CF × 800
        Assert.InRange(h.FruitItem, 137, 140);
        Assert.Equal((453, 10), (h.ExtraItem, h.HoatBat));
        Assert.Equal(1.2, TuLinhRules.Scale(5), 9);
    }

    [Fact]
    public void FruitRewards()
    {
        Assert.Equal(9000, TuLinhRules.ThanhLongQuaBac(2));
        var rng = new Random(4);
        for (int i = 0; i < 100; i++) Assert.InRange(TuLinhRules.HuyenVuCanStones(2, rng), 3, 7);
    }
}
