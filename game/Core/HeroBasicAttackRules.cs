using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Đánh thường của anh hùng theo map gốc.
/// <para>
/// Mỗi nhánh có một (Thiếu Lâm Tục Gia: hai) kỹ năng chính dựng trên ability tự-động kiểu Cold Arrows (AHca/AEpa).
/// Chuột phải ô kỹ năng bật tự động: mỗi đòn đánh thường gắn buff riêng (vd. B00G) lên mục tiêu; khi đòn trúng,
/// trigger sát thương bIfx8 → zqB gỡ buff và phóng kỹ năng đó vào mục tiêu (vd. B00G → zm3 Phục Hổ Khí Công).
/// Sát thương đánh thường vẫn tính như cũ, kỹ năng là phần cộng thêm.
/// </para>
/// </summary>
public static class HeroBasicAttackRules
{
    /// <summary>Kỹ năng có thể bật làm đánh thường (buff → hàm phóng trong zqB, war3map.readable.j ~L106007).</summary>
    public static readonly IReadOnlySet<string> AutoAttackSkillIds = new HashSet<string>
    {
        "thieu_lam_tt_02", // A01S Phục Hổ Khí Công      B00G → zm3
        "duong_gia_03",    // A02B Phá Phong Thương      B00L → zoi
        "duong_gia_ck_03", // A02Z Liên Xạ Thuật         B00R → zEN
        "nga_my_02",       // AADK Ngọc Nữ Kiếm Pháp     B00W → zm2
        "vo_dang_02",      // FkxC Võ Đang Kiếm Pháp     B016 → znm
        "vo_dang_tg_02",   // IIKf Thất Tinh Quyết       B01B → zBx
        "duong_mon_04",    // LpGp Truy Tâm Tiễn         B01F → zo9
        "cai_bang_ty_03",  // DAzq Bá Vương Quyền        B01I → zFO
        "cai_bang_03",     // Cq5z Khu Xà Côn Pháp       B01N → zdE
        "ngu_doc_cs_06",   // ANjF Cuồng Phong Trảo      B01U → zFZ
        "thieu_lam_03",    // NH8v Trảm Ma Đao Pháp      B035 → zOa
        "thieu_lam_08",    // LJWI Phong Ma Côn Pháp     B036 → zm4
        "con_lon_03",      // FPYe Thiên Lôi Phù         B03E → zBU
        "thuy_yen_ln_03",  // JdVU Lạc Hoa Quyết         B03Z → zdN
        "minh_giao_03",    // AdtD Liệt Diệm Trảm        B04S → zdM
    };

    public static bool IsAutoAttackSkill(string skillId) => AutoAttackSkillIds.Contains(skillId);

    /// <summary>Tầm vũ khí (rangeN1) của unit anh hùng từng nhánh, H000..H00I trong UnitWeapons.slk, đơn vị WC3.</summary>
    private static readonly Dictionary<string, double> WeaponRangeWc3 = new()
    {
        ["thieu_lam:vo_tong"] = 100,    // H000
        ["thieu_lam:thien_tong"] = 500, // H001
        ["duong_gia:thuong_ky"] = 150,  // H002
        ["duong_gia:cung_ky"] = 500,    // H003
        ["nga_my:phat_gia"] = 500,      // H004
        ["nga_my:tuc_gia"] = 500,       // H005
        ["vo_dang:dao_gia"] = 500,      // H006
        ["vo_dang:tuc_gia"] = 100,      // H007
        ["duong_mon:am_khi"] = 500,     // H008
        ["cai_bang:tinh_y"] = 100,      // H009
        ["cai_bang:o_y"] = 100,         // H00A
        ["ngu_doc:ta_hiep"] = 200,      // H00B
        ["ngu_doc:co_su"] = 300,        // H00C
        ["thieu_lam:tuc_gia"] = 150,    // H00D
        ["con_lon:thien_su"] = 500,     // H00E
        ["thuy_yen:vu_tien"] = 150,     // H00F
        ["thuy_yen:linh_nu"] = 400,     // H00G
        ["minh_giao:tran_binh"] = 500,  // H00H
        ["minh_giao:thanh_chien"] = 150,// H00I
    };

    /// <summary>Tầm mặc định cho nhánh không có unit riêng trong map (cận chiến 150).</summary>
    public const double DefaultWeaponRangeWc3 = 150;

    /// <summary>Tầm vũ khí của nhánh, mét (tính từ mép va chạm, như quái).</summary>
    public static double WeaponRangeMeters(string sectId, string branch)
        => (WeaponRangeWc3.TryGetValue(sectId + ":" + branch, out var r) ? r : DefaultWeaponRangeWc3) / PathingMap.Wc3PerGodotMeter;

    /// <summary>
    /// Bật/tắt tự động dùng một kỹ năng khi đánh thường (chuột phải ô kỹ năng). Chỉ một kỹ năng bật một lúc;
    /// bật cái mới thì cái cũ tắt. Trả về mã kỹ năng đang bật sau thao tác ("" = tắt) và thông báo cho người chơi.
    /// </summary>
    public static (string activeSkillId, string message) Toggle(string currentSkillId, SkillDefinition skill, CombatEntity hero)
    {
        if (!IsAutoAttackSkill(skill.Id))
            return (currentSkillId, $"{skill.Name} không thể dùng làm đánh thường.");
        if (skill.SectId != hero.SectId || (!string.IsNullOrEmpty(skill.Branch) && skill.Branch != hero.Branch))
            return (currentSkillId, $"{skill.Name} không thuộc nhánh của bạn.");
        if (hero.SkillLevels.GetValueOrDefault(skill.Id, 0) <= 0)
            return (currentSkillId, $"Chưa học {skill.Name}.");
        if (currentSkillId == skill.Id)
            return ("", $"Tắt tự động {skill.Name}: đánh thường không kèm kỹ năng.");
        return (skill.Id, $"Bật tự động {skill.Name}: mỗi đòn đánh thường sẽ phóng kỹ năng này.");
    }

    /// <summary>
    /// Nội lực mỗi phát tự động: ability Cold Arrows gốc của cả 15 kỹ năng tốn 10 mana mỗi đòn (abilities.json Cost=10, một cấp),
    /// hàm phóng (vd. zm3) không trừ thêm. Khác với chi phí bấm phím thủ công trong skills.json.
    /// </summary>
    public const double AutoCastManaPerShot = 10;

    /// <summary>Kỹ năng tự động còn dùng được cho đòn này không (đã học, đủ nội lực, không bị cấm chiêu).</summary>
    public static bool CanFireAutoSkill(CombatEntity hero, SkillDefinition skill)
    {
        int lv = hero.SkillLevels.GetValueOrDefault(skill.Id, 0);
        if (lv <= 0 || !hero.Buffs.CanCast) return false;
        if (hero.FreeCasting) return true;
        if (AutoShotItemCost(skill.Id) is { } ic && (hero.Inventory?.CountOf(ic.ItemId) ?? 0) < ic.Count) return false;
        return hero.CurrentMp >= AutoCastManaPerShot;
    }

    /// <summary>zEN: Liên Xạ tự động cần br ≥ 2 (1 Bao Tên) và trừ 2 mỗi phát; thiếu thì chỉ đánh thường.</summary>
    public static (string ItemId, int Count)? AutoShotItemCost(string skillId)
        => skillId == "duong_gia_ck_03" ? ("orig_12_bao_ten", 1) : null;

    /// <summary>Trừ nội lực một phát tự động (chế độ test FreeCasting không tốn).</summary>
    public static void PayAutoCast(CombatEntity hero)
    {
        if (!hero.FreeCasting) hero.CurrentMp = Math.Max(0, hero.CurrentMp - AutoCastManaPerShot);
    }

    /// <summary>Trừ vật phẩm của một phát tự động (zEN: 1 Bao Tên).</summary>
    public static void PayAutoCastItem(CombatEntity hero, SkillDefinition skill)
    {
        if (!hero.FreeCasting && AutoShotItemCost(skill.Id) is { } ic) hero.Inventory?.TryConsume(ic.ItemId, ic.Count);
    }
}
