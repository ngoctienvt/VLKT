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
        // Chỉ chỗ NPC: không kèm khoảng cách.
        Assert.Equal("Biện Kinh", PlaceNames.Around(places, 1, 1));
        Assert.Equal("phía bắc Biện Kinh", PlaceNames.Around(places, 0, -203));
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

    [Theory]
    [InlineData("Eitn", 5, "Giang Tân Thôn", "giang_tan")]       // Thái Bạch Tinh Kim
    [InlineData("Hz6S", 5, "Giang Tân Thôn", "giang_tan")]       // Hồng Tơ
    [InlineData("KW7k", 5, "Võ Đang", "vo_dang")]
    [InlineData("KW7k", 7, "Thiếu Lâm", "thieu_lam")]
    [InlineData("KW7k", 10, "Tây Song Bản Nạp Nam", "tay_song_nam")]
    [InlineData("KjFc", 7, "Tây Song Bản Nạp Bắc", "tay_song_bac")]
    [InlineData("Eitn", 4, "Đào Hoa Đảo", "dao_hoa_dao")]
    public void GatherPlace_MatchesTheRegionTheNodesStandIn(string skill, int tier, string place, string block)
    {
        Assert.Equal(place, PlaceNames.GatherPlace(skill, tier));
        var r = GatherNodes.Regions.Single(x => x.Skill.Key == skill && x.Tier == tier);
        double tx = ((r.MinX + r.MaxX) / 128 + 480) / 2, ty = ((r.MinY + r.MaxY) / 128 + 480) / 2;
        Assert.Contains(WorldLayout.Expanded.Blocks, b => b.Id == block && b.ContainsSrc(tx, ty));
    }

    [Fact]
    public void Places_MoveWithTheWorldLayout()
    {
        var area = XaPhuAreas.Find("giang_tan_thon")!;
        Assert.Contains(PlaceNames.All(null), p => p == (area.Name, area.Point.X, area.Point.Z));
        var (x, z) = WorldLayout.Expanded.Forward(area.Point.X, area.Point.Z);
        Assert.NotEqual((area.Point.X, area.Point.Z), (x, z));
        Assert.Contains(PlaceNames.All(WorldLayout.Expanded), p => p == (area.Name, x, z));
    }
}
