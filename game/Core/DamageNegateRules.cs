using System;

namespace VLKT.Core;

/// <summary>
/// Bước đầu của bộ xử lý sát thương nhận vào: bật phản ứng "khi nhận sát thương" (ReactiveBuff OnDamaged),
/// rồi xác suất hóa giải 100% (DamageNegateChancePct) hoặc giảm 50% (DamageHalveChancePct) từ buff đang có.
/// </summary>
public static class DamageNegateRules
{
    public static double Apply(CombatEntity victim, double dealt, Random rng)
    {
        if (dealt <= 0) return dealt;
        if (victim.IsPlayer) ReactiveBuffRules.OnDamaged(victim);
        foreach (var b in victim.Buffs.ActiveBuffs)
        {
            if (b.Def.DamageNegateChancePct > 0 && rng.NextDouble() * 100.0 <= b.Def.DamageNegateChancePct)
                return 0;
            if (b.Def.DamageHalveChancePct > 0 && rng.NextDouble() * 100.0 <= b.Def.DamageHalveChancePct)
                dealt *= 0.5;
        }
        return dealt;
    }
}
