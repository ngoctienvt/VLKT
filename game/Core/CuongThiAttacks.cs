using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Đòn đánh riêng của từng loại Cương Thi (zIzqa, EVENT_PLAYER_UNIT_ATTACKED): mỗi lần thú ra đòn thì tung thêm
/// sát thương tính cho chủ (VrK(cE[lk], …)). Hệ số nhân công kích gốc của thú (BlzGetUnitBaseDamage),
/// fW → ngoại công (chủ cộng Bc), WV → nội công (chủ cộng Bw); damagetype → hệ (fa Kim, fv Mộc, fM Thủy, f4 Hỏa, ft Thổ, fY Âm, fZ vô hệ).
/// </summary>
public static class CuongThiAttacks
{
    /// <summary>Một loạt đòn: Waves đợt, đợt đầu sau Delay giây, cách nhau Interval.</summary>
    public sealed class Volley
    {
        public double Scale;                 // × công kích gốc của thú
        public DamageKind Kind = DamageKind.Physical;
        public ElementType Element = ElementType.VoHe;
        public bool AtPet;                   // tâm là vị trí thú lúc ra đòn (không thì vị trí mục tiêu)
        public double RadiusWc3;             // 0 = chỉ mục tiêu
        public int Waves = 1;
        public double Delay, Interval;
        public List<double> MissileAngles = new();   // zFs/zcz: đạn bay 900wc3, r=100
        public List<BuffDefinition> Controls = new();
        public double KnockbackChancePct;
        public bool KnockbackAlongFacing;
        public double PoisonScale;           // zFU: (công kích gốc × PoisonScale + Ot) mỗi giây
        public int PoisonTicks;
        public double PoisonChancePct = 100;
        public double TargetManaLossOfMaxPct;
        public double NonBossCurHpLossPct;
        public double PetHealPctMaxHp;       // z89(thú, x × máu tối đa) mỗi kẻ trúng
        public double PetHealPctOfHit;       // z89(thú, x × sát thương danh nghĩa) mỗi kẻ trúng
        public StatKey? ArmorRatioStat;      // tsla/ybb9: × OS·.01/(OS·.01+1), OS = phòng × .5
        public double DoubleChancePct;
        public bool UsesOwnerInternal;       // Oán Hồn: z8y(chủ, …) thay cho công kích gốc
        public bool OwnerAllPotentials;      // Địa Ngục Thi Vương: (40+10L13) × (SM+TP+NC+GC) độc sát, ×1.5 với không phải boss/anh hùng
    }

    private static BuffDefinition Ctl(string id, ControlStatus c, double chance, double sec, params StatModifier[] mods) => new()
    {
        Id = "ct_" + id, Name = c switch
        {
            ControlStatus.Stun => "Choáng", ControlStatus.Seal => "Phong bế", ControlStatus.Root => "Tê liệt",
            ControlStatus.Slow => "Làm chậm", ControlStatus.Wounded => "Thọ thương", ControlStatus.Confuse => "Hỗn loạn",
            ControlStatus.Knockdown => "Đánh ngã", _ => id
        },
        IsDebuff = true, Duration = sec, Control = c, ControlRatePct = chance, Modifiers = mods.ToList()
    };

    // zzT: Tc5i (Aslo) chậm 90% tốc chạy, 75% tốc đánh.
    /// <summary>Buff khống chế theo hàm zz? của map gốc (zzT chậm có −90% tốc chạy, −75% tốc đánh).</summary>
    public static BuffDefinition ControlBuff(ControlStatus c, double chance, double sec) => c switch
    {
        ControlStatus.Slow => Slow(chance, sec),
        _ => Ctl(c.ToString().ToLowerInvariant(), c, chance, sec),
    };

    private static BuffDefinition Slow(double chance, double sec) => Ctl("slow", ControlStatus.Slow, chance, sec,
        new StatModifier("ct_slow", StatKey.TocChayPct, -0.9), new StatModifier("ct_slow", StatKey.TocDanhPct, -0.75));
    private static BuffDefinition Seal(double c, double s) => Ctl("seal", ControlStatus.Seal, c, s);
    private static BuffDefinition Root(double c, double s) => Ctl("root", ControlStatus.Root, c, s);
    private static BuffDefinition Stun(double c, double s) => Ctl("stun", ControlStatus.Stun, c, s);
    private static BuffDefinition Wound(double c, double s) => Ctl("wound", ControlStatus.Wounded, c, s);
    private static BuffDefinition Confuse(double c, double s) => Ctl("confuse", ControlStatus.Confuse, c, s);
    private static BuffDefinition Knockdown(double c, double s) => Ctl("knockdown", ControlStatus.Knockdown, c, s);

    private static Volley V(double scale, DamageKind kind, ElementType el) => new() { Scale = scale, Kind = kind, Element = el };
    private const DamageKind Ngoai = DamageKind.Physical, Noi = DamageKind.Internal;

    public static readonly Dictionary<string, Volley[]> ByUnit = new()
    {
        // zFy: chỉ mục tiêu, 4× (1+Bc).
        ["n002"] = new[] { V(4, Ngoai, ElementType.VoHe) },
        // zFh: r=100 quanh mục tiêu.
        ["n004"] = new[] { Area(V(4, Ngoai, ElementType.VoHe), 100) },
        // zFT + iUgo: r=100 quanh mục tiêu, thêm một lần sau .3s.
        ["n005"] = new[] { Area(V(4, Ngoai, ElementType.VoHe), 100), Then(Area(V(4, Ngoai, ElementType.VoHe), 100), 0.3) },
        // zF5: r=100, độc zFU(công gốc×3+Ot, 3 giây), không sát thương trực tiếp.
        ["n006"] = new[] { Poison(Area(V(0, Ngoai, ElementType.VoHe), 100), 3, 3) },
        // zFQ + hs4w9: r=150 quanh mục tiêu, 2 đợt mỗi .5s, WV Kim, zzT 15% 3s.
        ["n007"] = new[] { With(Waves(Area(V(4, Noi, ElementType.Kim), 150), 2, 0.5, 0.5), Slow(15, 3)) },
        // zFj: r=200, fW Thủy, zzj 15% 3s.
        ["n008"] = new[] { With(Area(V(4, Ngoai, ElementType.Thuy), 200), Seal(15, 3)) },
        // zFe + qv1l: r=250 quanh thú, 2 đợt mỗi .5s, zz5 15% 2s, 15% đẩy lùi 150wc3 .3s.
        ["n009"] = new[] { Knock(With(Waves(AtPet(Area(V(4, Ngoai, ElementType.VoHe), 250)), 2, 0.5, 0.5), Root(15, 2)), 15, false) },
        // zc6 + zFs: 3 đạn (0, ±15°), WV Thổ, zz5 15% 2s.
        ["n00A"] = new[] { With(Missiles(V(4, Noi, ElementType.Tho)), Root(15, 2)) },
        // zcD + bM5no: chỉ mục tiêu, 3 lần mỗi .3s, fW Kim, 5.5×.
        ["n00B"] = new[] { Waves(V(5.5, Ngoai, ElementType.Kim), 3, 0.3, 0.3) },
        // zc7 + gx8z: r=300 quanh thú, ft Thổ, zzQ 15% 2s; thêm một lần sau .5s.
        ["n00C"] = new[] { With(AtPet(Area(V(5.5, Ngoai, ElementType.Tho), 300)), Stun(15, 2)), Then(AtPet(Area(V(5.5, Ngoai, ElementType.Tho), 300)), 0.5) },
        // zcV + bb9hv: r=250 quanh mục tiêu, 3 đợt mỗi .6s, WV Hỏa, zzh 15% 2s, zz5 15% 1s, không phải boss mất 5% máu hiện có.
        ["n00D"] = new[] { CurHp(With(Waves(Area(V(5.5, Noi, ElementType.Hoa), 250), 3, 0.6, 0.6), Wound(15, 2), Root(15, 1)), 0.05) },
        // zcL + zcz: 3 đạn, WV Thủy, zz5 15% 2s, mất 10% nội lực tối đa.
        ["n00E"] = new[] { Mana(With(Missiles(V(5.5, Noi, ElementType.Thuy)), Root(15, 2)), 0.1) },
        // zcH + ec1f: r=250 quanh mục tiêu, 3 đợt mỗi .6s, WV Âm, zzT 15% 3s; đợt đầu thêm zzs 10% 2s và 10% đẩy lùi theo hướng thú.
        ["n00F"] = new[]
        {
            Knock(With(Waves(Area(V(5.5, Noi, ElementType.AmHe), 250), 1, 0.6, 0.6), Slow(15, 3), Confuse(10, 2)), 10, true),
            With(Waves(Area(V(5.5, Noi, ElementType.AmHe), 250), 2, 1.2, 0.6), Slow(15, 3))
        },
        // zc2 + shxo: r=250 quanh mục tiêu, 3 đợt mỗi .5s, WV Mộc, zzj 15% 2s, 10% độc zFU(công gốc×3+Ot, 3s), thú hồi 20% sát thương mỗi kẻ.
        ["n00G"] = new[] { PetHealHit(Poison(With(Waves(Area(V(5.5, Noi, ElementType.Moc), 250), 3, 0.5, 0.5), Seal(15, 2)), 3, 3, 10), 0.2) },
        // zcg + qG7sb (Oán Hồn): z8y(chủ, 2.1+.9L)×1.5, r=250, 2 đợt mỗi .6s, WV Âm, zzj 15% 3s; đợt đầu 10% đẩy lùi.
        ["n003"] = new[]
        {
            Knock(With(Waves(Area(V(1, Noi, ElementType.AmHe), 250), 1, 0.6, 0.6), Seal(15, 3)), 10, true),
            With(Waves(Area(V(1, Noi, ElementType.AmHe), 250), 1, 1.2, 0.6), Seal(15, 3))
        },
        // tB0c (Địa Ngục Thi Vương, Vô Thiên Ma Công): r=150 quanh mục tiêu, zz3 độc sát.
        ["n08Y"] = new[] { new Volley { RadiusWc3 = 150, Kind = DamageKind.Poison, OwnerAllPotentials = true } },
        // zcl + uohu: chỉ mục tiêu, 4 lần mỗi .12s, fW Hỏa, zzj 15% 1s, zzh 15% 1s, zLD 8% 1s, 15% gấp đôi.
        ["n091"] = new[] { Double(With(Waves(V(5.5, Ngoai, ElementType.Hoa), 4, 0.12, 0.12), Seal(15, 1), Wound(15, 1), Knockdown(8, 1)), 15) },
        // zcF: r=400 quanh thú, fY Âm, thú hồi 5% máu tối đa mỗi kẻ trúng.
        ["n092"] = new[] { PetHealMax(AtPet(Area(V(4, Ngoai, ElementType.AmHe), 400)), 0.05) },
        // zcc + tsla: r=250 quanh mục tiêu, 3 đợt mỗi .2s, WV Âm × hệ số nội phòng, zzj 15% 1s, zz5 15% 2s.
        ["n093"] = new[] { Armor(With(Waves(Area(V(5.5, Noi, ElementType.AmHe), 250), 3, 0.2, 0.2), Seal(15, 1), Root(15, 2)), StatKey.NoiPhong) },
        // zcE + ybb9: r=300 quanh thú, 3 đợt mỗi .2s, fW Kim × hệ số ngoại phòng, zzQ 15% 1s.
        ["n094"] = new[] { Armor(With(Waves(AtPet(Area(V(5.5, Ngoai, ElementType.Kim), 300)), 3, 0.2, 0.2), Stun(15, 1)), StatKey.NgoaiPhong) },
        // zcd: r=200 quanh mục tiêu, WV Mộc 4×(1+Bw), độc zFU(công gốc×4+Ot, 4s).
        ["n095"] = new[] { Poison(Area(V(4, Noi, ElementType.Moc), 200), 4, 4) },
    };

    private static Volley Area(Volley v, double r) { v.RadiusWc3 = r; return v; }
    private static Volley AtPet(Volley v) { v.AtPet = true; return v; }
    private static Volley Then(Volley v, double delay) { v.Delay = delay; return v; }
    private static Volley Waves(Volley v, int n, double first, double every) { v.Waves = n; v.Delay = first; v.Interval = every; return v; }
    private static Volley With(Volley v, params BuffDefinition[] c) { v.Controls.AddRange(c); return v; }
    private static Volley Knock(Volley v, double chance, bool facing) { v.KnockbackChancePct = chance; v.KnockbackAlongFacing = facing; return v; }
    private static Volley Poison(Volley v, double scale, int ticks, double chance = 100) { v.PoisonScale = scale; v.PoisonTicks = ticks; v.PoisonChancePct = chance; return v; }
    private static Volley Missiles(Volley v) { v.MissileAngles.AddRange(new[] { 0.0, 15, -15 }); return v; }
    private static Volley Mana(Volley v, double pct) { v.TargetManaLossOfMaxPct = pct; return v; }
    private static Volley CurHp(Volley v, double pct) { v.NonBossCurHpLossPct = pct; return v; }
    private static Volley PetHealMax(Volley v, double pct) { v.PetHealPctMaxHp = pct; return v; }
    private static Volley PetHealHit(Volley v, double pct) { v.PetHealPctOfHit = pct; return v; }
    private static Volley Armor(Volley v, StatKey s) { v.ArmorRatioStat = s; return v; }
    private static Volley Double(Volley v, double chance) { v.DoubleChancePct = chance; return v; }

    static CuongThiAttacks()
    {
        ByUnit["n003"][0].UsesOwnerInternal = ByUnit["n003"][1].UsesOwnerInternal = true;
    }

    /// <summary>Thi Liệt Ma Công đang có trên thú: sát thương đòn đánh × (1.12 + .03 × cấp chiêu ô 12 của chủ).</summary>
    public const string ThiLietBuffId = "thi_liet_ma_cong";
    public const string ThiLietSkillId = "ngu_doc_12";
    public const string ThoiThiBuffId = "thoi_thi_ta_khi";
    public const string TaLinhDaiPhapSkillId = "ngu_doc_10";
    public const string VoThienSkillId = "ngu_doc_13";

    public static double ThiLietMult(CombatEntity pet, CombatEntity owner)
        => pet.Buffs.ActiveBuffs.Any(b => b.Def.Id == ThiLietBuffId)
            ? 1.12 + 0.03 * owner.SkillLevels.GetValueOrDefault(ThiLietSkillId) : 1.0;

    /// <summary>Oán Hồn: z8y(chủ, 2.1 + .9 × cấp ô 10) × 1.5 × (1 + SKX khi có Thôi Thi Tà Khí).</summary>
    public static double OanHonScale(CombatEntity pet, CombatEntity owner)
    {
        double s = (2.1 + 0.9 * owner.SkillLevels.GetValueOrDefault(TaLinhDaiPhapSkillId)) * 1.5;
        if (pet.Buffs.ActiveBuffs.FirstOrDefault(b => b.Def.Id == ThoiThiBuffId) is { } tt) s *= 1 + tt.Def.PetAttackBonusPct;
        return s;
    }
}
