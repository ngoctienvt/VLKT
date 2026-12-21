using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoDpsMeterTests
{
    [Fact]
    public void Dps10s_AndBreakdown_ComputeExactValues()
    {
        var meter = new AutoDpsMeter();
        meter.RecordDamage(1.0, "sk_a", 1000);  // ngoài cửa sổ 10s khi xét tại t=15
        meter.RecordDamage(6.0, "sk_a", 2000);  // trong cửa sổ 10s [5..15]
        meter.RecordDamage(10.0, "sk_b", 3000); // trong cửa sổ 10s [5..15]
        meter.RecordDamage(14.0, "sk_a", 5000); // trong cửa sổ 10s [5..15]

        // Tổng trong 10s tại t=15: 2000 + 3000 + 5000 = 10000 -> DPS 10s = 1000/s
        Assert.Equal(1000.0, meter.Dps10s(15.0), precision: 6);

        // Tổng trong 60s tại t=15: 1000 + 2000 + 3000 + 5000 = 11000 -> DPS 60s = 11000 / 60
        Assert.Equal(11000.0 / 60.0, meter.Dps60s(15.0), precision: 6);

        var bd = meter.Breakdown(15.0, windowSeconds: 10.0);
        Assert.Equal(2, bd.Count);
        Assert.Equal("sk_a", bd[0].SkillId);
        Assert.Equal(7000.0, bd[0].TotalDamage, precision: 6);
        Assert.Equal(70.0, bd[0].SharePct, precision: 6);
        Assert.Equal("sk_b", bd[1].SkillId);
        Assert.Equal(30.0, bd[1].SharePct, precision: 6);
    }

    [Fact]
    public void AutoPlayLog_RingBufferKeepsAtMost50Entries()
    {
        var log = new AutoPlayLog(50);
        for (int i = 1; i <= 75; i++)
            log.Add(i, $"Act {i}", $"Reason {i}", "OK");

        Assert.Equal(50, log.Entries.Count);
        Assert.Equal("Act 26", log.Entries[0].Action);
        Assert.Equal("Act 75", log.Entries[^1].Action);
    }
}
