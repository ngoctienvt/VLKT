using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>
/// Bảng đo sát thương lên boss phụ bản. Host đo từ đòn đầu tiên lên mỗi boss, ngừng khi boss chết hoặc trận dừng,
/// giữ kết quả tới khi boss kế tiếp nhận đòn đầu tiên, và gửi cho mọi người trong ải.
/// </summary>
public partial class CoopNetworkManager
{
    private const string DungeonBossPrefix = "dg_boss_";
    private const double BossMeterSendInterval = 1.0;

    private readonly Dictionary<CombatEntity, BossDamageMeter> _bossMeters = new();
    /// <summary>Phiên bản số liệu đã gửi cho từng người, để người vào ải muộn vẫn nhận được kết quả đã chốt.</summary>
    private readonly Dictionary<long, int> _bossMeterSent = new();
    private int _bossMeterVersion, _bossMeterSerial;
    private double _bossMeterAccum;

    /// <summary>Bảng của các boss đang đánh hoặc vừa đánh xong (host tự dựng, client nhận mỗi giây).</summary>
    public IReadOnlyList<BossMeterDto> BossMeters { get; private set; } = Array.Empty<BossMeterDto>();
    public event Action? OnBossMetersChanged;

    /// <summary>Sát thương cả lượt phụ bản, cho bảng tổng kết.</summary>
    private DungeonDamageMeter _dungeonDamage = new();

    private void RecordDungeonDamage(DamageReport report)
    {
        if (!report.Victim.Id.StartsWith("dg_") || report.Victim.Id.StartsWith("dg_chest_")) return;
        if (report.Credited is { } hero && Sessions.Values.FirstOrDefault(s => s.Entity == hero) is { } who)
            _dungeonDamage.Record(who.PlayerId, who.Entity.Name, report.HpLost, report.Tag, Combat!.Time);
    }

    /// <summary>Tổng kết cả lượt của từng người trong đội, kể cả người chưa gây sát thương.</summary>
    private string PackDungeonDamage()
    {
        foreach (var s in Sessions.Values.Where(IsDungeonMember)) _dungeonDamage.Join(s.PlayerId, s.Entity.Name);
        return BossMeterDto.Serialize(new[] { _dungeonDamage.Snapshot() });
    }

    private void OnDamageReported(DamageReport report)
    {
        var boss = report.Victim;
        if (ActiveDungeon == null) return;
        RecordDungeonDamage(report);
        if (!boss.Id.StartsWith(DungeonBossPrefix)) return;
        double now = Combat!.Time;
        if (!_bossMeters.TryGetValue(boss, out var meter))
        {
            foreach (var old in _bossMeters.Where(m => m.Value.Ended).Select(m => m.Key).ToList()) _bossMeters.Remove(old);
            _bossMeters[boss] = meter = new BossDamageMeter(++_bossMeterSerial, boss.Name, now);
        }
        var who = report.Credited is { } hero ? Sessions.Values.FirstOrDefault(s => s.Entity == hero) : null;
        meter.Record(who?.PlayerId ?? "", who?.Entity.Name ?? "", report.HpLost, report.Tag);
    }

    private void EndBossMeter(CombatEntity mob)
    {
        if (Combat == null || !_bossMeters.TryGetValue(mob, out var meter) || meter.Ended) return;
        JoinBossMeterMembers(meter);
        meter.End(Combat.Time, killed: true);
        SendBossMeters();
    }

    private void TickBossMeters(double delta)
    {
        if (!IsHost || (_bossMeterAccum += delta) < BossMeterSendInterval) return;
        _bossMeterAccum = 0;
        if (ActiveDungeon == null) return;
        EndLostBossMeters();
        if (_bossMeters.Values.Any(m => !m.Ended)) SendBossMeters();
        else DeliverBossMeters();
    }

    /// <summary>Boss không còn trên bản đồ (hết giờ, dọn ải, thua) thì ngừng đo mà không tính là hạ được.</summary>
    private void EndLostBossMeters()
    {
        foreach (var (boss, meter) in _bossMeters)
            if (!meter.Ended && !(boss.IsAlive && Mobs.TryGetValue(boss.Id, out var m) && m.entity == boss))
                meter.End(Combat!.Time, killed: !boss.IsAlive);
    }

    /// <summary>Phụ bản dừng: chốt các bảng đang chạy và gửi ngay, trước khi mọi người bị đưa ra ngoài.</summary>
    private void SettleBossMeters()
    {
        if (!_bossMeters.Values.Any(m => !m.Ended)) return;
        EndLostBossMeters();
        SendBossMeters();
    }

    private void ClearBossMeters()
    {
        _bossMeters.Clear();
        SendBossMeters();
    }

    private void JoinBossMeterMembers(BossDamageMeter meter)
    {
        foreach (var s in BossMeterMembers()) meter.Join(s.PlayerId, s.Entity.Name);
    }

    private IEnumerable<PlayerSession> BossMeterMembers() => Sessions.Values.Where(s => s.ZoneId == ActiveDungeonZoneId);

    private void SendBossMeters()
    {
        foreach (var (boss, meter) in _bossMeters)
        {
            if (meter.Ended) continue;
            JoinBossMeterMembers(meter);
            meter.BossElement = boss.GetEffectiveStats().Element;
        }
        _bossMeterVersion++;
        BossMeters = _bossMeters.Values.OrderBy(m => m.Serial).Select(m => m.Snapshot(Combat?.Time ?? 0)).ToList();
        OnBossMetersChanged?.Invoke();
        DeliverBossMeters();
    }

    private void DeliverBossMeters()
    {
        if (Multiplayer.MultiplayerPeer == null) return;
        string? json = null;
        foreach (var s in BossMeterMembers())
        {
            if (s.PeerId == 1 || _bossMeterSent.GetValueOrDefault(s.PeerId) == _bossMeterVersion) continue;
            _bossMeterSent[s.PeerId] = _bossMeterVersion;
            RpcId(s.PeerId, MethodName.RpcBossMeters, json ??= BossMeterDto.Serialize(BossMeters));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RpcBossMeters(string json)
    {
        if (IsHost) return;
        try
        {
            BossMeters = BossMeterDto.Deserialize(json);
            OnBossMetersChanged?.Invoke();
        }
        catch (System.Text.Json.JsonException ex)
        {
            GD.PushWarning($"[BossMeter] Bỏ qua bảng sát thương lỗi: {ex.Message}");
        }
    }
}
