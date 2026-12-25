using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class MobRebirthTagTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Theory]
    [InlineData(4, 4, RebirthDanger.Fair, "")]
    [InlineData(4, 2, RebirthDanger.Fair, "")]
    [InlineData(4, 5, RebirthDanger.Higher, "Hơn bạn 1 chuyển sinh: bạn chỉ gây 50% sát thương")]
    [InlineData(4, 7, RebirthDanger.TooHigh, "Hơn bạn 3 chuyển sinh: bạn chỉ gây 1% sát thương")]
    public void DangerFollowsTheDamagePenalty(int hero, int mob, RebirthDanger danger, string penalty)
    {
        Assert.Equal(danger, MobRebirthTag.DangerOf(hero, mob));
        Assert.Equal(penalty, MobRebirthTag.Penalty(hero, mob));
    }

    [Fact]
    public void BossesSpellItOutAndMobsStayShort()
    {
        Assert.Equal("Chuyển Sinh 7", MobRebirthTag.Overhead(7, true));
        Assert.Equal("CS7", MobRebirthTag.Overhead(7, false));
        Assert.Equal("Chưa Chuyển Sinh", MobRebirthTag.Full(0));
    }

    [Fact]
    public void OnlyDungeonMobsAreTagged()
    {
        Assert.True(MobRebirthTag.InDungeon("dg_boss_1_1_0", 0, 0));
        Assert.True(MobRebirthTag.InDungeon("wb_n0BO_1", -225.25, -110.5));
        Assert.False(MobRebirthTag.InDungeon("creep_1", 0, 0));
    }

    [Fact]
    public void StageRebirthUsesTheStagesOwnTier()
    {
        var feast = Db.Dungeons["yen_tiec_long_mon"];
        Assert.Equal(2, MobRebirthTag.OfStage(feast, feast.Stages[0], 2));
        Assert.Equal(8, MobRebirthTag.OfStage(feast, feast.Stages[6], 2));
        Assert.Equal(5, MobRebirthTag.OfStage(feast, null, 5));
    }
}
