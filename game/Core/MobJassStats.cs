using System;

namespace VLKT.Core;

/// <summary>
/// Chỉ số né / chính xác / phòng bạo / kháng khống chế của quái theo cấp, chép từ JASS map gốc.
/// Quái không có E7 (sát thương bạo) nên hệ số bạo rơi về sàn 1,3 của zqF.
/// </summary>
public static class MobJassStats
{
    /// <summary>Quái thường ngoài thế giới (z85): ED 6·cấp, E6 4·cấp, E8 cấp, EV/EE/Ed/Em/EB (cấp/4)%.</summary>
    public static void ApplyWorldCreep(CombatStats s, int level)
    {
        int lv = Math.Max(0, level);
        s.NeTranh = lv * 6;
        s.ChinhXac = lv * 4;
        s.PhongThuBaoKich = lv;
        SetReducers(s, (lv / 4) * 0.01);
        ClearCrit(s);
    }

    /// <summary>Quái phụ bản đã nâng bậc chuyển sinh (z8h): ED = E6 = 6·cấp + 180·cs, E8 cấp + 25·cs, giảm (cấp/2 + 15·cs)%.</summary>
    public static void ApplyScaledCreep(CombatStats s, int level, int chuyenSinh)
    {
        int lv = Math.Max(0, level), cs = Math.Max(0, chuyenSinh);
        s.NeTranh = lv * 6 + 180 * cs;
        s.ChinhXac = lv * 6 + 180 * cs;
        s.PhongThuBaoKich = lv + 25 * cs;
        SetReducers(s, (lv / 2 + 15 * cs) * 0.01);
        ClearCrit(s);
    }

    /// <summary>
    /// Boss (z8T(boss, c3)): cộng phần chênh lệch bậc chuyển sinh (d = max(0, c3 - ch)) vào chỉ số gốc (cU),
    /// đồng thời cộng Phá Địch (cn = 0.05 * tier) và Vô Cụ (co = 0.06 * tier khi tier >= 4, thêm +0.05 ở bậc 9/10, +0.10 ở bậc 11).
    /// Bậc >= 8 thêm E8 120, EV 0.15.
    /// </summary>
    public static void ApplyBoss(CombatStats s, int baseChuyenSinh, int targetChuyenSinh)
    {
        int tier = Math.Max(0, Math.Max(baseChuyenSinh, targetChuyenSinh));
        int d = Math.Max(0, targetChuyenSinh - baseChuyenSinh);
        bool high = targetChuyenSinh >= 8 || baseChuyenSinh >= 8;
        s.NeTranh = 200 * d;
        s.ChinhXac = 200 * d;
        s.BaoKich = 40 * d;
        s.StBaoKichPct = 0.25 * d;
        s.PhongThuBaoKich = 40 * d + (high ? 120 : 0);
        s.GiamStBaoKichPct = 0.1 * d + (high ? 0.15 : 0);
        ApplyBossPhaDichVoCu(s, tier);
    }

    /// <summary>Nạp chỉ số gốc của boss từ bảng cU (zLS) rồi cộng phần nâng bậc z8T (d = max(0, c3 - ch)).</summary>
    public static void ApplyBossBase(
        CombatStats s,
        double accuracy,
        double dodge,
        double crit,
        double critDamage,
        double critDefense,
        double critDamageReduction,
        int baseChuyenSinh,
        int targetChuyenSinh)
    {
        int tier = Math.Max(0, Math.Max(baseChuyenSinh, targetChuyenSinh));
        int d = Math.Max(0, targetChuyenSinh - baseChuyenSinh);
        bool high = targetChuyenSinh >= 8 || baseChuyenSinh >= 8;
        s.ChinhXac = accuracy + 200 * d;
        s.NeTranh = dodge + 200 * d;
        s.BaoKich = crit + 40 * d;
        s.StBaoKichPct = critDamage + 0.25 * d;
        s.PhongThuBaoKich = critDefense + 40 * d + (high ? 120 : 0);
        s.GiamStBaoKichPct = critDamageReduction + 0.1 * d + (high ? 0.15 : 0);
        ApplyBossPhaDichVoCu(s, tier);
    }

    private static void ApplyBossPhaDichVoCu(CombatStats s, int tier)
    {
        if (tier <= 0) return;
        s.PhaDichPct += 0.05 * tier;
        if (tier >= 4) s.VoCuPct += 0.06 * tier;
        if (tier >= 9) s.VoCuPct += 0.05;
        if (tier >= 10) s.VoCuPct += 0.05;
        if (tier >= 11) s.VoCuPct += 0.10;
    }

    /// <summary>Gắn chỉ số JASS theo loại quái rồi trả lại chính đối tượng (tiện dùng trong khởi tạo).</summary>
    /// <param name="baseChuyenSinh">Bậc gốc của unit-type (chỉ dùng cho boss).</param>
    public static CombatStats WithJassMobStats(this CombatStats s, int level, int chuyenSinh, bool isBoss, bool scaled, int? baseChuyenSinh = null)
    {
        if (isBoss) ApplyBoss(s, baseChuyenSinh ?? chuyenSinh, chuyenSinh);
        else if (scaled) ApplyScaledCreep(s, level, chuyenSinh);
        else ApplyWorldCreep(s, level);
        return s;
    }

    private static void SetReducers(CombatStats s, double v)
    {
        s.GiamStBaoKichPct = v;               // EV
        s.WoundDurationReducePct = v;         // EE
        s.SlowDurationReducePct = v;          // Ed
        s.RootDurationReducePct = v;          // Em
        s.StunDurationReducePct = v;          // EB
    }

    private static void ClearCrit(CombatStats s)
    {
        s.BaoKich = 0;
        s.StBaoKichPct = 0;
    }
}
