using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DungeonDifficultyTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void ChoicesRunFromOwnRebirthDownToTheDungeonFloor()
    {
        Assert.Equal(new[] { 3, 2, 1, 0 }, DungeonDifficulty.Choices(Db.Dungeons["tang_kiem"], 3, false));
        Assert.Equal(new[] { 7, 6, 5 }, DungeonDifficulty.Choices(Db.Dungeons["luong_son_bac"], 7, false));
    }

    [Theory]
    [InlineData(-1, 7, DungeonDifficulty.Auto)]
    [InlineData(6, 7, 6)]
    [InlineData(12, 7, 7)]  // không vượt bậc của mình
    [InlineData(0, 7, 5)]   // không thấp hơn yêu cầu của phụ bản
    public void ResolveKeepsTheChoiceInRange(int chosen, int own, int expected)
        => Assert.Equal(expected, DungeonDifficulty.Resolve(Db.Dungeons["luong_son_bac"], chosen, own, false));

    [Fact]
    public void TestModeReachesTheHighestStage()
        => Assert.Equal(11, DungeonDifficulty.Resolve(Db.Dungeons["quang_minh_dinh"], 12, 0, true));

    [Theory]
    [InlineData("cuu_tang_yeu_thap")]
    [InlineData("quy_mon_hoi_lang")]
    public void TowerAndOpenZoneHaveNoChoice(string id)
    {
        Assert.Empty(DungeonDifficulty.Choices(Db.Dungeons[id], 12, false));
        Assert.Equal(DungeonDifficulty.Auto, DungeonDifficulty.Resolve(Db.Dungeons[id], 5, 12, false));
    }
}
