namespace VLKT.Core;

/// <summary>
/// Sát thương của từng người trong cả lượt phụ bản, lên cả quái lẫn boss, cho bảng tổng kết. DPS chia cho thời gian giao chiến:
/// quãng đi đường, chờ ải và nhặt đồ không tính.
/// </summary>
public sealed class DungeonDamageMeter
{
    /// <summary>Quá chừng này giây không ai đánh trúng gì thì coi là đang nghỉ.</summary>
    public const double IdleSeconds = 5;

    private readonly BossDamageMeter _total = new(0, "", 0);
    private double _fighting;
    private double? _lastHit;

    public void Join(string playerId, string name) => _total.Join(playerId, name);

    public void Record(string playerId, string name, double hpLost, DamageTag tag, double now)
    {
        if (hpLost <= 0) return;
        if (_lastHit is { } last && now - last <= IdleSeconds) _fighting += now - last;
        _lastHit = now;
        _total.Record(playerId, name, hpLost, tag);
    }

    public BossMeterDto Snapshot() => _total.Snapshot(_fighting);
}
