namespace VLKT.Core;

public sealed partial record SandboxData
{
    // Run only on the authoritative player load. No writes to the original save here.
    public (int Converted, int Unresolved) RestoreLegacyGear(Inventory inventory)
    {
        int converted=0, unresolved=0;
        void Restore(ItemInstance item, EquipSlot? equipped)
        {
            if (!LegacyGear.TryGetValue(item.ItemId,out var choices)) return;
            var target=choices.Length==1 ? Array.Find(TierGear,x=>x.Id==choices[0]) : null;
            if (target==null || item.Quantity!=1 || item.SocketedGems.Count>target.MaxSockets ||
                (equipped.HasValue && target.Slot!=equipped.Value))
            {
                unresolved++;
                return;
            }
            item.ItemId=target.Id;
            converted++;
        }
        foreach (var item in inventory.Bag) Restore(item,null);
        foreach (var (slot,item) in inventory.Equipped) Restore(item,slot);
        return (converted,unresolved);
    }
}
