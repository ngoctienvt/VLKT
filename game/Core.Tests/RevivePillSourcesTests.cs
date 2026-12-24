using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RevivePillSourcesTests
{
    private sealed class FixedRandom(double value) : Random { public override double NextDouble() => value; }

    [Theory]
    [InlineData(0.0, 1)]
    [InlineData(0.199, 1)]
    [InlineData(0.2, 0)]
    [InlineData(0.99, 0)]
    public void Elite_gives_one_pill_twenty_percent_of_the_time(double roll, int pills)
    {
        var bag = new Inventory();
        Assert.Equal(pills == 1, RevivePillSources.TryEliteDrop(bag, new FixedRandom(roll)));
        Assert.Equal(pills, bag.CountOf(DeathRules.ReviveItemId));
    }
}
