using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class SolarTermClockTests
{
    [Theory]
    [InlineData(0, "Lập Hạ 1", 1200, false)]
    [InlineData(1199, "Lập Hạ 1", 1, false)]
    [InlineData(1200, "Tiểu Mãn 2", 1200, true)]
    [InlineData(2099, "Tiểu Mãn 2", 301, true)]
    [InlineData(2100, "Tiểu Mãn 2", 300, false)]
    [InlineData(2400, "Mang Chủng 3", 1200, true)]
    [InlineData(6000, "Đại Thử 6", 1200, true)]
    [InlineData(7200, "Lập Hạ 7", 1200, true)]
    public void CountsDownToTheNextFairyVisit(double elapsed, string title, double remaining, bool present)
        => Assert.Equal(new SolarTermClock.State(title, remaining, present), SolarTermClock.At(elapsed));

    [Fact]
    public void ReachesZeroExactlyWhenTheFairyAppears()
    {
        var schedule = new TimedNpcSchedule(HaVuTienTuRules.PeriodSeconds, HaVuTienTuRules.LifetimeSeconds);
        while (schedule.Advance(1) != TimedNpcChange.Appeared) { }
        Assert.Equal(1, SolarTermClock.At(schedule.Time - 1).Remaining);
        Assert.True(SolarTermClock.At(schedule.Time).FairyPresent);
    }
}
