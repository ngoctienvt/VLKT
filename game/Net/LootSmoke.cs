#if DEBUG
using System;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>
/// Thử đồ rơi riêng và độ khó co-op qua mạng thật: một tiến trình "loot-smoke server" và hai tiến trình "loot-smoke client".
/// Mỗi bước in một dòng [LootSmoke]; mã thoát 0 là đạt.
/// </summary>
public partial class CoopNetworkManager
{
    private const int LootSmokePlayers = 2;

    internal void RunLootSmoke(bool host)
    {
        SaveRootDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vlkt-loot-" + Guid.NewGuid().ToString("N"));
        GetTree().CreateTimer(host ? 30 : 28).Timeout += () => { GD.Print("[LootSmoke] TIMEOUT"); GetTree().Quit(2); };
        if (host) RunLootSmokeHost();
        else RunLootSmokeClient();
    }

    private void RunLootSmokeHost()
    {
        if (HostRoom() != Error.Ok) { GetTree().Quit(3); return; }
        GD.Print("[LootSmoke] listening");
        After(0.25, WaitForPlayers);
        void WaitForPlayers()
        {
            var players = Sessions.Values.Where(p => p.PlayerId.StartsWith("loot_probe")).ToList();
            if (players.Count < LootSmokePlayers) { After(0.25, WaitForPlayers); return; }
            var boss = Mobs.Values.Where(m => m.zoneId == "world" && m.entity.IsBoss && m.entity.IsAlive
                    && !Content.WorldBosses.KillRewards.ContainsKey(m.entity.UnitTypeId))
                .Select(m => m.entity).First();
            boss.DropTableId = Content.Sandbox!.Units["n0BH"].DropTableId; // boss phụ Tần Lăng: bảng rơi thật, có vật phẩm ngẫu nhiên
            double soloHp = boss.GetEffectiveStats().MaxHp;
            foreach (var p in players)
            {
                p.Entity.Invulnerable = true;
                p.Entity.Level = 150;
                p.Entity.ChuyenSinh = 10;
                p.ZoneId = "bien_kinh";
                p.Entity.X = boss.X + 3;
                p.Entity.Z = boss.Z;
            }
            After(0.5, () =>
            {
                Expect("boss HP x1.3", boss.PartySize == 2 && Math.Abs(boss.GetEffectiveStats().MaxHp / soloHp - 1.3) < 1e-6);
                for (int i = 0; i < 20; i++) HandleMobKilled(players[0], boss);
                ExpectDifferentLoot("world boss", players);
                // Chỉ để lại đồ của một lần hạ có món trùng (món, chỗ) giữa hai người: máy khách sẽ báo lỗi nếu thấy bản của người kia.
                bool shared = false;
                for (int i = 0; i < 500 && !shared; i++)
                {
                    GroundLoots.Clear();
                    HandleMobKilled(players[0], boss);
                    shared = GroundLoots.Values.Where(l => l.OwnerPeerId != 0).GroupBy(l => (l.ItemId, l.X, l.Z)).Any(g => g.Count() == players.Count);
                }
                Expect("one kill gives both players a copy at the same spot", shared);
                boss.CurrentHp = 0;
                foreach (var p in players) _lootSmokeItems[p.PeerId] = GroundLoots.Values.Where(l => l.OwnerPeerId == p.PeerId).Select(l => l.ItemId).ToHashSet();
                After(4, () => StartDungeon(players));
            });
        }

        void StartDungeon(System.Collections.Generic.List<PlayerSession> players)
        {
            Expect("one copy picked up by each client", players.All(p => p.Inventory.Bag.Any(i => _lootSmokeItems[p.PeerId].Contains(i.ItemId))));
            GroundLoots.Clear();
            ExpectThrownItemChangesHands(players[0], players[1]);
            GroundLoots.Clear();
            var at = players[0].Entity;
            var bossProbe = new CombatEntity { Id = "loot_probe_boss", UnitTypeId = "n0E7", IsBoss = true, X = at.X, Z = at.Z };
            for (int i = 0; i < 20; i++) ApplyWorldBossReward(players[0], bossProbe, BoPhiYenRules.Reward(5, _rng), () => BoPhiYenRules.Reward(5, _rng));
            ExpectDifferentLoot("Bo Phi Yen", players);
            GroundLoots.Clear();
            ExpectFarPlayerGetsBossLootInBag(players[0], players[1]);
            GroundLoots.Clear();
            // Quái thường vẫn tung một lần cho cả nhóm.
            var creepProbe = new CombatEntity { Id = "loot_probe_creep", UnitTypeId = "n05W", DropTableId = "drop_tk_boss_5", X = at.X, Z = at.Z };
            for (int i = 0; i < 20; i++) HandleMobKilled(players[0], creepProbe);
            ExpectSameLoot("creep", players);
            GroundLoots.Clear();
            GD.Print("[LootSmoke] " + ActionStartDungeon(players[0].PeerId, "tang_kiem"));
            After(1, () =>
            {
                var mobs = Mobs.Values.Where(m => m.entity.Id.StartsWith("dg_mob_") && m.entity.IsAlive).Select(m => m.entity).ToList();
                Expect($"dungeon mobs scaled ({mobs.Count})", mobs.Count > 0 && mobs.All(m => m.PartySize == 2));
                for (int i = 0; i < 100 && ActiveDungeon is { WaitingForNextStage: false }; i++)
                {
                    foreach (var respawn in _dgPendingRespawns.ToList())
                        SpawnSingleDungeonMob(ActiveDungeonZoneId, ActiveDungeon.CurrentStage!, respawn.unitId, respawn.cx, respawn.cz, respawn.spread, respawn.dropId, "dg_mob_");
                    _dgPendingRespawns.Clear();
                    ClearDungeonMobsForTest(players[0]);
                }
                Expect("stage cleared", ActiveDungeon is { WaitingForNextStage: true });
                ExpectOwnRolls(players);
                if (_lootSmokeFailed) return;
                GD.Print("[LootSmoke] HOST PASS");
                After(1, () => GetTree().Quit(0));
            });
        }
    }

    private readonly System.Collections.Generic.Dictionary<long, System.Collections.Generic.HashSet<string>> _lootSmokeItems = new();
    private bool _lootSmokeFailed;

    /// <summary>Boss ngoài bản đồ: người ở xa hoặc ở khu khác nhận đồ vào túi; quái thường thì không.</summary>
    private void ExpectFarPlayerGetsBossLootInBag(PlayerSession killer, PlayerSession far)
    {
        var (x, zone) = (far.Entity.X, far.ZoneId);
        int Bag() => far.Inventory.Bag.Sum(i => i.Quantity);
        int KillTen(bool boss)
        {
            GroundLoots.Clear();
            int before = Bag();
            var probe = new CombatEntity { Id = "loot_probe_far", UnitTypeId = "n05W", Name = "Boss Thử", IsBoss = boss,
                DropTableId = "drop_tk_boss_5", X = killer.Entity.X, Z = killer.Entity.Z };
            for (int i = 0; i < 10; i++) HandleMobKilled(killer, probe);
            Expect("far player has nothing on the ground, killer does", GroundLoots.Values.All(l => l.OwnerPeerId != far.PeerId)
                && GroundLoots.Values.Any(l => l.OwnerPeerId == killer.PeerId));
            return Bag() - before;
        }
        far.Entity.X = killer.Entity.X + CoopBalance.ParticipationRange + 50;
        Expect("far player gets boss loot in the bag", KillTen(true) > 0);
        Expect("far player gets nothing from a normal mob", KillTen(false) == 0);
        (far.Entity.X, far.ZoneId) = (killer.Entity.X, "loot_probe_zone");
        Expect("player in another zone gets boss loot in the bag", KillTen(true) > 0);
        (far.Entity.X, far.ZoneId) = (x, zone);
    }

    /// <summary>Người này thả, người kia nhặt: đồ cường hoá giữ nguyên, thuốc không bị tự hút lại.</summary>
    private void ExpectThrownItemChangesHands(PlayerSession giver, PlayerSession taker)
    {
        (taker.Entity.X, taker.Entity.Z) = (giver.Entity.X, giver.Entity.Z);
        string gear = Content.Items.Values.First(i => i.Slot == EquipSlot.Weapon).Id;
        string potion = Content.Items.Values.First(i => i.Slot == EquipSlot.None && AutoPickupRules.IsHpMpPotion(i)).Id;
        var sword = new ItemInstance { ItemId = gear, EnhanceLevel = 7 };
        var stack = new ItemInstance { ItemId = potion, Quantity = 5 };
        giver.Inventory.Bag.Add(sword);
        giver.Inventory.Bag.Add(stack);
        GD.Print("[LootSmoke] " + ExecuteUiAction(giver.PeerId, "drop", sword.InstanceId, "", 1).Message);
        GD.Print("[LootSmoke] " + ExecuteUiAction(giver.PeerId, "drop", stack.InstanceId, "", 3).Message);
        TickAutoPickup();
        var thrown = GroundLoots.Values.Where(l => l.Thrown != null).ToList();
        Expect("thrown items stay on the ground and both players see them", thrown.Count == 2 && stack.Quantity == 2
            && thrown.All(l => CanSeeLoot(giver, l) && CanSeeLoot(taker, l)));
        int potions = taker.Inventory.CountOf(potion);
        foreach (var l in thrown) HandlePickupLoot(taker.PeerId, l.LootId);
        Expect("teammate picks up the thrown items", taker.Inventory.CountOf(potion) == potions + 3
            && taker.Inventory.Bag.Any(i => i.ItemId == gear && i.EnhanceLevel == 7)
            && !giver.Inventory.Bag.Contains(sword) && GroundLoots.Values.All(l => l.Thrown == null));
    }

    private void ExpectSameLoot(string label, System.Collections.Generic.List<PlayerSession> players)
    {
        var piles = LootPiles(players);
        Expect($"{label} loot is identical per player", piles[0].Length > 0 && piles.Distinct().Count() == 1);
    }

    private void ExpectDifferentLoot(string label, System.Collections.Generic.List<PlayerSession> players)
    {
        var piles = LootPiles(players);
        foreach (var pile in piles) GD.Print($"[LootSmoke] {label} loot: {pile[..Math.Min(160, pile.Length)]}");
        Expect($"{label} loot is rolled per player", piles.All(p => p.Length > 0) && piles.Distinct().Count() == piles.Count);
    }

    private System.Collections.Generic.List<string> LootPiles(System.Collections.Generic.List<PlayerSession> players) =>
        players.Select(p => string.Join(",", GroundLoots.Values.Where(l => l.OwnerPeerId == p.PeerId)
            .Select(l => $"{l.ItemId}x{l.Quantity}").Order())).ToList();

    /// <summary>Trong phụ bản mỗi người có lượt tung riêng: cùng số món, nhưng món chọn từ bảng 16 vũ khí phải khác nhau.</summary>
    private void ExpectOwnRolls(System.Collections.Generic.List<PlayerSession> players)
    {
        Expect("dungeon loot for every player", players.All(p => GroundLoots.Values.Any(l => l.OwnerPeerId == p.PeerId)));
        GroundLoots.Clear();
        const int kills = 20;
        var pool = Content.DropTables["drop_tk_boss_5"].Entries.Single(e => e.PoolItemIds is { Count: > 1 }).PoolItemIds!;
        // Mã dg_chest_ để đi đúng nhánh rơi đồ mà không tính vào tiến độ ải.
        var probe = new CombatEntity { Id = "dg_chest_probe", UnitTypeId = "n05W", DropTableId = "drop_tk_boss_5", X = players[0].Entity.X, Z = players[0].Entity.Z };
        for (int i = 0; i < kills; i++) HandleMobKilled(players[0], probe);
        var rolls = players.Select(p => GroundLoots.Values.Where(l => l.OwnerPeerId == p.PeerId && pool.Contains(l.ItemId))
            .Select(l => l.ItemId).ToList()).ToList();
        foreach (var r in rolls) GD.Print($"[LootSmoke] dungeon roll: {string.Join(",", r.Take(4))}...");
        Expect("each player rolls the same number of drops", rolls.All(r => r.Count == kills));
        Expect("dungeon rolls differ per player", rolls.Select(r => string.Join(",", r.Order())).Distinct().Count() == rolls.Count);
    }

    private void RunLootSmokeClient()
    {
        string probe = "loot_probe_" + Guid.NewGuid().ToString("N")[..6];
        bool requested = false;
        string picked = "", bossReward = "";
        OnChatMessage += (sender, text) => { if (sender == ChatFeed.RewardSender && text.StartsWith("Hạ ")) bossReward = text; };
        OnStateSnapshotReceived += payload =>
        {
            var rows = payload.Split(';').Where(r => r.StartsWith("L|") && !r.EndsWith("|I06W") && !r.Contains("|gather")).Select(r => r.Split('|')).ToList();
            var mine = rows.Where(r => Content.Items.ContainsKey(r[^1])).ToList();
            if (!requested && mine.Count > 0)
            {
                requested = true;
                picked = mine[0][^1];
                // Trùng (món, chỗ) nghĩa là thấy cả bản của người khác.
                Expect("sees only own copies", mine.GroupBy(r => (r[^1], r[4], r[5])).All(g => g.Count() == 1));
                SendPickupLoot(mine[0][1]);
            }
            if (picked != "" && LocalSession?.Inventory.Bag.Any(i => i.ItemId == picked) == true)
            {
                Expect("boss reward line reached this client: " + bossReward, bossReward != "");
                if (!_lootSmokeFailed) GD.Print($"[LootSmoke] CLIENT PASS picked {picked}");
                picked = "";
            }
        };
        Multiplayer.ServerDisconnected += () => GetTree().Quit(0);
        Multiplayer.ConnectedToServer += () => SendJoinHandshake(probe, "Khach", "con_lon", Content.Sects["con_lon"].Branches[0].Id, true);
        if (JoinRoom("127.0.0.1") != Error.Ok) GetTree().Quit(3);
    }

    private void After(double seconds, Action action) => GetTree().CreateTimer(seconds).Timeout += action;

    private void Expect(string what, bool ok)
    {
        GD.Print($"[LootSmoke] {(ok ? "ok" : "FAIL")}: {what}");
        if (ok) return;
        _lootSmokeFailed = true;
        GetTree().Quit(4);
    }
}
#endif
