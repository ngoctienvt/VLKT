using System;
using System.Collections.Generic;

namespace VLKT.Core;

// zoJ displays one level per rebirth but uses three for stats and prices (Fh = 1000).
public sealed record GearRank(int Grade, int Requirement, EquipSlot Slot)
{
    public int Level => Grade + (Requirement <= 100 ? Requirement / 10 : Requirement - 90);
    private int Effective => Level + 2 * Math.Max(0, Requirement - 100);
    private bool Jewelry => Slot is EquipSlot.Ring1 or EquipSlot.Ring2;
    public int SellPrice => (1000 * Grade + 80 * Effective) * (Slot == EquipSlot.Weapon ? 3 : Jewelry ? 4 : 2) / 2;
    public int Power(int plus) => Slot == EquipSlot.Weapon ? 400 * Grade + 160 * Effective + 200 * plus
        : Jewelry ? 300 * Grade + 120 * Effective : 200 * Grade + 80 * Effective + 100 * plus;
}

public static class GearStats
{
    public static IEnumerable<StatModifier> Modifiers(ItemDefinition def, ItemInstance inst,
        IReadOnlyDictionary<string, ItemDefinition> catalog, CombatEntity? owner = null)
    {
        int plus = inst.EnhanceLevel;
        bool map = def.Rank != null || def.Id.StartsWith("map_equip_", StringComparison.Ordinal);
        foreach (var m in def.BaseModifiers)
        {
            // zoY enhances only base attack/defense.
            double value = def.IsMapMount ? m.Value * (owner?.SectId == "duong_gia" ? 0.5 : 1)
                : !map ? m.Value * (1 + plus * 0.08) : m.Source switch
            {
                "weapon-base" => Math.Truncate(m.Value * (10 + plus) / 10),
                "armor-base" => m.Value + 2 * plus,
                _ => m.Value
            };
            yield return m with { Source = $"equip:{def.Id}", Value = value };
        }
        foreach (string id in inst.SocketedGems)
            if (GemRules.TryParse(id, out int type, out int grade))
                foreach (var m in GemRules.Modifiers(def.Slot, type, grade)) yield return m;
            else if (catalog.TryGetValue(id, out var gem))
                foreach (var m in gem.BaseModifiers)
                    yield return m with { Source = $"gem:{id}" };
    }
}
