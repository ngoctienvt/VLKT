using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Mật Tịch Giang Hồ (map gốc: Ni[c8] cấp từng cuốn, DPI cuốn đang dùng, DP4 cấp của nó).
/// z0z/sXgtv mở khóa, z83 cộng vĩnh viễn 4 tiềm năng, lJ63 (Vft) nâng cuốn đang dùng bằng Võ Lâm Mật Tịch,
/// z0g đổi cuốn, z08 hiệu lực khi dùng, reuy phím V cho 7 cuốn chủ động, czx32/iYqn/xOgu/uHi25 đánh thường của 4 phổ đầu.
/// </summary>
public static class JianghuTomeRules
{
    public const int Count = 20, MaxLevel = 10, LangBaVuBo = 20;
    public const int FragmentMapItem = 0xF2;
    public const string BuffPrefix = "jh_tome_";

    public static readonly string[] Names =
    {
        "", "Trường Quyền Phổ", "Tượng Hình Phổ", "Trung Bình Phổ", "Khai Sơn Phổ", "Khí Liệu Thuật",
        "Tụ Nguyên Công Phổ", "Huyền Thạch Công Phổ", "Kim Thiền Phổ", "Tu La Mật Tịch", "Ngũ Quỷ Mật Tịch",
        "Thiên Hà Mật Tịch", "Tử Hà Mật Tịch", "Triêm Y Phổ", "Bách Thảo Mật Tịch", "Ngũ Hành Mật Tịch",
        "Tứ Linh Chiến Tử Y Phổ", "Tứ Linh Thiên Y Phổ", "Tứ Linh Chiến Ý Phổ", "Tứ Linh Vô Song Phổ", "Lăng Ba Vi Bộ Toàn Tập",
    };

    public static string Name(int c8) => c8 is >= 1 and <= Count ? Names[c8] : $"Mật tịch {c8}";

    /// <summary>z0V / VfY: bậc cuốn = số điểm tiềm năng mỗi cấp, cũng là bậc Võ Lâm Mật Tịch nâng được nó.</summary>
    public static int Tier(int c8) => c8 >= 16 ? 4 : c8 >= 11 ? 3 : c8 >= 6 ? 2 : 1;

    /// <summary>Võ Lâm Mật Tịch (Vft): 243/244/245 → bậc 1/2/3, 427 → bậc 4.</summary>
    public static int UpgradeTierOfMapItem(int jassItem) => jassItem switch { 0xF3 => 1, 0xF4 => 2, 0xF5 => 3, 0x1AB => 4, _ => 0 };

    /// <summary>DPk theo nhánh (B2): anh hùng cận chiến. Phổ 1/2 chỉ có tác dụng với cận chiến, 3/4 với tầm xa.</summary>
    public static bool IsMelee(int b2) => b2 is 1 or 3 or 8 or 10 or 11 or 12 or 14 or 16 or 17 or 19;

    public static int Level(ProgressionState p, int c8)
        => p.JianghuTomeLevels.TryGetValue(c8, out int l) && l > 0 ? l : p.JianghuTomes.Contains(c8) ? 1 : 0;

    public static bool Owns(ProgressionState p, int c8) => Level(p, c8) > 0;

    /// <summary>
    /// z0z: lần đầu Ni = 1; trùng thì cuốn 20 lên cấp (z07(lk,5)) khi chưa đủ 10, các cuốn khác (hoặc 20 đã tối đa) trả số mảnh = bậc.
    /// Trả số Mảnh Mật Tịch phải phát (0 nếu đã hấp thụ).
    /// </summary>
    public static int Learn(ProgressionState p, int c8, out string message)
    {
        int lv = Level(p, c8);
        if (lv == 0)
        {
            Set(p, c8, 1);
            message = $"Kích hoạt mật tịch giang hồ {Name(c8)}!";
            return 0;
        }
        if (c8 == LangBaVuBo && lv < MaxLevel)
        {
            Set(p, c8, lv + 1);
            message = $"Mật tịch {Name(c8)} đã tăng đến cấp độ {lv + 1}";
            return 0;
        }
        int n = Tier(c8);
        message = $"Bạn đã sở hữu mật tịch này, nhận được {n} Mảnh Mật Tịch!";
        return n;
    }

    /// <summary>lJ63: Võ Lâm Mật Tịch bậc <paramref name="tier"/> nâng cuốn đang dùng (không áp cho cuốn 20) nếu đúng bậc và chưa cấp 10.</summary>
    public static bool UpgradeEquipped(ProgressionState p, int tier, out string message)
    {
        int c8 = p.JianghuEquipped;
        message = "Không thể sử dụng!";
        if (c8 == 0 || c8 == LangBaVuBo || Tier(c8) != tier || !Owns(p, c8)) return false;
        int lv = Level(p, c8);
        if (lv >= MaxLevel) { message = "Mật tịch đã đạt cấp độ tối đa!"; return false; }
        Set(p, c8, lv + 1);
        message = $"Mật tịch {Name(c8)} đã tăng đến cấp độ {lv + 1}";
        return true;
    }

    /// <summary>z0g: chọn cuốn đang dùng (0 = bỏ).</summary>
    public static string Equip(ProgressionState p, int c8)
    {
        if (c8 != 0 && !Owns(p, c8)) return "Chưa sở hữu mật tịch này!";
        p.JianghuEquipped = c8;
        return c8 == 0 ? "Đã bỏ dùng mật tịch giang hồ." : $"Đang dùng {Name(c8)} (cấp {Level(p, c8)}).";
    }

    private static void Set(ProgressionState p, int c8, int lv)
    {
        p.JianghuTomes.Add(c8);
        p.JianghuTomeLevels[c8] = lv;
    }

    /// <summary>z83 qua mọi lần mở và nâng: mỗi cấp của cuốn c8 cộng Tier(c8) vào cả 4 tiềm năng; cộng hiệu lực cuốn đang dùng (z08).</summary>
    public static List<StatModifier> Modifiers(ProgressionState p)
    {
        var mods = new List<StatModifier>();
        int pot = 0;
        for (int c8 = 1; c8 <= Count; c8++) pot += Tier(c8) * Level(p, c8);
        if (pot > 0)
            foreach (var k in AllPotentials) mods.Add(new StatModifier("jianghu", k, pot));
        if (p.JianghuEquipped is > 0 and var eq && Owns(p, eq)) mods.AddRange(EquippedModifiers(eq, Level(p, eq)));
        return mods;
    }

    private static readonly StatKey[] AllPotentials = { StatKey.SucManh, StatKey.GanCot, StatKey.NoiCong, StatKey.ThanPhap };

    /// <summary>z08(lk, F6, c2, 1): chỉ số khi dùng cuốn F6 ở cấp c2 (phổ 1–4 là đánh thường, xem <see cref="BasicAttackBonus"/>).</summary>
    public static List<StatModifier> EquippedModifiers(int c8, int c2)
    {
        var m = new List<StatModifier>();
        void A(StatKey k, double v) => m.Add(new StatModifier("jianghu_equip", k, v));
        void Pot(double v) { foreach (var k in AllPotentials) A(k, v); }
        switch (c8)
        {
            case 6: A(StatKey.MaxMp, 700 + 300 * c2); A(StatKey.NoiCong, 30 + 15 * c2); break;
            case 7: A(StatKey.NgoaiPhong, 14 + 2 * c2); A(StatKey.GanCot, 30 + 15 * c2); break;
            case 10: A(StatKey.NoiPhong, 14 + 2 * c2); A(StatKey.SucManh, 30 + 15 * c2); break;
            case 14:
                A(StatKey.MaxHpPct, .18 + .02 * c2); A(StatKey.MaxMpPct, .18 + .02 * c2);
                A(StatKey.GiamStBaoKichPct, .18 + .02 * c2); A(StatKey.VoCuPct, .04 + .02 * c2);
                break;
            case 15: Pot(30 + 15 * c2); A(StatKey.PhaDichPct, .04 + .02 * c2); break;
            case 16:
                A(StatKey.NgoaiPhong, 17 + 3 * c2); A(StatKey.NoiPhong, 17 + 3 * c2);
                A(StatKey.KnockbackResistPct, 1); // z8d Wf: miễn đẩy lùi
                if (c2 == 10) A(StatKey.VoCuPct, .25);
                break;
            case 17:
                A(StatKey.DefenseBuffDurationPct, .07 + .03 * c2); A(StatKey.AttackBuffDurationPct, .07 + .03 * c2);
                A(StatKey.TocDoXuatChieuPct, .07 + .03 * c2);
                if (c2 == 10) Pot(200);
                break;
            case 18:
                A(StatKey.ChinhXacPct, .1 + .02 * c2); A(StatKey.TangStNoiPct, .1 + .02 * c2); A(StatKey.TangStNgoaiPct, .1 + .02 * c2);
                A(StatKey.MaxMp, 1200 + 300 * c2);
                if (c2 == 10) A(StatKey.PhaDichPct, .25);
                break;
            case 19:
                Pot(50 + 25 * c2);
                A(StatKey.TrietTieuNoiPct, .02 + .01 * c2); A(StatKey.TrietTieuNgoaiPct, .02 + .01 * c2);
                A(StatKey.TiLePhatDongPhuPct, c2 / 100.0); // KP +c2 (điểm phần trăm)
                if (c2 == 10) A(StatKey.CritCapBonus, 5);
                break;
        }
        return m;
    }

    /// <summary>
    /// czx32 (4 Khai Sơn, z8U ngoại), iYqn (1 Thái Tổ Trường Quyền, z8U), xOgu (3 Trung Bình, z8y nội), uHi25 (2 Tượng Hình, z8y):
    /// mỗi lần vung đòn đánh thường gây thêm (1.4 + 0.6×cấp) công kích lên mục tiêu. 1/2 cần cận chiến (DPk), 3/4 cần tầm xa.
    /// </summary>
    /// <summary>zO3/zO4/zBO/zdl gọi VrK(..., fZ): đòn phụ của phổ 1–4 là Vô hệ.</summary>
    public const ElementType BasicAttackElement = ElementType.VoHe;

    public static (DamageKind Kind, double Mult)? BasicAttackBonus(int c8, int level, int b2)
    {
        if (c8 is < 1 or > 4 || level <= 0) return null;
        bool melee = IsMelee(b2);
        if ((c8 <= 2) != melee) return null;
        var kind = c8 is 1 or 4 ? DamageKind.Physical : DamageKind.Internal;
        return (kind, 1.4 + .6 * level);
    }

    /// <summary>reuy z0m: giãn cách phím V theo cuốn (0 = không có chiêu chủ động).</summary>
    public static double Cooldown(int c8) => c8 switch
    {
        5 => 15, 8 => 60, 9 => 180, 11 => 60, 12 => 60, 13 => 180, LangBaVuBo => 10, _ => 0,
    };

    /// <summary>V_j / ScN khóa theo (người chơi, cuốn): mỗi cuốn hồi riêng, đổi cuốn không bị khóa theo cuốn trước.</summary>
    public static string CooldownKey(int c8) => "jianghu_tome:" + c8;

    public static string BuffId(int c8) => BuffPrefix + c8;

    /// <summary>Kết quả phím V: hồi máu tức thời, gắn buff, hay gỡ buff Lăng Ba đang bật.</summary>
    public sealed record ActiveResult(double Heal, BuffDefinition? Buff, bool RemoveLangBa);

    /// <summary>
    /// zdc (5) hồi (10+2c2)% sinh lực; zdo (8) né +130+20c2, chính xác +170+30c2, zV8(180s); zOZ (9) Bc/Bw/Og/OF +(.28+.02c2), tốc chạy +200,
    /// KP +c2, 60s; zBf (11) OH +(.25+.02c2), Xz +(.07+.03c2), zV8(180s); zOt (12) X6/oe +(.2+.03c2), 300s;
    /// zOM (13) DsN 4+c2, Wp 25+5c2, fT 5+c2, zV8(60s); zdr/zda (20) bật/tắt: tốc chạy +30c2, mỗi 1s trả 400 nội lực để +10 nữa, tối đa 120s.
    /// zV8 = thời gian × (1 + X6 thời gian hỗ trợ phòng thủ).
    /// </summary>
    public static ActiveResult? Activate(int c8, int c2, CombatStats st, bool langBaActive)
    {
        double zV8(double s) => s * (1 + st.DefenseBuffDurationPct);
        BuffDefinition B(double dur, params (StatKey k, double v)[] mods)
        {
            var b = new BuffDefinition { Id = BuffId(c8), Name = Name(c8), Duration = dur, Dispellable = false };
            foreach (var (k, v) in mods) b.Modifiers.Add(new StatModifier(b.Id, k, v));
            return b;
        }
        switch (c8)
        {
            case 5: return new ActiveResult((.1 + .02 * c2) * st.MaxHp, null, false);
            case 8: return new ActiveResult(0, B(zV8(180), (StatKey.NeTranh, 130 + 20 * c2), (StatKey.ChinhXac, 170 + 30 * c2)), false);
            case 9:
            {
                double v = .28 + .02 * c2;
                return new ActiveResult(0, B(60, (StatKey.TangStNgoaiPct, v), (StatKey.TangStNoiPct, v), (StatKey.TakeExtraNgoaiPct, v),
                    (StatKey.TakeExtraNoiPct, v), (StatKey.TocChay, 200), (StatKey.TiLePhatDongPhuPct, c2 / 100.0)), false);
            }
            case 11: return new ActiveResult(0, B(zV8(180), (StatKey.ControlDurationReducePct, .25 + .02 * c2), (StatKey.ControlRateReducePct, .07 + .03 * c2)), false);
            case 12: return new ActiveResult(0, B(300, (StatKey.DefenseBuffDurationPct, .2 + .03 * c2), (StatKey.AttackBuffDurationPct, .2 + .03 * c2)), false);
            case 13:
            {
                var b = B(zV8(60), (StatKey.KnockbackResistPct, (25 + 5 * c2) / 100.0), (StatKey.ControlImmunePct, 5 + c2));
                b.DamageNegateChancePct = 4 + c2;
                return new ActiveResult(0, b, false);
            }
            case LangBaVuBo:
            {
                if (langBaActive) return new ActiveResult(0, null, true);
                var b = B(120, (StatKey.TocChay, 30 * c2));
                b.TickInterval = 1;
                b.TickMpCost = 400;
                b.TickPaidStat = StatKey.TocChay;
                b.TickPaidStatGain = 10;
                return new ActiveResult(0, b, false);
            }
        }
        return null;
    }
}
