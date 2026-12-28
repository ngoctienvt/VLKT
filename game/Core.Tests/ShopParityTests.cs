using System;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public sealed class ShopParityTests
{
    private static readonly Lazy<ContentDatabase> Db = new(() => ContentDatabase.LoadFromDirectory(
        System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Content"))));

    [Fact]
    public void HiepNghiaGridAndTooltipsShowTheCurrencySpentByTheShop()
    {
        var db = Db.Value;
        var grid = db.NpcCatalog.GetOptionGrid(114, "n05A")!;
        var env = Env(new CombatEntity { Id = "p" }, new ProgressionState { HiepNghia = 400, HiepNghiaChiChung = 99 });
        Assert.Equal("Hiệp Nghĩa Chi Chứng", grid.PointLabel);
        Assert.Equal(99, env.Prog.GetPoint(grid.PointKey));
        foreach (int id in grid.Slots.Where(i => i > 0))
        {
            Assert.Equal(grid.PointKey, Slot(id).PointType);
            Assert.Equal(grid.PointLabel, NpcShopLogic.PointDisplayName(Slot(id).PointType));
        }
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(Slot(586), env.Hero, env.Inv, env.Prog, db, 1, out _));
        Assert.Equal(0, env.Prog.GetPoint(grid.PointKey));
        Assert.Equal(400, env.Prog.GetPoint("hiep_nghia"));
        Assert.Equal(7, env.Inv.CountOf("map_item_242"));
    }

    private static NpcShopSlotDef Slot(int id) => Db.Value.NpcCatalog.GetShopSlot(id)!;

    private static RepeatableQuestEnv Env(CombatEntity? hero = null, ProgressionState? p = null, Inventory? inv = null) => new()
    {
        Hero = hero ?? new CombatEntity { Id = "p", Level = 50 },
        Prog = p ?? new ProgressionState(),
        Inv = inv ?? new Inventory { Silver = 0 },
        Rng = new Random(1),
        ResolveItem = id => Db.Value.Sandbox!.Links.FirstOrDefault(l => l.ItemId == id)?.RuntimeId,
    };

    private static int Count(Inventory inv, string id) => inv.Bag.Where(i => i.ItemId == id).Sum(i => i.Quantity);
    private static long Bac(Inventory inv) => inv.Gold * 1000L + inv.Silver;

    [Theory]
    [InlineData(355, 5601)] [InlineData(359, 5605)] [InlineData(360, 5701)] [InlineData(450, 5801)] [InlineData(455, 5901)]
    [InlineData(658, 5801)] [InlineData(663, 5901)] [InlineData(752, 6001)] [InlineData(754, 6003)]
    public void UpgradeSlots_AcceptOnlyTheGearCodeUsedByTheMap(int slot, int code)
    {
        var targets = Slot(slot).UpgradeTargets;
        Assert.Contains($"map_equip_{code}", targets.Keys);
        Assert.All(targets.Keys, id => Assert.Equal(code, Db.Value.GearCodeOf(id)));
        Assert.All(targets.Values, id => Assert.Equal(Slot(slot).OutputItemId, id));
    }

    [Theory]
    [InlineData(10, 10)] [InlineData(11, 10)] [InlineData(12, 1000)] [InlineData(13, 50)] [InlineData(14, 100)] [InlineData(391, 10)]
    public void Packs_GiveTheWholeStack(int slot, int quantity) => Assert.Equal(quantity, Slot(slot).OutputQuantity);

    [Fact]
    public void SpecialGear_UsesJassGoldAndTuQuangPoints()
    {
        for (int id = 326; id <= 330; id++) Assert.Equal(120, Slot(id).PriceGold);
        Assert.Equal((9, 900), (Slot(16).PriceGold, Slot(16).PriceSilver));
        foreach (var (id, cost) in new[] { (336, 10000), (345, 10000), (346, 15000), (347, 15000), (348, 20000) })
            Assert.Equal(("tu_quang", cost), (Slot(id).PointType, Slot(id).PointCost));
    }

    [Fact]
    public void Mounts_NeedTheirRealConditions()
    {
        Assert.Equal(30, Slot(39).MinLevel);
        Assert.Equal("map_item_159", Assert.Single(Slot(40).ReqMaterials).ItemId);
        Assert.Equal("cs_reward_1", Slot(41).RequiredClaim);
        Assert.Equal("activity_total_1", Slot(42).RequiredClaim);
        Assert.Equal(("ngan_quy", 500_000), (Slot(43).PointType, Slot(43).PointCost));
        Assert.Equal(("lenh_bai_bang", 150), (Slot(44).PointType, Slot(44).PointCost));
    }

    [Fact]
    public void MountByRing_SpendsTheStoredRing()
    {
        var hero = new CombatEntity { Id = "p", Level = 50, ChuyenSinh = 12 };
        var p = new ProgressionState { ChuyenSinh = 12 };
        var inv = new Inventory { Gold = 10_000 };
        Assert.False(NpcShopLogic.TryPurchaseOrCraft(Slot(40), hero, inv, p, Db.Value, 1, out _));
        p.CraftResources["bat-quai:map_item_159"] = 1;
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(Slot(40), hero, inv, p, Db.Value, 1, out string message), message);
        Assert.Equal(0, p.CraftResources["bat-quai:map_item_159"]);
    }

    [Theory]
    [InlineData(634, "da_quy", 60, 1, 5)] [InlineData(637, "da_quy", 60, 4, 5)]
    [InlineData(678, "su_kien", 100, 1, 4)] [InlineData(766, "ngu_sac", 9, 4, 6)]
    public void GemSlots_PutOneGemInStock(int slot, string point, int cost, int type, int grade)
    {
        Assert.Equal((point, cost), (Slot(slot).PointType, Slot(slot).PointCost));
        var p = new ProgressionState();
        p.AddPoint(point, cost);
        var hero = new CombatEntity { Id = "p" };
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(Slot(slot), hero, new Inventory(), p, Db.Value, 1, out string message), message);
        Assert.Equal((1, 0), (GemRules.Stock(p, type, grade), p.GetPoint(point)));
        p.AddPoint(point, cost);
        p.GemStock[GemRules.StockKey(type, grade)] = EventNpcRules.GemStockCap;
        Assert.False(NpcShopLogic.TryPurchaseOrCraft(Slot(slot), hero, new Inventory(), p, Db.Value, 1, out _));
        Assert.Equal(cost, p.GetPoint(point));
    }

    [Fact]
    public void NguSacSlots_GiveLinhPhachAndFiftyStones()
    {
        var p = new ProgressionState { NguSacChiTinh = 6 };
        var inv = new Inventory();
        var hero = new CombatEntity { Id = "p" };
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(Slot(767), hero, inv, p, Db.Value, 1, out string a), a);
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(Slot(768), hero, inv, p, Db.Value, 1, out string b), b);
        Assert.Equal((1, 50, 0), (Count(inv, "mat_linh_phach"), Count(inv, EquipmentEnhanceLogic.StoneTinhThachId), p.NguSacChiTinh));
    }

    [Theory]
    [InlineData(76, 153)] [InlineData(77, 154)] [InlineData(78, 155)] [InlineData(79, 156)]
    [InlineData(80, 157)] [InlineData(81, 158)] [InlineData(107, 159)] [InlineData(82, 160)]
    public void RingExchange_SpendsOneRingAndPaysOnce(int slot, int ring)
    {
        var env = Env();
        string key = "bat-quai:" + env.ResolveItem(ring);
        Assert.False(NpcServiceExchange.ExchangeRing(env, slot).Ok);
        env.Prog.CraftResources[key] = 1;
        long exp = env.Hero.Exp; int level = env.Hero.Level;
        Assert.True(NpcServiceExchange.ExchangeRing(env, slot).Ok);
        if (slot != 80) Assert.Equal(0, env.Prog.CraftResources[key]);
        switch (slot)
        {
            case 76: Assert.Equal(5000, Bac(env.Inv)); break;
            case 77: Assert.Equal(12000, env.Prog.ChanKhi); break;
            case 78: Assert.Equal(3, Count(env.Inv, EquipmentEnhanceLogic.StoneThienThachId)); break;
            case 79: Assert.True(env.Hero.Exp > exp || env.Hero.Level > level); break;
            case 80: Assert.Equal(1, env.Prog.CraftResources.Values.Sum()); break;
            case 81: Assert.Equal(1, Enumerable.Range(162, 3).Sum(i => Count(env.Inv, env.ResolveItem(i)!))); break;
            case 107: Assert.Equal(1, Count(env.Inv, env.ResolveItem(194)!)); break;
            case 82: Assert.Equal(4000, env.Prog.CongTrang); break;
        }
    }

    [Fact]
    public void NewcomerGifts_FollowTheirOrderAndPayOnce()
    {
        var env = Env(new CombatEntity { Id = "p", Level = 49 });
        Assert.False(NpcServiceExchange.ClaimGift(env, 67, false, 0).Ok);
        env.Hero.Level = 50;
        Assert.True(NpcServiceExchange.ClaimGift(env, 67, false, 0).Ok);
        Assert.Equal((120_000, 1, 400), (Bac(env.Inv), Count(env.Inv, env.ResolveItem(136)!), env.Prog.HiepNghia));
        Assert.False(NpcServiceExchange.ClaimGift(env, 67, false, 0).Ok);
        env.Prog.ChuyenSinh = 5;
        env.Prog.TotalHoatBat = 10_000;
        Assert.False(NpcServiceExchange.ClaimGift(env, 69, false, 0).Ok);
        Assert.True(NpcServiceExchange.ClaimGift(env, 68, false, 0).Ok);
        Assert.False(NpcServiceExchange.ClaimGift(env, 69, false, 0).Ok);
        env.Prog.TotalHoatBat = 20_000;
        Assert.True(NpcServiceExchange.ClaimGift(env, 69, false, 0).Ok);
        Assert.Equal((3_720_000, 2_400_000, 160_000), (Bac(env.Inv), env.Prog.ChanKhi, env.Prog.GetPoint("ngan_quy")));
    }

    [Fact]
    public void MilestoneGifts_CheckQuestsAndPower()
    {
        var env = Env();
        env.Prog.Repeatable.SuMonPoints = 99;
        Assert.False(NpcServiceExchange.ClaimGift(env, 565, false, 0).Ok);
        env.Prog.Repeatable.SuMonPoints = 100;
        Assert.True(NpcServiceExchange.ClaimGift(env, 565, false, 0).Ok);
        Assert.Equal(10, Count(env.Inv, env.ResolveItem(193)!));
        Assert.False(NpcServiceExchange.ClaimGift(env, 761, false, 0).Ok);
        Assert.True(NpcServiceExchange.ClaimGift(env, 761, true, 0).Ok);
        Assert.False(NpcServiceExchange.ClaimGift(env, 762, false, 76_700).Ok);
        Assert.True(NpcServiceExchange.ClaimGift(env, 762, false, 76_701).Ok);
        Assert.Equal((2, 2), (Count(env.Inv, env.ResolveItem(493)!), Count(env.Inv, env.ResolveItem(494)!)));
    }

    [Fact]
    public void AllQuestsDone_NeedsEveryChainAtItsLastStep()
    {
        var p = new ProgressionState();
        Assert.False(NpcServiceExchange.AllQuestsDone(p, Db.Value.Story));
        Assert.False(NpcServiceExchange.AllQuestsDone(p, null));
    }

    [Fact]
    public void KyThuat_CostsGoldAndIsLimitedByRebirth()
    {
        var env = Env(inv: new Inventory { Gold = 1500, Silver = 0 });
        Assert.False(NpcServiceExchange.LearnKyThuat(env, mounted: true).Ok);
        Assert.True(NpcServiceExchange.LearnKyThuat(env, false).Ok);
        Assert.False(NpcServiceExchange.LearnKyThuat(env, false).Ok);
        env.Prog.ChuyenSinh = 1;
        Assert.True(NpcServiceExchange.LearnKyThuat(env, false).Ok);
        Assert.Equal((500_000, 100, 60), (Bac(env.Inv), NpcServiceExchange.KyThuatSpeed(env.Prog, false), NpcServiceExchange.KyThuatSpeed(env.Prog, true)));
    }

    [Theory]
    [InlineData(0, 640)] [InlineData(2, 700)] [InlineData(12, 840)]
    public void KyThuat_RaisesTheDuongMonMountCap(int learned, double cap)
    {
        var stats = new CombatStats { IsMounted = true, IsDuongMonMountedWithoutKyThuat = true, KyThuat = learned, TocChay = 2000 };
        Assert.Equal(cap, stats.EffectiveMoveSpeed);
    }

    [Fact]
    public void Scouts_ChargeByRebirthAndLandInTheListedAreas()
    {
        Assert.Equal(1000, NpcServiceExchange.ScoutCost(new ProgressionState()));
        Assert.Equal(2500, NpcServiceExchange.ScoutCost(new ProgressionState { ChuyenSinh = 3 }));
        var first = NpcServiceExchange.ScoutDestination(566)!;
        Assert.Equal("Giang Tân Thôn", first.Name);
        Assert.Null(NpcServiceExchange.ScoutDestination(565));
        Assert.Equal("Chân Núi Thiếu Lâm", NpcServiceExchange.ScoutDestination(575)!.Name);
    }

    [Fact]
    public void Scouts_LandOnWalkableGround()
    {
        if (!System.IO.File.Exists(System.IO.Path.Combine(TestPaths.RawDir, "pathing-baked.bin"))) return;
        var map = PathingMap.LoadFromRaw(TestPaths.RawDir)!;
        for (int slot = 566; slot <= 575; slot++)
        {
            var (x, z) = NpcServiceExchange.ScoutDestination(slot)!.Points.Single();
            Assert.True(map.IsWalkable(x, z), $"{slot}: {x}, {z}");
        }
    }
}
