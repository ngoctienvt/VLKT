using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RebirthRequirementsTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void FirstRebirthListsEveryCondition()
    {
        var hero = new CombatEntity { Level = 100 };
        var state = new ProgressionState { DanhVong = 20_000, SuMonPoints = 14_999, ChanKhi = 40_000 };
        var needs = RebirthRequirements.For(RebirthRequirements.NextSlot(Db, state)!, hero, new Inventory { Gold = 149, Silver = 0 }, state);
        Assert.Equal(new long[] { 100, 20_000, 15_000, 150, 40_000, 1 }, needs.Select(n => n.Need));
        Assert.Equal(new[] { true, true, false, false, true, false }, needs.Select(n => n.Met));
        Assert.Equal(new[] { false, false, false, true, true, true }, needs.Select(n => n.Spent));
    }

    /// <summary>Danh sách báo đủ thì chuyển sinh phải được; thiếu bất kỳ mục nào thì không.</summary>
    [Fact]
    public void ListAgreesWithTheRealCheckForEveryTier()
    {
        for (int cs = 0; cs < 12; cs++)
            for (int missing = -1; missing < 6; missing++)
            {
                var state = new ProgressionState { ChuyenSinh = cs, CsPath = ChuyenSinhPath.Long };
                var slot = RebirthRequirements.NextSlot(Db, state)!;
                var hero = new CombatEntity { Level = missing == 0 ? 99 : 100, ChuyenSinh = cs };
                state.DanhVong = slot.RequiredDanhVong - (missing == 1 ? 1 : 0);
                state.SuMonPoints = slot.RequiredSuMonPoints - (missing == 2 ? 1 : 0);
                var inv = new Inventory { Gold = slot.PriceGold - (missing == 3 ? 1 : 0), Silver = 0 };
                state.ChanKhi = slot.ChanKhiCost - (missing == 4 ? 1 : 0);
                if (missing != 5) Assert.True(inv.AddItem(slot.ReqMaterials.Single().ItemId));
                bool listed = RebirthRequirements.For(slot, hero, inv, state).All(n => n.Met);
                Assert.Equal(missing == -1, listed);
                Assert.Equal(listed, NpcShopLogic.TryPurchaseOrCraft(slot, hero, inv, state, Db, 1, out _));
            }
        Assert.Null(RebirthRequirements.NextSlot(Db, new ProgressionState { ChuyenSinh = 12 }));
    }

    [Theory]
    [InlineData(ChuyenSinhPath.Long)]
    [InlineData(ChuyenSinhPath.Phung)]
    [InlineData(ChuyenSinhPath.Ho)]
    [InlineData(ChuyenSinhPath.Quy)]
    public void PathSlotChoosesThatPathForFreeTheFirstTime(ChuyenSinhPath path)
    {
        var state = new ProgressionState();
        var inv = new Inventory { Gold = 0 };
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(RebirthRequirements.PathSlot(Db, path)!, new CombatEntity(), inv, state, Db, 1, out _));
        Assert.Equal(path, state.CsPath);
        Assert.Equal(0, state.ChuyenSinh);
        Assert.Equal(0, inv.Gold);
    }

    [Fact]
    public void NoTextClaimsARebirthCap() =>
        Assert.DoesNotContain(Db.NpcCatalog.ShopSlots.Values, s => s.TooltipBbcode.Contains("mở giới hạn chuyển sinh", StringComparison.Ordinal));
}
