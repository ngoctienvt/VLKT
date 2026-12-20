using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class ThanhHoaDanTests
{
    [Fact]
    public void FiveColorsMakeNguSacFlame()
    {
        var c = new Dictionary<int, int>();
        for (int j = 497; j <= 500; j++)
        {
            var r = ThanhHoaDanRules.UseFlame(c, j);
            Assert.Equal((50_000L, 3, false), (r.Exp, r.EventPoints, r.MadeNguSac));
        }
        ThanhHoaDanRules.UseFlame(c, 497);
        Assert.True(ThanhHoaDanRules.UseFlame(c, 501).MadeNguSac);
        Assert.Equal(new Dictionary<int, int> { [1] = 1, [2] = 0, [3] = 0, [4] = 0, [5] = 0 }, c);
    }

    [Fact]
    public void ColorCapsAtNine()
    {
        var c = new Dictionary<int, int>();
        for (int i = 0; i < 12; i++) ThanhHoaDanRules.UseFlame(c, 499);
        Assert.Equal(9, c[3]);
    }

    [Fact]
    public void TurnInFollowsZ1J() =>
        Assert.Equal(new ThanhHoaDanRules.TurnInResult(30_000, 30_000, 10, 1), ThanhHoaDanRules.TurnIn());
}
