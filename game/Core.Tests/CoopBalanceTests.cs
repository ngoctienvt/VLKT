using System;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class CoopBalanceTests
{
    private static CombatEntity Mob(bool boss) => new()
    {
        IsBoss = boss, Team = 1, CurrentHp = 500,
        BaseStats = new CombatStats { MaxHp = 1000, NgoaiCong = 200, NoiKich = 100 }
    };

    [Theory]
    [InlineData(true, false, false, LootDelivery.Bag)]     // boss, người ở xa: vào túi
    [InlineData(true, false, true, LootDelivery.Ground)]
    [InlineData(true, true, false, LootDelivery.Ground)]
    [InlineData(false, false, false, LootDelivery.None)]   // quái thường, Tinh Anh: ở xa không có phần
    [InlineData(false, false, true, LootDelivery.Ground)]
    [InlineData(false, true, false, LootDelivery.Ground)]
    public void WorldLootReachesTheWholeRoomOnlyForBosses(bool boss, bool isKiller, bool nearby, LootDelivery expected)
        => Assert.Equal(expected, CoopBalance.WorldLoot(boss, isKiller, nearby));

    [Theory]
    [InlineData(1, 1.0)]
    [InlineData(2, 1.3)]
    [InlineData(3, 1.6)]
    [InlineData(4, 1.9)]
    public void HpPerPartySizeFollowsTheOriginalMap(int players, double hp)
        => Assert.Equal(hp, CoopBalance.HpMult(players), 9);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PartySizeScalesOnlyHpAndKeepsHpRatio(bool boss)
    {
        var mob = Mob(boss);
        var solo = mob.GetEffectiveStats();
        CoopBalance.SetPartySize(mob, 4);
        var st = mob.GetEffectiveStats();
        Assert.Equal(1900, st.MaxHp, 6);
        Assert.Equal(950, mob.CurrentHp, 6);
        Assert.Equal(solo.NgoaiCong, st.NgoaiCong, 6);
        Assert.Equal(solo.NoiKich, st.NoiKich, 6);
        Assert.Equal(solo.NgoaiPhong, st.NgoaiPhong, 6);

        CoopBalance.SetPartySize(mob, 1);
        Assert.Equal(1000, mob.GetEffectiveStats().MaxHp, 6);
        Assert.Equal(500, mob.CurrentHp, 6);
    }

    [Fact]
    public void EliteScalesLikeOtherMobs()
    {
        var mob = Mob(false);
        mob.IsElite = true;
        CoopBalance.SetPartySize(mob, 2);
        Assert.Equal(1300, mob.GetEffectiveStats().MaxHp, 6);
    }

    [Fact]
    public void DeadMobStaysDeadWhenPartyChanges()
    {
        var mob = Mob(true);
        mob.CurrentHp = 0;
        CoopBalance.SetPartySize(mob, 4);
        Assert.False(mob.IsAlive);
    }

    [Theory]
    [InlineData(3, 1, false, true, 3)]  // chạy ra xa giữa trận: boss không yếu đi
    [InlineData(1, 3, false, true, 3)]  // vào đánh giữa chừng: tăng
    [InlineData(3, 1, false, false, 1)] // boss đầy máu: tính lại
    [InlineData(4, 2, true, true, 2)]   // người rời phụ bản: giảm
    [InlineData(2, 0, true, true, 1)]
    public void ScalingPlayers(int current, int present, bool dungeon, bool damaged, int expected) =>
        Assert.Equal(expected, CoopBalance.ScalingPlayers(current, present, dungeon, damaged));

    [Fact]
    public void SharedSeedGivesEveryoneTheSameMasterDropsPlusOwnSectBook()
    {
        // Cả đội tung cùng hạt giống: trang bị giống nhau, chỉ người cùng phái với cao thủ có thêm sách của nhánh mình.
        for (int seed = 0; seed < 200; seed++)
        {
            var own = CaoThuMonPhaiEvent.Drops(1, 4, 1, new Random(seed));
            var other = CaoThuMonPhaiEvent.Drops(1, 4, 0, new Random(seed));
            Assert.All(other, id => Assert.Contains(id, own));
        }
    }
}
