using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class EventNpcRulesTests
{
    /// <summary>Next(a,b) trả lần lượt các số đã xếp (mặc định a); NextDouble trả các số đã xếp (mặc định 0.99).</summary>
    private sealed class ScriptRng : Random
    {
        public readonly Queue<int> Ints = new();
        public readonly Queue<double> Doubles = new();
        public override int Next(int minValue, int maxValue) => Ints.Count > 0 ? Ints.Dequeue() : minValue;
        public override double NextDouble() => Doubles.Count > 0 ? Doubles.Dequeue() : 0.99;
    }

    private static RepeatableQuestEnv Env(ScriptRng rng, int cs = 0, Inventory? inv = null)
    {
        var hero = new CombatEntity { Id = "h", Name = "Hiệp Khách", IsPlayer = true, Level = 100, ChuyenSinh = cs };
        return new RepeatableQuestEnv
        {
            Prog = new ProgressionState(),
            Inv = inv ?? new Inventory { Silver = 0, Gold = 0 },
            Hero = hero,
            Rng = rng,
            ResolveItem = i => $"it{i}",
            UnitName = id => id,
        };
    }

    private static int Count(Inventory inv, string id) => inv.Bag.Where(i => i.ItemId == id).Sum(i => i.Quantity);
    private static long Bac(Inventory inv) => inv.Gold * 1000 + inv.Silver;

    [Fact]
    public void DieuGiay_GivesBaseRewardAndRollsTable_CapsTenPerMatch()
    {
        var rng = new ScriptRng();
        var env = Env(rng);
        rng.Ints.Enqueue(13); rng.Ints.Enqueue(2);   // mZ = 13 → Tinh Thạch rand(1,3) = 2
        var r = EventItemRules.Use(env, EventItemRules.DieuGiay)!;
        Assert.True(r.Ok);
        Assert.Equal(32_000, Bac(env.Inv));
        Assert.Equal(16, env.Prog.EventPoints);
        Assert.Equal(1, env.State.DieuGiayTotal);
        Assert.Equal(2, Count(env.Inv, EquipmentEnhanceLogic.StoneTinhThachId));
        for (int i = 0; i < 9; i++) Assert.True(EventItemRules.Use(env, EventItemRules.DieuGiay)!.Ok);
        Assert.False(EventItemRules.Use(env, EventItemRules.DieuGiay)!.Ok);
        Assert.Equal(10, env.State.DieuGiayTotal);
    }

    [Fact]
    public void KyYeu_And_LuuBut_ShareThirtyPerMatch()
    {
        var rng = new ScriptRng();
        var env = Env(rng);
        rng.Ints.Enqueue(9);                      // Kỷ Yếu mZ 9 → ngân phiếu 5000 lượng
        Assert.True(EventItemRules.Use(env, EventItemRules.KyYeu)!.Ok);
        Assert.Equal(40_000, Bac(env.Inv));
        Assert.Equal(12, env.Prog.EventPoints);
        Assert.Equal(5000, env.Prog.GuildFund);
        rng.Ints.Enqueue(35);                     // Lưu Bút mZ 35 → Túi Đá Quý cấp 3
        Assert.True(EventItemRules.Use(env, EventItemRules.LuuBut)!.Ok);
        Assert.Equal(160_000, Bac(env.Inv));
        Assert.Equal(1, Count(env.Inv, "it403"));
        env.State.KyYeuLuuButUsed = 30;
        Assert.False(EventItemRules.Use(env, EventItemRules.KyYeu)!.Ok);
        Assert.Equal(1, env.State.KyYeuTotal);
        Assert.Equal(1, env.State.LuuButTotal);
    }

    [Fact]
    public void DuaHau_ChanKhiScalesWithChuyenSinh()
    {
        var rng = new ScriptRng();
        var env = Env(rng, cs: 4);
        rng.Ints.Enqueue(50); rng.Ints.Enqueue(6);
        Assert.True(EventItemRules.Use(env, EventItemRules.DuaHau)!.Ok);
        Assert.Equal(3000 * 5 * 4, env.Prog.ChanKhi);
        Assert.Equal(4, env.Prog.EventPoints);
    }

    [Fact]
    public void ClaimDieuGiay_NeedsHundredAndOnlyOnce()
    {
        var env = Env(new ScriptRng());
        env.State.DieuGiayTotal = 99;
        Assert.False(EventItemRules.ClaimDieuGiay(env).Ok);
        env.State.DieuGiayTotal = 100;
        Assert.True(EventItemRules.ClaimDieuGiay(env).Ok);
        Assert.Equal(800_000, Bac(env.Inv));
        Assert.Equal(40, Count(env.Inv, EquipmentEnhanceLogic.StoneTinhThachId));
        Assert.Equal(50, env.State.MountShards);
        Assert.Equal(100_000, env.Prog.GuildFund);
        Assert.Equal(160, env.Prog.EventPoints);
        Assert.False(EventItemRules.ClaimDieuGiay(env).Ok);
    }

    [Fact]
    public void ClaimLuuBut_GivesJassRewards()
    {
        var env = Env(new ScriptRng());
        env.State.LuuButTotal = 100;
        Assert.True(EventItemRules.ClaimKyYeuLuuBut(env, 2).Ok);
        Assert.Equal(2_000_000, Bac(env.Inv));
        Assert.Equal(1_600_000, env.Prog.ChanKhi);
        Assert.Equal(600_000, env.Prog.TuQuangPoints);
        Assert.Equal(200_000, env.Prog.TichLuy);
        Assert.Equal(50, Count(env.Inv, EquipmentEnhanceLogic.StoneTinhThachId));
        Assert.Equal(2, Count(env.Inv, "it362"));
        Assert.Equal(20, Count(env.Inv, "it361"));
        Assert.Equal(800, env.Prog.EventPoints);
    }

    [Fact]
    public void CraftKyYeu_CostsFiveGoldAndTwoItems()
    {
        var env = Env(new ScriptRng(), inv: new Inventory { Gold = 5, Silver = 0 });
        Assert.False(EventItemRules.Craft(env, 1).Ok);
        env.Inv.AddItem("it453", 1, true);
        env.Inv.AddItem("it451", 1, true);
        Assert.True(EventItemRules.Craft(env, 1).Ok);
        Assert.Equal(0, Bac(env.Inv));
        Assert.Equal(1, Count(env.Inv, "it456"));
        Assert.Equal(0, Count(env.Inv, "it453"));
    }

    [Fact]
    public void HeroMedalBag_GradeOddsAndStockCap()
    {
        var rng = new ScriptRng();
        var env = Env(rng);
        env.Prog.HeroMedals = 6;
        rng.Ints.Enqueue(96); rng.Ints.Enqueue(3);   // roll 96 → cấp 3; loại 3
        Assert.True(EventNpcRules.HeroMedalGemBag(env, 1).Ok);
        Assert.Equal(1, env.Prog.GemStock[(3 - 1) * 8 + 3]);
        rng.Ints.Enqueue(81); rng.Ints.Enqueue(1);   // 5 huân chương, roll 81 → cấp 3
        Assert.True(EventNpcRules.HeroMedalGemBag(env, 2).Ok);
        Assert.Equal(1, env.Prog.GemStock[3]);
        Assert.Equal(0, env.Prog.HeroMedals);
        Assert.Equal(6, env.State.GemAccum);
        Assert.False(EventNpcRules.HeroMedalGemBag(env, 1).Ok);
        env.Prog.GemStock[1] = 80;
        Assert.Equal(0, EventNpcRules.AddGem(env.Prog, 1, 1, 1));
    }

    [Fact]
    public void ExchangeCoins_HundredForOne()
    {
        var env = Env(new ScriptRng());
        env.Inv.AddItem("it316", 150, true);
        Assert.True(EventNpcRules.Exchange(env, 316, 100, 458, 1).Ok);
        Assert.Equal(50, Count(env.Inv, "it316"));
        Assert.Equal(1, Count(env.Inv, "it458"));
        Assert.False(EventNpcRules.Exchange(env, 316, 100, 458, 1).Ok);
    }

    [Fact]
    public void UpgradeGear_LongDang_KeepsEnhanceAndChargesCosts()
    {
        var env = Env(new ScriptRng(), inv: new Inventory { Gold = 900, Silver = 0 });
        env.Prog.TuQuangPoints = 100_000;
        env.Inv.AddItem(EquipmentEnhanceLogic.StoneTinhThachId, 35, true);
        foreach (int m in new[] { 169, 307, 308 }) env.Inv.AddItem($"it{m}", 1, true);
        Assert.False(EventNpcRules.UpgradeGear(env, EventNpcRules.LongDang, _ => true).Ok); // chưa có trang bị
        env.Inv.Bag.Add(new ItemInstance { ItemId = "map_equip_6307", EnhanceLevel = 9, SocketedGems = { "g" } });
        var r = EventNpcRules.UpgradeGear(env, EventNpcRules.LongDang, _ => true);
        Assert.True(r.Ok, r.Message);
        var gear = env.Inv.Bag.Single(i => i.ItemId.StartsWith("map_equip_"));
        Assert.Equal("map_equip_7107", gear.ItemId);
        Assert.Equal(9, gear.EnhanceLevel);
        Assert.Single(gear.SocketedGems);
        Assert.Equal(100_000, Bac(env.Inv));
        Assert.Equal(0, env.Prog.TuQuangPoints);
        Assert.Equal(0, Count(env.Inv, EquipmentEnhanceLogic.StoneTinhThachId));
        Assert.Equal(0, Count(env.Inv, "it307"));
    }

    [Theory]
    [InlineData(1, 6101)]
    [InlineData(14, 6114)]
    [InlineData(15, 6107)]
    [InlineData(16, 6115)]
    [InlineData(19, 6118)]
    public void TuyetTheWeapon_ByBranch(int b2, int weapon) => Assert.Equal(weapon, EventNpcRules.TuyetTheWeaponOf(b2));

    [Fact]
    public void TuyetTheCharm_RefundsAndForcesOwnWeaponOnce()
    {
        var env = Env(new ScriptRng(), inv: new Inventory { Gold = 1650, Silver = 0 });
        Assert.True(EventNpcRules.ToggleTuyetThe(env).Ok);
        Assert.Equal(0, Bac(env.Inv));
        Assert.Equal(6105, EventNpcRules.RollTuyetThe(env.State, 5, new ScriptRng()));
        Assert.False(env.State.TuyetTheCharm);
        Assert.Equal(6101, EventNpcRules.RollTuyetThe(env.State, 5, new ScriptRng()));
        Assert.False(EventNpcRules.ToggleTuyetThe(env).Ok); // hết tiền, phù đã tắt
    }

    [Fact]
    public void ToaYeuChung_RaisesAmDamageAboveFloor()
    {
        var env = Env(new ScriptRng());
        env.Inv.AddItem("it20", 6, true);
        Assert.True(EventNpcRules.UseToaYeuChung(env).Ok);
        Assert.Equal(0, Count(env.Inv, "it20"));
        double gn = env.Hero.GetEffectiveStats().AmDamagePct;
        Assert.Equal(0.4, gn, 6);
        Assert.Equal(0.4, DamageCalculator.GetElementMultiplier(ElementType.VoHe, ElementType.AmHe, gn), 6);
        Assert.Equal(0.5, DamageCalculator.GetElementMultiplier(ElementType.Kim, ElementType.AmHe, gn), 6);
        Assert.False(EventNpcRules.UseToaYeuChung(env).Ok);
    }

    [Fact]
    public void DaTauNpcItem_MatchesHintNpcOncePerQuest()
    {
        var env = Env(new ScriptRng());
        env.State.DaTauSelector = 78; // Dạ Quang Bôi ở Gia Các Kỳ (Giang Tân Thôn)
        Assert.False(EventNpcRules.DaTauNpcItem(env, "Mạc Hữu Vi").Ok);
        Assert.True(EventNpcRules.DaTauNpcItem(env, "Gia Cát Kỳ").Ok);
        Assert.Equal(1, Count(env.Inv, $"it{DaTauRules.ItemIndex(78)}"));
        Assert.False(EventNpcRules.DaTauNpcItem(env, "Gia Cát Kỳ").Ok);
    }

    [Fact]
    public void WorldBossRoll_FollowsJassChances()
    {
        var rw = new WorldBossKillReward
        {
            Items = { new WorldBossDropRange { Min = 190, Max = 190, ChancePct = 10 }, new WorldBossDropRange { Min = 497, Max = 501, ChancePct = 100 } },
            Gear = { new WorldBossDropRange { Min = 6101, Max = 6118, ChancePct = 40, TuyetThe = true } },
            LinhUan = { new WorldBossLinhUan { Tier = 3, ChancePct = 60 } },
            Stones = { new WorldBossStoneRoll { Slot = 2, Min = 3, Max = 7 } },
        };
        var rng = new ScriptRng();
        rng.Doubles.Enqueue(0.40);   // Tuyệt Thế 40% trúng
        rng.Doubles.Enqueue(0.11);   // Kim Ngọc Diệp 10% trượt
        rng.Ints.Enqueue(190); rng.Ints.Enqueue(499);
        rng.Ints.Enqueue(2); rng.Doubles.Enqueue(0.6); // Linh Uẩn: mZ 2, 60% trúng
        rng.Ints.Enqueue(6);
        var d = WorldBossRewards.Roll(rw, rng, () => 6110);
        Assert.Equal(new[] { 6110, 499, 0xF3 + 12 + 3 }, d.Items);
        Assert.Equal(new[] { (2, 6) }, d.Stones);
    }
}
