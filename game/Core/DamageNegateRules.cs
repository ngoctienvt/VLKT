using System;

namespace VLKT.Core;

/// <summary>
/// Bước đầu của bộ xử lý sát thương nhận vào: bật phản ứng "khi nhận sát thương" (ReactiveBuff OnDamaged),
/// rồi xác suất hóa giải 100% (DamageNegateChancePct) hoặc giảm 50% (DamageHalveChancePct) từ buff đang có;
/// buff NegateEveryNthHit = n thì cứ n lần nhận sát thương hóa giải trọn lần thứ n.
/// </summary>
public static class DamageNegateRules
{
    public static double Apply(CombatEntity victim, double dealt, Random rng) => Apply(victim, dealt, rng.NextDouble);

    /// <summary>Cùng bước, với nguồn số ngẫu nhiên [0,1) (nhịp độc đi qua CombatDamageSink.Roll).</summary>
    public static double Apply(CombatEntity victim, double dealt, Func<double> roll)
    {
        if (dealt <= 0) return dealt;
        if (victim.Invulnerable) return 0;
        if (victim.IsPlayer) { ReactiveBuffRules.OnDamaged(victim); TheVanTungRules.OnDamaged(victim); }
        // Đếm trước khi lăn xác suất: map gốc tăng bộ đếm cho mọi lần nhận sát thương, đủ số thì xoá đòn và đếm lại.
        BuffInstance? nth = null;
        foreach (var b in victim.Buffs.ActiveBuffs)
            if (b.Def.NegateEveryNthHit > 0 && ++b.HitsTaken >= b.Def.NegateEveryNthHit) { b.HitsTaken = 0; nth = b; }
        if (nth != null)
        {
            victim.NoteBuffProc(nth, BuffProcKind.Negate);
            return 0;
        }
        foreach (var b in victim.Buffs.ActiveBuffs)
        {
            if (b.Def.DamageNegateChancePct > 0 && roll() * 100.0 <= b.Def.DamageNegateChancePct)
            {
                victim.NoteBuffProc(b, BuffProcKind.Negate);
                return 0;
            }
            if (b.Def.DamageHalveChancePct > 0 && roll() * 100.0 <= b.Def.DamageHalveChancePct)
            {
                dealt *= 0.5;
                victim.NoteBuffProc(b, BuffProcKind.Halve);
            }
        }
        return dealt;
    }
}
