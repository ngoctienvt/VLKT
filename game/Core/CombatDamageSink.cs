using System;

namespace VLKT.Core;

/// <summary>
/// Cổng sát thương duy nhất phía host: trừ máu, ghi người gây, phát sự kiện chết.
/// Mọi nguồn (đòn tức thì, đợt trễ, bẫy, triệu hồi, độc tick) đều đi qua đây.
/// </summary>
public sealed class CombatDamageSink
{
    /// <summary>killer có thể null (nguồn không xác định); skillId có thể rỗng cho độc/đòn thường.</summary>
    public event Action<CombatEntity?, CombatEntity, string>? OnKilled;
    public event Action<CombatEntity?, CombatEntity, double, string>? OnDamaged;

    /// <summary>Tra entity theo id (độc tick chỉ lưu id nguồn).</summary>
    public Func<string, CombatEntity?>? ResolveEntity { get; set; }

    /// <summary>Số ngẫu nhiên [0,1) của thế giới chiến đấu, dùng cho các lần lăn trong nhịp buff.</summary>
    public Func<double>? Roll { get; set; }

    /// <summary>Nhịp buff cần tới thế giới (thú cưng, hào quang quanh người mang).</summary>
    public Action<CombatEntity, BuffInstance>? OnBuffTick { get; set; }

    /// <summary>Trừ máu; trả về true nếu nạn nhân chết ở lần này. Chủ triệu hồi được tính là người gây.</summary>
    public bool Apply(CombatEntity? source, CombatEntity victim, double amount, string skillId)
    {
        if (!victim.IsAlive || amount <= 0) return false;
        var credited = ResolveCredit(source);
        if (credited is { OneHitKill: true } && !victim.IsPlayer && !victim.IsStaticDummy)
            amount = Math.Max(amount, victim.CurrentHp);
        victim.CurrentHp = Math.Max(0, victim.CurrentHp - amount);
        OnDamaged?.Invoke(credited, victim, amount, skillId);
        if (victim.IsAlive) return false;
        OnKilled?.Invoke(credited, victim, skillId);
        return true;
    }

    public bool ApplyDotTick(string sourceId, CombatEntity victim, double amount, string buffId)
        => Apply(string.IsNullOrEmpty(sourceId) ? null : ResolveEntity?.Invoke(sourceId), victim, amount, buffId);

    private CombatEntity? ResolveCredit(CombatEntity? source)
    {
        if (source is { IsSummon: true } && !string.IsNullOrEmpty(source.OwnerId))
            return ResolveEntity?.Invoke(source.OwnerId) ?? source;
        return source;
    }
}
