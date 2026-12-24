using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class TuLinhAutoTests
{
    [Fact]
    public void WatersItselfEvery15sOrderWithSixtySecondCooldown()
    {
        var t = new TuLinhTree();
        Assert.Equal(TuLinhAutoStep.None, TuLinhRules.AutoTick(t, true, 14.9));
        Assert.Equal(TuLinhAutoStep.Water, TuLinhRules.AutoTick(t, true, 0.1));   // 15s: YndM ra lệnh, vào hồi 60s
        Assert.Equal(60, t.NourishCooldown);
        int fired = 0;
        for (int i = 0; i < 59; i++) { TuLinhRules.Tick(t, 1); if (TuLinhRules.AutoTick(t, true, 1) != TuLinhAutoStep.None) fired++; }
        Assert.Equal(0, fired);                                                   // 30s, 45s, 60s: đang hồi
        TuLinhRules.Tick(t, 1);
        Assert.Equal(TuLinhAutoStep.Water, TuLinhRules.AutoTick(t, true, 1));     // 75s
    }

    [Fact]
    public void WithoutTienLoWarnsOnceAndKeepsTheCooldownFree()
    {
        var t = new TuLinhTree();
        int warned = 0;
        for (int i = 0; i < 100; i++) if (TuLinhRules.AutoTick(t, false, 1) == TuLinhAutoStep.WarnNoTienLo) warned++;
        Assert.Equal(1, warned);
        Assert.Equal(0, t.NourishCooldown);

        // Mua được Tiên Lộ thì nhịp 15s kế tưới ngay; hết lần nữa thì báo lại.
        for (int i = 0; i < 4; i++) Assert.Equal(TuLinhAutoStep.None, TuLinhRules.AutoTick(t, true, 1));
        Assert.Equal(TuLinhAutoStep.Water, TuLinhRules.AutoTick(t, true, 1));
        t.NourishCooldown = 0;
        Assert.Equal(TuLinhAutoStep.WarnNoTienLo, TuLinhRules.AutoTick(t, false, 15));
    }

    [Fact]
    public void FiveWateringsFitInsideTheTreeLifetime()
    {
        var t = new TuLinhTree();
        int seconds = 0;
        while (t.Growth < TuLinhRules.MaxGrowth && !TuLinhRules.Tick(t, 1).died)
        {
            seconds++;
            if (TuLinhRules.AutoTick(t, true, 1) == TuLinhAutoStep.Water) TuLinhRules.Nourish(t, 0, new System.Random(1));
        }
        Assert.Equal(5, t.Growth);
        Assert.Equal(255, seconds);
    }
}
