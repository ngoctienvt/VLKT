using System;
using System.Collections.Generic;
using System.Linq;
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
        if (kind == "turnin" && Content.Quests.TryGetValue(a, out var quest)) source = $"Nhiệm vụ {quest.Title}";
        return TrackRewards(source, s);
    }

    private static RewardLedger LedgerOf(PlayerSession s) => new(s.Entity, s.Inventory, s.Progression);

    private List<string> GainsSince(RewardLedger before, PlayerSession player) =>
        before.GainsUntil(LedgerOf(player), id => Content.Items.GetValueOrDefault(id)?.Name ?? id);

    private void ReportRewards(string source, PlayerSession player, RewardLedger before, HashSet<string> oldLoots)
    {
        var gains = GainsSince(before, player);
        var dropped = RewardLedger.ItemList(GroundLoots.Values
            .Where(l => l.OwnerPeerId == player.PeerId && !oldLoots.Contains(l.LootId))
            .Select(l => (l.DisplayName, (long)l.Quantity))).ToList();
        string line = RewardLedger.Describe(source, gains, dropped);
        if (line.Length > 0) SendRewardToPeer(player.PeerId, line);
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
