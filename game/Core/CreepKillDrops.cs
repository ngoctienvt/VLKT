using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// JASS (war3map.j ~125182): quái có CREEP_ROI_VATPHAM (J4Fr) khi chết rơi vật phẩm thu thập VmP với xác suất m6%
/// (m6 = 2.4 + May mắn X7 của người hạ), quái Tinh Anh (Dl9M) luôn rơi (zAE). Tinh Anh còn có (24 + 20·m6)% rơi
/// 1 trang bị zok(GetRandomInt(VnF, Vnc)) và 5% rơi zok($1B5A = 7002). Khoảng VnF..Vnc sinh từ VeY dòng 38686–38749.
/// </summary>
public static class CreepKillDrops
{
    public static readonly IReadOnlyDictionary<string, (int Min, int Max)> GearRangeByUnit = new Dictionary<string, (int, int)>
    {
        ["n00I"] = (1001, 1019),
        ["n00J"] = (1001, 1019),
        ["n00K"] = (1001, 1019),
        ["n00L"] = (1001, 1019),
        ["n00M"] = (1101, 1120),
        ["n00N"] = (1101, 1120),
        ["n00O"] = (1101, 1120),
        ["n00T"] = (1201, 1220),
        ["n00Q"] = (1201, 1220),
        ["n014"] = (1301, 1321),
        ["n00Y"] = (1301, 1321),
        ["n00R"] = (1301, 1321),
        ["n010"] = (1401, 1421),
        ["n00S"] = (1401, 1421),
        ["n011"] = (1501, 1520),
        ["n00P"] = (1501, 1520),
        ["n015"] = (1501, 1520),
        ["n00U"] = (1601, 1620),
        ["n00V"] = (1601, 1620),
        ["n012"] = (1701, 1720),
        ["n01D"] = (1701, 1720),
        ["n01E"] = (1701, 1720),
        ["n00Z"] = (1801, 1821),
        ["n019"] = (1801, 1821),
        ["n01A"] = (1901, 1922),
        ["n017"] = (1901, 1922),
        ["n00W"] = (1901, 1922),
        ["n00X"] = (2001, 2019),
        ["n016"] = (2001, 2019),
        ["n013"] = (2001, 2019),
        ["n018"] = (2101, 2120),
        ["n01B"] = (2101, 2120),
        ["n01C"] = (2201, 2220),
        ["n01F"] = (2201, 2220),
        ["n01G"] = (2201, 2220),
        ["n01L"] = (2301, 2321),
        ["n01M"] = (2301, 2321),
        ["n01J"] = (2401, 2421),
        ["n01K"] = (2401, 2421),
        ["n01H"] = (2401, 2421),
        ["n01I"] = (2501, 2520),
        ["n01W"] = (2501, 2520),
        ["n01X"] = (2601, 2620),
        ["n01Y"] = (2601, 2620),
        ["n01Z"] = (2701, 2720),
        ["n020"] = (2701, 2720),
        ["n01P"] = (2701, 2720),
        ["n01Q"] = (2801, 2821),
        ["n01R"] = (2801, 2821),
        ["n01S"] = (2801, 2821),
        ["n01N"] = (2901, 2922),
        ["n01O"] = (2901, 2922),
        ["n021"] = (2901, 2922),
        ["n0AG"] = (2901, 2922),
        ["n0AH"] = (2901, 2922),
        ["n0AI"] = (2901, 2922),
        ["n0AJ"] = (2901, 2922),
        ["n0AK"] = (2901, 2922),
        ["n0AL"] = (2901, 2922),
        ["n0AM"] = (2901, 2922),
        ["n0AN"] = (2901, 2922),
        ["n0AO"] = (2901, 2922),
        ["n0BM"] = (2901, 2922),
        ["n0BN"] = (2901, 2922),
    };

    public const int EliteBonusGear = 7002;

    /// <param name="Index">Chỉ số JASS.</param>
    /// <param name="IsGear">true: trang bị zok (map_equip_N); false: vật phẩm VN4 (map_item_N).</param>
    public readonly record struct Drop(int Index, bool IsGear);

    public static double M6(double killerMayMan) => 2.4 + killerMayMan;

    /// <summary>Bản Godot cố ý nới so với map gốc: đang làm Dã Tẩu cần đúng món của quái này thì tỷ lệ rơi tối thiểu 25%
    /// (bằng tỷ lệ trộm của Diệu Thủ Quyết).</summary>
    public const double DaTauNeededChance = 25;

    /// <summary>Nhiệm vụ Dã Tẩu đang cần vật phẩm của quái này và hành trang chưa có.</summary>
    public static bool DaTauNeeds(int selector, string rawUnitId, Func<int, int> countItem) =>
        selector != 0 && StealData.ItemByUnit.TryGetValue(rawUnitId, out int item)
        && DaTauRules.ItemIndex(selector) == item && countItem(item) == 0;

    public static List<Drop> Roll(string rawUnitId, bool elite, double killerMayMan, Random rng, bool daTauNeeded = false)
    {
        var drops = new List<Drop>();
        if (!StealData.ItemByUnit.TryGetValue(rawUnitId, out int item)) return drops;
        double m6 = M6(killerMayMan);
        double itemChance = daTauNeeded ? Math.Max(m6, DaTauNeededChance) : m6;
        if (elite || rng.NextDouble() * 100 <= itemChance) drops.Add(new Drop(item, false));
        if (!elite || !GearRangeByUnit.TryGetValue(rawUnitId, out var range)) return drops;
        if (rng.NextDouble() * 100 <= 24 + m6 * 20) drops.Add(new Drop(rng.Next(range.Min, range.Max + 1), true));
        if (rng.NextDouble() * 100 <= 5) drops.Add(new Drop(EliteBonusGear, true));
        return drops;
    }
}
