namespace VLKT.Core;

/// <summary>
/// Model nhân vật theo nhánh: unit hero H000..H00I của map gốc (unit-types.json), chỉ số = B2 − 1
/// (B2 từ KinhMachCatalog.ResolveWc3SectIndex). Đường dẫn tương đối trong data/raw/models.
/// </summary>
public static class HeroModels
{
    private static readonly string[] ByB2 =
    {
        "war3mapImported/hero_thieulamquyennew6.glb",   // 1  H000 Thiếu Lâm Võ Tông
        "war3mapImported/hero_thieulamtruong-ride2.glb", // 2  H001 Thiếu Lâm Thiền Tông
        "war3mapImported/hero_duonggiathuong6.glb",     // 3  H002 Dương Môn Thương Kỵ
        "war3mapImported/hero_duonggiacung5.glb",       // 4  H003 Dương Môn Cung Kỵ
        "war3mapImported/hero_ngamykiem4.glb",          // 5  H004 Nga My Phật Gia
        "war3mapImported/hero_ngamydan5.glb",           // 6  H005 Nga My Tục Gia
        "war3mapImported/hero_vodangkiem2.glb",         // 7  H006 Võ Đang Đạo Gia
        "war3mapImported/hero_vodangbut2.glb",          // 8  H007 Võ Đang Tục Gia
        "war3mapImported/hero_duongmonamkhi3.glb",      // 9  H008 Đường Môn Ám Khí
        "war3mapImported/hero_caibangquyen-ride3.glb",  // 10 H009 Cái Bang Tịnh Y
        "war3mapImported/hero_caibangbong2.glb",        // 11 H00A Cái Bang Ô Y
        "war3mapImported/hero_ngudoctahiep.glb",        // 12 H00B Ngũ Độc Tà Hiệp
        "war3mapImported/hero_ngudoccosu-ride2.glb",    // 13 H00C Ngũ Độc Cổ Sư
        "war3mapImported/hero_thieulamdao5.glb",        // 14 H00D Thiếu Lâm Tục Gia
        "war3mapImported/hero_conlonthiensu6.glb",      // 15 H00E Côn Lôn Thiên Sư
        "war3mapImported/hero_thuyyenvutien5.glb",      // 16 H00F Thúy Yên Vũ Tiên
        "war3mapImported/hero_thuyyenlinhnu4.glb",      // 17 H00G Thúy Yên Linh Nữ
        "war3mapImported/hero_minhgiaotranbinh4.glb",   // 18 H00H Minh Giáo Trận Binh
        "war3mapImported/hero_minhgiaothanhchien2.glb", // 19 H00I Minh Giáo Thánh Chiến
    };

    public const string WujiName = "Trương Vô Kỵ";
    public const string WujiModel = "truong-vo-ky.glb";

    public static bool IsWuji(string sectKey, string name)
        => sectKey == "minh_giao:thanh_chien" && name == WujiName;

    public static string? ForB2(int b2) => b2 is >= 1 and <= 19 ? ByB2[b2 - 1] : null;

    /// <summary>"sect" hoặc "sect:branch" → model của nhánh (nhánh trống: nhánh đầu theo JASS của môn phái).</summary>
    public static string? For(string sectKey)
    {
        if (string.IsNullOrWhiteSpace(sectKey)) return null;
        var parts = sectKey.Split(':', 2);
        int b2 = KinhMachCatalog.ResolveWc3SectIndex(parts[0], parts.Length > 1 ? parts[1] : "");
        return b2 > 0 ? ForB2(b2) : null;
    }
}
