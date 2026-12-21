using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class TuLinhAutoTests
{
    [Fact]
    public void AutoNourishEvery15sOrderWithSixtySecondCooldown()
    {
        var t = new TuLinhTree();
        Assert.False(TuLinhRules.AutoTick(t, true, 14.9));
        Assert.True(TuLinhRules.AutoTick(t, true, 0.1));      // 15s: YndM ra lệnh, vào hồi 60s
        Assert.Equal(60, t.NourishCooldown);
        int fired = 0;
        for (int i = 0; i < 59; i++) { TuLinhRules.Tick(t, 1); if (TuLinhRules.AutoTick(t, true, 1)) fired++; }
        Assert.Equal(0, fired);                              // 30s, 45s, 60s: đang hồi
        TuLinhRules.Tick(t, 1);
        Assert.True(TuLinhRules.AutoTick(t, true, 1));        // 75s
    }

    [Fact]
    public void AutoOffNeverCasts()
    {
        var t = new TuLinhTree();
        for (int i = 0; i < 100; i++) Assert.False(TuLinhRules.AutoTick(t, false, 1));
        Assert.Equal(0, t.NourishCooldown);
    }
}
