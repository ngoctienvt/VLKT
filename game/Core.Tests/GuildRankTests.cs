using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class GuildRankTests
{
    private static readonly Lazy<ContentDatabase> Db = new(() => ContentDatabase.LoadFromDirectory(TestPaths.ContentDir));

    [Theory]
    [InlineData(999, 0, "")] [InlineData(1_000, 1, "Kết Nghĩa")] [InlineData(3_999, 1, "Kết Nghĩa")] [InlineData(4_000, 2, "Huề Thủ")]
    [InlineData(8_000, 3, "Kim Lan")] [InlineData(16_000, 4, "Tề Tâm")] [InlineData(26_000, 5, "Đồng Hưởng")] [InlineData(40_000, 6, "Phó Hỏa")]
    [InlineData(64_000, 7, "Quần Hùng")] [InlineData(90_000, 8, "Hợp Mưu")] [InlineData(130_000, 9, "Chí Khí")] [InlineData(180_000, 10, "Đồng Cừu")]
    public void Level_ComesFromContribution(int contribution, int level, string name)
    {
        var p = new ProgressionState { HiepNghia = contribution };
        Assert.Equal((level, name), (p.GuildLevel, p.GuildName));
    }

    [Theory]
    [InlineData(4_000, 0)] [InlineData(8_000, .05)] [InlineData(180_000, .26)]
    public void Level_RaisesPhaDichAndVoCu(int contribution, double bonus)
    {
        var mods = new ProgressionState { HiepNghia = contribution }.GetProgressionModifiers().Where(m => m.Source == "bang_hoi").ToList();
        Assert.Equal(bonus, mods.Where(m => m.Stat == StatKey.PhaDichPct).Sum(m => m.Value), 9);
        Assert.Equal(bonus, mods.Where(m => m.Stat == StatKey.VoCuPct).Sum(m => m.Value), 9);
    }

    [Fact]
    public void Contribution_StopsAtTheLastThreshold()
    {
        var p = new ProgressionState { HiepNghia = 179_950 };
        p.AddPoint("hiep_nghia", 100);
        Assert.Equal(180_000, p.HiepNghia);
    }

    [Theory]
    [InlineData(115, 355)] [InlineData(116, 355)] [InlineData(117, 355)] [InlineData(118, 356)] [InlineData(119, 356)]
    [InlineData(120, 356)] [InlineData(121, 357)] [InlineData(538, 357)] [InlineData(539, 362)]
    public void ActivityMilestone_GivesHerbsAndContribution(int slotId, int mapItem)
    {
        var db = Db.Value;
        var reward = db.NpcCatalog.GetShopSlot(slotId)!.MatchReward!;
        string item = db.Sandbox!.Links.First(l => l.ItemId == mapItem).RuntimeId!;
        Assert.Equal(1, reward.Rewards[item]);
        var p = new ProgressionState { HoatBat = reward.Points };
        foreach (var earlier in HoatBatRules.Milestones(db.NpcCatalog).Where(s => s.MatchReward!.Points < reward.Points))
            p.ClaimedRewards.Add(HoatBatRules.ClaimKey(earlier.MatchReward!.Points));
        var inv = new Inventory();
        Assert.True(reward.Claim(p, inv, db, 1, out string message), message);
        Assert.Equal(1, inv.Bag.Single(i => i.ItemId == item).Quantity);
        Assert.Equal(400, p.HiepNghia);
    }

    [Theory]
    [InlineData("cai_bang", "tinh_y", DamageKind.Physical)] [InlineData("cai_bang", "o_y", DamageKind.Physical)]
    [InlineData("thuy_yen", "vu_tien", DamageKind.Physical)] [InlineData("thuy_yen", "linh_nu", DamageKind.Internal)]
    [InlineData("con_lon", "kiem_ton", DamageKind.Internal)] [InlineData("minh_giao", "huyet_nhan", DamageKind.Physical)]
    [InlineData("ngu_doc", "ta_hiep", DamageKind.Poison)] [InlineData("ngu_doc", "co_su", DamageKind.Poison)]
    [InlineData("thieu_lam", "vo_tong", DamageKind.Internal)] [InlineData("vo_dang", "tuc_gia", DamageKind.Physical)]
    public void BranchLabel_MatchesItsSkills(string sect, string branch, DamageKind kind) =>
        Assert.Equal(kind, Db.Value.Sects[sect].Branches.Single(b => b.Id == branch).PrimaryDamageKind);
}
