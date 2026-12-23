using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Cộng dồn sát thương lên một boss phụ bản, từ đòn đầu tiên tới lúc boss chết hoặc trận dừng.</summary>
public sealed class BossDamageMeter
{
    /// <summary>Trận ngắn hơn mức này vẫn chia cho 1 giây, để đòn đầu không cho DPS vô hạn.</summary>
    public const double MinSeconds = 1.0;

    private sealed class Entry
    {
        public string Name = "";
        public readonly Dictionary<DamageTag, double> Sources = new();
    }

    private readonly Dictionary<string, Entry> _players = new();
    private readonly double _startedAt;
    private double _endedAt;

    public int Serial { get; }
    public string BossName { get; }
    public ElementType BossElement { get; set; }
    public bool Ended { get; private set; }
    public bool Killed { get; private set; }

    public BossDamageMeter(int serial, string bossName, double now)
    {
        Serial = serial;
        BossName = bossName;
        _startedAt = now;
    }

    /// <summary>Ghi tên người đang ở trong ải, kể cả khi chưa gây sát thương.</summary>
    public void Join(string playerId, string name)
    {
        if (Ended) return;
        if (!_players.TryGetValue(playerId, out var entry)) _players[playerId] = entry = new Entry();
        entry.Name = name;
    }

    /// <summary>playerId rỗng: máu mất do cơ chế phụ bản.</summary>
    public void Record(string playerId, string name, double hpLost, DamageTag tag)
    {
        if (Ended || hpLost <= 0) return;
        Join(playerId, name);
        var sources = _players[playerId].Sources;
        sources[tag] = sources.GetValueOrDefault(tag) + hpLost;
    }

    /// <summary>Ngừng đo và giữ nguyên số liệu; gọi lại không đổi gì.</summary>
    public void End(double now, bool killed)
    {
        if (Ended) return;
        Ended = true;
        Killed = killed;
        _endedAt = now;
    }

    public BossMeterDto Snapshot(double now)
    {
        var players = _players
            .Select(p => new BossMeterPlayerDto(p.Key, p.Value.Name, p.Value.Sources.Values.Sum(), p.Value.Sources
                .OrderByDescending(s => s.Value).Select(s => new BossMeterSourceDto(s.Key, s.Value)).ToList()))
            .OrderByDescending(p => p.Damage).ThenBy(p => p.PlayerId, StringComparer.Ordinal).ToList();
        double seconds = Math.Max(MinSeconds, (Ended ? _endedAt : now) - _startedAt);
        return new BossMeterDto(Serial, BossName, BossElement, seconds, Ended, Killed, players.Sum(p => p.Damage), players);
    }
}
