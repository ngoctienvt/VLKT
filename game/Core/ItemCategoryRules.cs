using System;

namespace VLKT.Core;

public enum ItemCategory { Equipment, Consumable, Material, Special }

public static class ItemCategoryRules
{
    public static ItemCategory Infer(ItemDefinition item)
    {
        if (item.Slot != EquipSlot.None) return ItemCategory.Equipment;
        if (item.IsGem || item.Id.StartsWith("mat_", StringComparison.Ordinal)) return ItemCategory.Material;
        if (item.IsConsumable || item.Potion != null || item.ConsumeBuff != null ||
            item.RestoreHp > 0 || item.RestoreMp > 0 || item.GrantChanKhi > 0 ||
            item.ExpandKhiHaiAmount > 0 || item.GrantKinhMachPoints > 0) return ItemCategory.Consumable;
        return ItemCategory.Special;
    }
}
