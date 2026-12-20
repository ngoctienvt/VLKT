namespace VLKT.Core;

internal static class SupportDuration
{
    public static StatKey? Stat(string id) => id switch
    {
        // zmf, zme, vG7r9, zB5, zBe, zOz, zOE
        "buff_nmk_phat_am_chien_y" or "ta_doc_cong" or "thien_hoa_diem_huong" or
        "thi_liet_ma_cong" or "thoi_thi_ta_khi" or "thong_ty_quyen" or "tien_lu_huong"
            => StatKey.AttackBuffDurationPct,
        // zFc, octh4, sabb, zEs, kTcs8, zdJ, zdQ, zde, yBu3e, zBb, lOs5u
        "buff_nmk_bat_diet" or "buff_dgt_anh_hung_khi" or "buff_dgt_chien_dinh_quyet" or
        "huyen_co" or "buff_mg_kim_lo_ho_the" or "buff_ndcs_linh_co" or "buff_nmk_luu_thuy" or
        "ne_thu_cong" or "buff_mg_ngung_bich_hoa" or "thau_thien_hoan_nhat" or "thau_thien_hoan_nhat_uo" or "buff_tltt_vo_tuong"
            => StatKey.DefenseBuffDurationPct,
        _ => null
    };

    public static double Scale(string id, double seconds, StatKey stat, CombatStats caster)
    {
        double bonus = stat == StatKey.AttackBuffDurationPct ? caster.AttackBuffDurationPct : caster.DefenseBuffDurationPct;
        double value = seconds * (1 + bonus);
        return id switch
        {
            "buff_nmk_phat_am_chien_y" or "buff_nmk_luu_thuy" => Math.Truncate(value),
            "ta_doc_cong" or "thi_liet_ma_cong" or "thoi_thi_ta_khi" or "thong_ty_quyen" or
            "tien_lu_huong" or "huyen_co" or "ne_thu_cong" => Math.Truncate(value * 32) / 32,
            _ => value
        };
    }
}
