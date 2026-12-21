using System;

namespace VLKT.Core;

public sealed record DamageResult(double FinalDamage, bool IsCrit, bool IsDodged, double ElementMultiplier);

public static class DamageCalculator
{
    /// <param name="amDamage">GN của bên đánh (zqi L105652…): đánh Âm hệ lấy max(GN, sàn).</param>
    public static double GetElementMultiplier(ElementType atk, ElementType def, double amDamage = 0)
    {
        if (atk == ElementType.QuangHe) return 1.0;

        bool atkIsFive = atk is ElementType.Kim or ElementType.Moc or ElementType.Thuy or ElementType.Hoa or ElementType.Tho;
        bool defIsFive = def is ElementType.Kim or ElementType.Moc or ElementType.Thuy or ElementType.Hoa or ElementType.Tho;

        if (def == ElementType.AmHe)
        {
            if (atk == ElementType.VoHe) return Math.Max(amDamage, 0.10); // -90%
            if (atkIsFive) return Math.Max(amDamage, 0.50);               // -50%
            return 1.0;
        }
        if (def == ElementType.VoHe && atkIsFive) return 1.15; // +15%
        if (atk == ElementType.VoHe && defIsFive) return 0.80; // zqi L105755: Vô hệ đánh Ngũ Hành = 0.80

        if (atkIsFive && defIsFive)
        {
            // Kim > Moc > Tho > Thuy > Hoa > Kim
            bool counters = (atk == ElementType.Kim && def == ElementType.Moc)
                         || (atk == ElementType.Moc && def == ElementType.Tho)
                         || (atk == ElementType.Tho && def == ElementType.Thuy)
                         || (atk == ElementType.Thuy && def == ElementType.Hoa)
                         || (atk == ElementType.Hoa && def == ElementType.Kim);
            if (counters) return 1.25;

            bool countered = (def == ElementType.Kim && atk == ElementType.Moc)
                          || (def == ElementType.Moc && atk == ElementType.Tho)
                          || (def == ElementType.Tho && atk == ElementType.Thuy)
                          || (def == ElementType.Thuy && atk == ElementType.Hoa)
                          || (def == ElementType.Hoa && atk == ElementType.Kim);
            if (countered) return 0.75;
        }
        return 1.0;
    }

    /// <summary>
    /// Tính sát thương một đòn. Bạo và né theo JASS (zql, zqF, zqc), cùng thứ tự: bạo trước, né sau, cả hai không áp cho độc.
    /// Các roll ở thang 0..1. critBonusPct là bạo cộng thêm của kỹ năng (Dhp, thang 0–100).
    /// ignoreDodgeRoll so với wg (BoQuaNeTranhPct) của bên bị đánh; mặc định 1 = không bao giờ trúng.
    /// </summary>
    public static DamageResult Calculate(
        CombatStats attacker,
        CombatStats defender,
        DamageKind kind,
        double skillFlatDamage,
        double skillMultiplier,
        bool defenderIsWounded,
        double dodgeRoll,
        double critRoll,
        bool quang = false,
        double critBonusPct = 0,
        double ignoreDodgeRoll = 1.0,
        double blockRoll = 1.0,
        double procDamageRoll = 1.0,
        double statProcRoll = 1.0)
    {
        // zqi L105733: Độc sát (ur) đi nhánh riêng, không nhân hệ số tương khắc ngũ hành.
        double elemMul = (quang || kind == DamageKind.Poison) ? 1.0 : GetElementMultiplier(attacker.Element, defender.Element, attacker.AmDamagePct);
        double dmg = kind == DamageKind.Poison
            ? PoisonDamage(attacker, defender, skillFlatDamage)
            : DirectDamage(attacker, defender, kind, skillFlatDamage,
                skillMultiplier * StatProcMult(attacker, kind, statProcRoll));

        // zqd L105865-105866: Phá địch (cn) & Vô cụ (co) áp lên mọi sát thương, đều kẹp trần 2.0 (zqL).
        dmg *= (1.0 + Math.Clamp(attacker.PhaDichPct, 0.0, 2.0));
        dmg *= 1.0 / (1.0 + Math.Clamp(defender.VoCuPct, 0.0, 2.0));
        dmg *= elemMul;
        dmg *= 1 + attacker.DamageAmplificationPct;
        dmg *= 1.0 - Math.Clamp(defender.MienDichPct, 0.0, 0.999);
        // zqd L105876: random(0,100) < DIB thì nhân (1 − DIO).
        if (blockRoll * 100 < defender.BlockChancePct) dmg *= 1.0 - Math.Clamp(defender.BlockPct, 0.0, 1.0);
        // zqd L105879 (Xl, trang bị "Tỉ lệ 15% tăng sát thương gây ra"): random(0,100) ≤ 15 thì ×(1 + Xl).
        if (procDamageRoll * 100 <= 15 && attacker.ProcDamageBonusPct > 0) dmg *= 1.0 + attacker.ProcDamageBonusPct;
        // zqd L105919 (B00J Kim Cang Bất Hoại): chia (1 + %), áp cho anh hùng bị đánh.
        dmg /= 1.0 + Math.Max(0.0, defender.DamageTakenDivPct);
        // Hóa giải ngũ hành chỉ áp lên sát thương mang hệ (không phải Quang, không phải độc).
        if (!quang && kind != DamageKind.Poison && attacker.Element != ElementType.VoHe)
            dmg *= 1.0 - Math.Clamp(defender.HoaGiaiNguHanhPct, 0.0, 1.0);

        // Thọ thương: +30% damage taken
        if (defenderIsWounded) dmg *= 1.30;

        bool isCrit = false;
        if (kind != DamageKind.Poison)
        {
            // zql: trúng nếu random(0,100) < tỉ lệ + Dhp; zqF nhân hệ số bạo.
            double critPct = JassCombatCurves.CritChancePct(JassCombatCurves.CritDelta(attacker, defender), attacker.CritCapBonus);
            if (critRoll * 100 < critPct + critBonusPct)
            {
                isCrit = true;
                dmg *= JassCombatCurves.CritMultiplier(attacker.StBaoKichPct, defender.GiamStBaoKichPct);
            }

            // zqc: wg đọc ở bên bị đánh (đúng như map gốc); trúng wg thì đòn không thể bị né.
            bool cannotDodge = defender.IsStaticDummy || ignoreDodgeRoll * 100 < defender.BoQuaNeTranhPct;
            double dodgePct = cannotDodge ? 0
                : JassCombatCurves.DodgeChancePct(JassCombatCurves.DodgeDelta(attacker, defender), defender.DodgeCapBonus);
            if (dodgeRoll * 100 < dodgePct)
                return new DamageResult(0.0, isCrit, true, elemMul);
        }

        return new DamageResult(Math.Max(1.0, Math.Round(dmg, 2)), isCrit, false, elemMul);
    }

    private static double PoisonDamage(CombatStats attacker, CombatStats defender, double skillFlatDamage)
    {
        // zqi L105734-105735: Độc sát bỏ qua Ngoại/Nội phòng, chia theo (1 + oQ) kháng độc.
        double dmg = (skillFlatDamage + attacker.DocSat) * (1.0 + attacker.TiLeDocSatPct);
        dmg /= 1.0 + Math.Max(0.0, defender.KhangDocPct);
        // zqi L105739: ×(1 + Dsf) chịu thêm độc sát.
        dmg *= 1.0 + defender.TakeExtraPoisonPct;
        // zqi L105740: ×(1 − DsW), trần 0,99.
        return dmg * (1.0 - Math.Clamp(defender.PoisonTakenReducePct, 0.0, 0.99));
    }

    /// <summary>
    /// z8U / z8y: hệ số chiêu × công kích có GetRandomReal(0,100) ≤ 10 thì ×(1 + U7) (ngoại) hoặc ×(1 + DZ0) (nội).
    /// Chỉ chiêu gọi qua đây (statProcRoll); đánh thường của WC3 không đi z8U nên để mặc định 1.
    /// </summary>
    public static double StatProcMult(CombatStats attacker, DamageKind kind, double roll)
    {
        if (roll * 100 > 10) return 1.0;
        return 1.0 + (kind == DamageKind.Physical ? attacker.NgoaiCongProcPct : attacker.NoiCongProcPct);
    }

    private static double DirectDamage(CombatStats attacker, CombatStats defender, DamageKind kind, double flat, double mult)
    {
        bool phys = kind == DamageKind.Physical;
        double atkStat = phys ? attacker.NgoaiCong : attacker.NoiKich;
        double defStat = phys ? defender.NgoaiPhong : defender.NoiPhong;
        double incPct = phys ? attacker.TangStNgoaiPct : attacker.TangStNoiPct;
        double redOut = phys ? attacker.ReduceNgoaiDmgOutPct : attacker.ReduceNoiDmgOutPct;
        double decPct = phys ? defender.GiamStNgoaiPct : defender.GiamStNoiPct;
        double takeExtra = phys ? defender.TakeExtraNgoaiPct : defender.TakeExtraNoiPct;
        double absorbPct = Math.Clamp(phys ? defender.TrietTieuNgoaiPct : defender.TrietTieuNoiPct, 0.0, 0.40);

        // zqV L105570 (rX) & zqz L105586 (TO): chia theo (1 + redOut), không trừ thẳng.
        double raw = (flat + atkStat * mult) * (1.0 + incPct) / (1.0 + Math.Max(0.0, redOut));
        double armorMit = 100.0 / (100.0 + Math.Max(0.0, defStat));
        double dmg = raw * armorMit * Math.Max(0.1, 1.0 - decPct) * (1.0 + Math.Max(0.0, takeExtra)) * (1.0 - absorbPct);
        // GiamStPhaiChiuPct: 1 / (1 + %giamST) — does NOT apply to poison
        return dmg / (1.0 + Math.Max(0.0, defender.GiamStPhaiChiuPct));
    }
}
