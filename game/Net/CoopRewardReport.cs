using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Báo phần thưởng vào khung chat của từng người: so túi đồ, tiền, điểm trước và sau việc vừa làm (<see cref="RewardLedger"/>).</summary>
public partial class CoopNetworkManager
{
    private RewardScope? _rewardScope;

    private sealed class RewardScope(CoopNetworkManager net, string source, Dictionary<PlayerSession, RewardLedger> before, HashSet<string> oldLoots) : IDisposable
    {
        public void Dispose()
        {
            net._rewardScope = null;
            foreach (var (player, ledger) in before) net.ReportRewards(source, player, ledger, oldLoots);
        }
    }

    /// <summary>
    /// Mở một lượt theo dõi, đóng (Dispose) thì gửi một dòng tổng kết cho mỗi người nhận được gì đó.
    /// Trả null khi đang có lượt bao ngoài: phần thưởng bên trong gộp vào dòng của lượt đó.
    /// </summary>
    /// <param name="only">Chỉ theo dõi người này; bỏ trống thì cả phòng.</param>
    private IDisposable? TrackRewards(string source, PlayerSession? only = null)
    {
        if (_rewardScope != null) return null;
        var players = only != null ? new[] { only } : Sessions.Values.ToArray();
        return _rewardScope = new RewardScope(this, source, players.ToDictionary(p => p, LedgerOf), GroundLoots.Keys.ToHashSet());
    }

    private IDisposable? TrackActionRewards(long peerId, string kind, string a)
    {
        if (RewardActions.SourceOf(kind, a) is not { } source || !Sessions.TryGetValue(peerId, out var s)) return null;
        return TrackRewards(source, s);
    }

    private static RewardLedger LedgerOf(PlayerSession s) => new(s.Entity, s.Inventory, s.Progression);

    private string RewardName(string key)
    {
        if (key.StartsWith(RewardEntry.CraftPrefix, StringComparison.Ordinal) && key.Split(':') is [_, var skill, var tier] && int.TryParse(tier, out int level))
            return Content.Sandbox?.MaterialName(skill, level) ?? key;
        return Content.Items.GetValueOrDefault(key)?.Name ?? key;
    }

    private List<RewardEntry> GainsSince(RewardLedger before, PlayerSession player) => before.EntriesUntil(LedgerOf(player), RewardName);

    private static IEnumerable<RewardEntry> OnGround(IEnumerable<GroundLoot> loots) =>
        RewardEntry.Merge(loots.Select(l => new RewardEntry(l.ItemId, l.DisplayName, l.Quantity, Dropped: true)));

    private void ReportRewards(string source, PlayerSession player, RewardLedger before, HashSet<string> oldLoots)
    {
        var gains = GainsSince(before, player);
        var dropped = OnGround(GroundLoots.Values.Where(l => l.OwnerPeerId == player.PeerId && !oldLoots.Contains(l.LootId))).ToList();
        string line = RewardLedger.Describe(source, RewardLedger.Texts(gains), RewardLedger.Texts(dropped));
        if (line.Length > 0) SendRewardToPeer(player.PeerId, line);
    }

    /// <summary>Tài sản của từng người lúc vào phụ bản, để bảng kết quả liệt kê mọi thứ nhận được trong cả lượt.</summary>
    private readonly Dictionary<string, RewardLedger> _dungeonLedgers = new();

    private void BeginDungeonLedgers()
    {
        _dungeonDamage = new();
        _dungeonLedgers.Clear();
        foreach (var player in Sessions.Values) _dungeonLedgers[player.DungeonOwnerKey] = LedgerOf(player);
    }

    private string PackDungeonRewards(long peerId, IEnumerable<GroundLoot> unclaimed)
    {
        if (!Sessions.TryGetValue(peerId, out var player)) return "";
        var gains = _dungeonLedgers.TryGetValue(player.DungeonOwnerKey, out var before) ? GainsSince(before, player) : new();
        return RewardEntry.Pack(gains.Concat(OnGround(unclaimed)));
    }

    private void SendRewardToPeer(long peerId, string msg)
    {
        if (peerId == 1) OnChatMessage?.Invoke(ChatFeed.RewardSender, msg);
        else RpcId(peerId, MethodName.RpcChatBroadcast, ChatFeed.RewardSender, msg);
    }

    /// <summary>Dòng báo của một khoản thưởng lẻ. Đang có lượt theo dõi thì thôi, vì dòng tổng kết đã gồm khoản này.</summary>
    private void SayReward(long peerId, string msg)
    {
        if (_rewardScope == null) SendRewardToPeer(peerId, msg);
    }

    /// <summary>Hạ quái đáng tổng kết đủ mọi khoản; quái thường chỉ báo món đặc biệt để khung chat không bị trôi.</summary>
    private bool IsNotableKill(CombatEntity mob) =>
        mob.IsBoss || mob.IsElite || mob.Id.StartsWith("dg_chest_", StringComparison.Ordinal) || _wbMobs.Contains(mob.Id) || _itemSummons.ContainsKey(mob.Id);

    private double _activityClock;

    /// <summary>Báo khi một phụ bản hoặc khu boss trong bảng Thời Gian Hoạt Động tới giờ.</summary>
    private void AnnounceActivityOpenings(double time)
    {
        foreach (int slot in ActivityTable.OpenedBetween(_activityClock, time))
            if (ActivityTable.Announced.TryGetValue(slot, out var name))
                BroadcastChatAll(ChatFeed.EventSender, $"{name} đã tới giờ hoạt động, kéo dài {ActivityTable.Rows[slot].Active / 60} phút.");
        _activityClock = time;
    }
}
