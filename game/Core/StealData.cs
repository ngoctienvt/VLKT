using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Vật phẩm thu thập của quái khu luyện công (JASS VeY(loại quái, …, SF2) lưu VmP): Diệu Thủ Quyết (z1H) có 25%
/// trộm được 1 cái từ quái có CREEP_ROI_VATPHAM. Giá trị là chỉ số vật phẩm JASS. Sinh từ war3map.j dòng 38686–38749.
/// </summary>
public static class StealData
{
    public static readonly IReadOnlyDictionary<string, int> ItemByUnit = new Dictionary<string, int>
    {
        ["n00I"] = 12,
        ["n00J"] = 13,
        ["n00K"] = 14,
        ["n00L"] = 15,
        ["n00M"] = 16,
        ["n00N"] = 17,
        ["n00O"] = 18,
        ["n00T"] = 19,
        ["n00Q"] = 20,
        ["n014"] = 21,
        ["n00Y"] = 22,
        ["n00R"] = 23,
        ["n010"] = 24,
        ["n00S"] = 25,
        ["n011"] = 26,
        ["n00P"] = 27,
        ["n015"] = 28,
        ["n00U"] = 29,
        ["n00V"] = 30,
        ["n012"] = 31,
        ["n01D"] = 32,
        ["n01E"] = 33,
        ["n00Z"] = 34,
        ["n019"] = 35,
        ["n01A"] = 36,
        ["n017"] = 37,
        ["n00W"] = 38,
        ["n00X"] = 39,
        ["n016"] = 40,
        ["n013"] = 41,
        ["n018"] = 42,
        ["n01B"] = 43,
        ["n01C"] = 44,
        ["n01F"] = 45,
        ["n01G"] = 46,
        ["n01L"] = 47,
        ["n01M"] = 48,
        ["n01J"] = 49,
        ["n01K"] = 50,
        ["n01H"] = 51,
        ["n01I"] = 52,
        ["n01W"] = 53,
        ["n01X"] = 54,
        ["n01Y"] = 55,
        ["n01Z"] = 56,
        ["n020"] = 57,
        ["n01P"] = 58,
        ["n01Q"] = 59,
        ["n01R"] = 60,
        ["n01S"] = 61,
        ["n01N"] = 62,
        ["n01O"] = 63,
        ["n021"] = 64,
        ["n0AG"] = 282,
        ["n0AH"] = 283,
        ["n0AI"] = 285,
        ["n0AJ"] = 289,
        ["n0AK"] = 292,
        ["n0AL"] = 295,
        ["n0AM"] = 297,
        ["n0AN"] = 299,
        ["n0AO"] = 300,
        ["n0BM"] = 303,
        ["n0BN"] = 304
    };
}
