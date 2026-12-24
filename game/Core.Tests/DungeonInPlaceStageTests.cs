using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DungeonInPlaceStageTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static DungeonInstance At(string id, int stage)
    {
        var d = new DungeonInstance(Db.Dungeons[id], 12);
        d.JumpToStage(stage - 1);
        return d;
    }

    [Theory]
    [InlineData("thai_hu", 15)]
    [InlineData("sat_thu_duong", 18)]
    [InlineData("tu_quang_cac", 7)]
    [InlineData("yen_tiec_long_mon", 7)]
    [InlineData("cuu_tang_yeu_thap", 9)]
    public void WholeDungeonRunsInOnePlace(string id, int stages)
    {
        Assert.Equal(stages, At(id, 1).ActiveStages.Count);
        for (int s = 1; s < stages; s++) Assert.True(At(id, s).NextStageInPlace, $"{id} ải {s}");
        Assert.False(At(id, stages).NextStageInPlace);
    }

    [Fact]
    public void MovingStagesStillAsk()
    {
        for (int s = 1; s <= 6; s++) Assert.False(At("tang_kiem", s).NextStageInPlace);
        Assert.True(At("tang_kiem", 7).NextStageInPlace);
        Assert.False(At("luong_son_bac", 1).NextStageInPlace);
        var d = At("tang_kiem", 1);
        d.MarkStageClearedPendingAdvance();
        d.Tick(60);
        Assert.False(d.ReadyForNextStage);
    }

    [Fact]
    public void ThaiHuContinuesAfterTenSecondsWhileTheClockKeepsRunning()
    {
        var d = At("thai_hu", 1);
        double before = d.RemainingSeconds;
        Assert.False(d.ReadyForNextStage);
        d.MarkStageClearedPendingAdvance();
        Assert.Equal(10, d.NextStageIn);
        d.Tick(9.5);
        Assert.False(d.ReadyForNextStage);
        d.Tick(0.5);
        Assert.True(d.ReadyForNextStage);
        Assert.Equal(before - 10, d.RemainingSeconds, 6);
        d.CompleteCurrentStage();
        Assert.False(d.ReadyForNextStage);
    }

    /// <summary>Lương Sơn, Quang Minh đã có 10 và 6 giây trễ trong dữ liệu ải kế: không cộng thêm lần nữa.</summary>
    [Theory]
    [InlineData("luong_son_bac", 2)]
    [InlineData("luong_son_bac", 8)]
    [InlineData("quang_minh_dinh", 1)]
    [InlineData("tang_kiem", 7)]
    public void OwnStartDelayReplacesThePause(string id, int stage)
    {
        var d = At(id, stage);
        d.MarkStageClearedPendingAdvance();
        Assert.Equal(0, d.NextStageIn);
        Assert.True(d.ReadyForNextStage);
    }

    [Fact]
    public void TowerClockPausesBetweenFloors()
    {
        var d = At("cuu_tang_yeu_thap", 1);
        d.BeginCurrentStage(0, 1);
        d.MarkStageClearedPendingAdvance();
        Assert.True(d.ClockPaused);
        d.Tick(10);
        Assert.Equal(600, d.RemainingSeconds);
        Assert.True(d.ReadyForNextStage);
    }

    [Fact]
    public void ClockLevelsAndText()
    {
        Assert.Equal(DungeonClockLevel.Normal, DungeonClock.LevelOf(300.1));
        Assert.Equal(DungeonClockLevel.Warning, DungeonClock.LevelOf(300));
        Assert.Equal(DungeonClockLevel.Warning, DungeonClock.LevelOf(60.1));
        Assert.Equal(DungeonClockLevel.Critical, DungeonClock.LevelOf(60));
        Assert.Equal("19:00", DungeonClock.Format(1140));
        Assert.Equal("01:00", DungeonClock.Format(59.2));
        Assert.Equal("00:00", DungeonClock.Format(-1));
        Assert.Equal("Phó bản còn 5 phút!", DungeonClock.WarningFor(DungeonClockLevel.Normal, 299));
        Assert.Null(DungeonClock.WarningFor(DungeonClockLevel.Warning, 299));
        Assert.Equal("Phó bản chỉ còn 1 phút!", DungeonClock.WarningFor(DungeonClockLevel.Warning, 60));
        Assert.Null(DungeonClock.WarningFor(DungeonClockLevel.Normal, 0));
    }

    [Fact]
    public void UsableItemsAreMarkedWithoutBecomingMedicine()
    {
        int[] usable = { TuLinhRules.Seed, 65, 78, LinhDieuRules.MatQuaFirst, BoPhiYenRules.SummonItem, 427, EventItemRules.DuaHau, 497, 501 };
        foreach (int i in usable)
        {
            var item = Db.Items[Db.Sandbox!.Links.Single(l => l.ItemId == i).RuntimeId!];
            Assert.True(item.IsUsable, $"{i} {item.Name}");
        }
        Assert.False(Db.Items["mat_tien_lo"].IsUsable);
    }
}
