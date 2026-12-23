using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class PlaceNamesTests
{
    [Fact]
    public void Describe_NamesDirectionAndRoundedDistance()
    {
        var places = new[] { ("Biện Kinh", 0.0, 0.0), ("Đào Hoa Đảo", 1000.0, 0.0) };
        Assert.Equal("Biện Kinh", PlaceNames.Describe(places, 1, 1));
        Assert.Equal("phía bắc Biện Kinh, cách khoảng 200 m", PlaceNames.Describe(places, 0, -203));
        Assert.Equal("phía tây nam Đào Hoa Đảo, cách khoảng 140 m", PlaceNames.Describe(places, 900, 100));
        Assert.Equal("", PlaceNames.Describe(places, 0, -203, 160));
    }

    [Fact]
    public void EveryGatherRegionHasAPlace()
    {
        foreach (var skill in GatherNodes.Skills)
            for (int tier = 1; tier <= 10; tier++)
                Assert.NotEqual("", PlaceNames.GatherPlace(skill.Key, tier));
        Assert.Equal("", PlaceNames.GatherPlace("Eitn", 11));
    }
}
