using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Đấu trường riêng: khoét đường đi và dời ải của phụ bản.</summary>
public class ArenaTests
{
    private static PathingMap BlockedMap() => new(400, 400, -6400, -6400, 32, System.Linq.Enumerable.Repeat(PathingMap.NoWalkBit, 160000).ToArray());

    [Fact]
    public void CarveOpensFloorAndKeepsWallAndPillarsBlocked()
    {
        var map = BlockedMap();
        var a = new ArenaDef { CenterX = 0, CenterZ = 0, Radius = 20, Pillars = { new ArenaPillar { X = 5, Z = 0, Radius = 1.5 } } };
        ArenaCatalog.Carve(map, a);
        Assert.True(map.IsWalkable(0, 0));
        Assert.True(map.IsWalkable(-18, 0));
        Assert.False(map.IsWalkable(5, 0));     // cột
        Assert.False(map.IsWalkable(22, 0));    // vành tường
        Assert.False(map.IsWalkable(40, 0));    // ngoài sân vẫn chặn
        Assert.Equal(map.RegionAt(-18, 0), map.RegionAt(10, 10));
    }

    [Fact]
    public void ContentMovesDungeonStagesIntoArena()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.Content);
        foreach (var a in db.Arenas)
        {
            var dg = db.Dungeons[a.DungeonId];
            Assert.NotEmpty(dg.Stages);
            foreach (var st in dg.Stages)
            {
                Assert.True(a.Contains(st.PlayerSpawnX!.Value, st.PlayerSpawnZ!.Value));
                Assert.True(a.Contains(st.BossSpawnX!.Value, st.BossSpawnZ!.Value));
            }
        }
    }
}
