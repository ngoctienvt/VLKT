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
                    && Content.DropTables.TryGetValue(m.entity.DropTableId, out var t) && t.Entries.Any(e => e.Guaranteed || e.BaseChance > 0))
                .Select(m => m.entity).First();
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
                Expect("boss HP x1.6", boss.PartySize == 2 && Math.Abs(boss.GetEffectiveStats().MaxHp / soloHp - 1.6) < 1e-6);
                for (int i = 0; i < 200 && !GroundLoots.Values.Any(l => l.OwnerPeerId != 0); i++) HandleMobKilled(players[0], boss);
                boss.CurrentHp = 0;
                ExpectSameLoot("boss", players);
                After(4, () => StartDungeon(players));
            });
        }

        void StartDungeon(System.Collections.Generic.List<PlayerSession> players)
        {
            Expect("one copy picked up by each client", players.All(p => p.Inventory.Bag.Any(i => i.ItemId == _lootSmokeItem)));
            GroundLoots.Clear();
            GD.Print("[LootSmoke] " + ActionStartDungeon(players[0].PeerId, "tang_kiem", DungeonDifficulty.Normal));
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
                ExpectSameLoot("dungeon", players);
                if (_lootSmokeFailed) return;
                GD.Print("[LootSmoke] HOST PASS");
                After(1, () => GetTree().Quit(0));
            });
        }
    }

    private string _lootSmokeItem = "";
    private bool _lootSmokeFailed;

    private void ExpectSameLoot(string label, System.Collections.Generic.List<PlayerSession> players)
    {
        var piles = players.Select(p => string.Join(",", GroundLoots.Values.Where(l => l.OwnerPeerId == p.PeerId)
            .Select(l => $"{l.ItemId}x{l.Quantity}").Order())).ToList();
        GD.Print($"[LootSmoke] {label} loot: {piles[0]}");
        Expect($"{label} loot is identical per player", piles[0].Length > 0 && piles.Distinct().Count() == 1);
        _lootSmokeItem = GroundLoots.Values.First(l => l.OwnerPeerId != 0).ItemId;
    }

    private void RunLootSmokeClient()
    {
        string probe = "loot_probe_" + Guid.NewGuid().ToString("N")[..6];
        bool requested = false;
        string picked = "";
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
                GD.Print($"[LootSmoke] CLIENT PASS picked {picked}");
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
