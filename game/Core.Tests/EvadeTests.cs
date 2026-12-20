using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Khung bất tử khi né (Khinh Công): hết theo thời gian.</summary>
public class EvadeTests
{
    [Fact]
    public void EvadeTimerCountsDownAndEnds()
    {
        var e = new CombatEntity { EvadeTimer = 0.4 };
        Assert.True(e.IsEvading);
        e.Tick(0.25);
        Assert.True(e.IsEvading);
        e.Tick(0.25);
        Assert.False(e.IsEvading);
    }
}
