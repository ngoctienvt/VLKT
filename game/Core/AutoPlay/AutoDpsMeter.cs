using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

public sealed record SkillDpsBreakdown(string SkillId, double TotalDamage, double SharePct);

/// <summary>
/// Đo sát thương mỗi giây của bản thân trong cửa sổ 10 giây và 60 giây gần nhất,
/// kèm phần đóng góp của từng kỹ năng.
/// </summary>
public sealed class AutoDpsMeter
{
    public const double ShortWindowSeconds = 10.0;
    public const double LongWindowSeconds = 60.0;

    private readonly List<(double Time, string SkillId, double Damage)> _events = new();

    public void RecordDamage(double nowSeconds, string skillId, double damage)
    {
        if (damage <= 0 || !double.IsFinite(damage)) return;
        _events.Add((nowSeconds, string.IsNullOrEmpty(skillId) ? "basic_attack" : skillId, damage));
        Prune(nowSeconds);
    }

    public double Dps(double nowSeconds, double windowSeconds = ShortWindowSeconds)
    {
        if (windowSeconds <= 0) return 0;
        Prune(nowSeconds);
        double cutoff = nowSeconds - windowSeconds;
        double sum = 0;
        for (int i = 0; i < _events.Count; i++)
            if (_events[i].Time >= cutoff - 1e-9) sum += _events[i].Damage;
        return sum / windowSeconds;
    }

    public double Dps10s(double nowSeconds) => Dps(nowSeconds, ShortWindowSeconds);
    public double Dps60s(double nowSeconds) => Dps(nowSeconds, LongWindowSeconds);

    public IReadOnlyList<SkillDpsBreakdown> Breakdown(double nowSeconds, double windowSeconds = LongWindowSeconds)
    {
        Prune(nowSeconds);
        double cutoff = nowSeconds - windowSeconds;
        var bySkill = new Dictionary<string, double>();
        double total = 0;
        for (int i = 0; i < _events.Count; i++)
        {
            var ev = _events[i];
            if (ev.Time < cutoff - 1e-9) continue;
            bySkill[ev.SkillId] = bySkill.GetValueOrDefault(ev.SkillId) + ev.Damage;
            total += ev.Damage;
        }
        if (total <= 0) return Array.Empty<SkillDpsBreakdown>();
        return bySkill
            .OrderByDescending(kv => kv.Value)
            .Select(kv => new SkillDpsBreakdown(kv.Key, kv.Value, kv.Value / total * 100.0))
            .ToList();
    }

    public void Clear() => _events.Clear();

    private void Prune(double nowSeconds)
    {
        double cutoff = nowSeconds - LongWindowSeconds - 1.0;
        int removeCount = 0;
        while (removeCount < _events.Count && _events[removeCount].Time < cutoff)
            removeCount++;
        if (removeCount > 0) _events.RemoveRange(0, removeCount);
    }
}
