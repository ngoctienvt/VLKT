using Xunit;
namespace VLKT.Core.Tests;

public class BoPhiYenFollowUpTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Content")));

    [Fact]
    public void ThiHoangKillSpawnsVanCotAfter600sForLifetime600()
    {
        var f = Assert.Single(Db.WorldBosses.FollowUps);
        Assert.Equal(("n0C6", "n0BR", 600.0, 600.0), (f.AfterKill, f.UnitId, f.DelaySeconds, f.LifetimeSeconds));
        Assert.Equal((-8944.0, 4736.0), (f.Spawn.X, f.Spawn.Y));
        var data = new WorldBossScheduleData { FollowUps = { f } };
        var s = new WorldBossScheduler(data, new Random(1));
        s.Advance(10);
        s.NotifyUnitKilled("n0C6");
        Assert.Empty(s.Advance(599.5));
        var spawn = Assert.Single(s.Advance(1));
        Assert.Equal(WorldBossEventKind.Spawn, spawn.Kind);
        Assert.Equal("n0BR", spawn.UnitId);
        Assert.Contains("xuất hiện", spawn.Announce);
        Assert.Empty(s.Advance(598));
        var gone = Assert.Single(s.Advance(2));
        Assert.Equal(WorldBossEventKind.Despawn, gone.Kind);
        Assert.Contains("biến mất", gone.Announce);
        Assert.True(Db.WorldBosses.IsScheduled("n0BR"));
        Assert.True(Db.WorldBosses.IsScheduled("n0E7"));
    }

    [Fact]
    public void BoPhiYenAreaFreezeAndRewards()
    {
        Assert.True(BoPhiYenRules.InSummonArea(28480, -16192));
        Assert.False(BoPhiYenRules.InSummonArea(20000, -16192));
        Assert.Equal(6, BoPhiYenRules.FrozenSeconds);
        Assert.Equal(425, BoPhiYenRules.LifetimeSeconds);
        var r = BoPhiYenRules.Reward(5, new Random(3));
        Assert.Equal((750, 15000L, 5), (r.Party!.DanhVong, r.Party.Silver, r.Party.HoatBat));
        Assert.Equal((0x206D, 0x207C), (r.Gear[0].Min, r.Gear[0].Max));
        Assert.Contains(r.Items[0].Min, new[] { 402, 403, 404 });
        Assert.Equal(453, r.Items[1].Min);
        Assert.Equal((15, 2000), BoPhiYenRules.SummonerReward(5));
        int n403 = 0, n404 = 0;
        var rng = new Random(7);
        for (int i = 0; i < 20000; i++)
        {
            int k = BoPhiYenRules.Reward(5, rng).Items[0].Min;
            if (k == 404) n404++; else if (k == 403) n403++;
        }
        Assert.InRange(n404 / 20000.0, .02, .04);           // 3%
        Assert.InRange(n403 / 20000.0, .97 * .3 - .02, .97 * .3 + .02); // (15 + 3·5)% của phần còn lại
    }
}
