namespace VLKT.Core;

public sealed record GearPool(int Tier, int Category, int Branch, int First, int Count);

public sealed partial record SandboxData
{
    private void RegisterCraftGear(ContentDatabase db)
    {
        if (CraftedGear is not { Length: 844 } || GearPools is not { Length: 220 })
            throw new InvalidDataException("Incomplete equipment crafting catalog");
        var seen = new HashSet<(int,int,int)>();
        var outputs = new HashSet<string>();
        foreach (var gear in CraftedGear)
            if (gear.BaseModifiers.Count < 3 || string.IsNullOrWhiteSpace(gear.Name) || !db.Items.TryAdd(gear.Id,gear))
                throw new InvalidDataException($"Invalid crafted gear {gear.Id}");
        foreach (var pool in GearPools)
        {
            if (pool.Tier is < 1 or > 10 || pool.Category is < 1 or > 4 || pool.Count is < 3 or > 7 ||
                (pool.Category==1 ? pool.Branch is < 1 or > 19 : pool.Branch!=0) || !seen.Add((pool.Tier,pool.Category,pool.Branch)))
                throw new InvalidDataException($"Invalid pool {pool}");
            var slot = pool.Category switch { 1=>EquipSlot.Weapon, 2=>EquipSlot.Helm, 3=>EquipSlot.Armor, _=>EquipSlot.Pants };
            for(int i=0;i<pool.Count;i++)
            {
                string id=$"map_equip_{pool.First+i}";
                if (!db.Items.TryGetValue(id,out var gear) || gear.Slot!=slot) throw new InvalidDataException(id);
                outputs.Add(id);
            }
        }
        if (!outputs.SetEquals(CraftedGear.Select(x=>x.Id))) throw new InvalidDataException("Unreachable crafted gear");
    }

    public bool TryCraftGear(ProgressionState p, Inventory inv, CombatEntity owner, int tier, int category, Random rng, out string msg)
    {
        if (tier is < 1 or > 10 || category is < 1 or > 4)
        { msg="Công thức không hợp lệ."; return false; }
        int branch=category==1 ? KinhMachCatalog.ResolveWc3SectIndex(owner.SectId,owner.Branch) : 0;
        var pool=GearPools.Single(x=>x.Tier==tier && x.Category==category && x.Branch==branch);
        var stock=p.CraftResources;
        string a=category==1?$"Eitn:{tier}":$"Hz6S:{tier}", b=category==1?$"KW7k:{tier}":$"D2NK:{tier}";
        if (stock.GetValueOrDefault(a)<3 || stock.GetValueOrDefault(b)<3)
        { msg="Thiếu nguyên liệu chế tạo."; return false; }
        if (inv.Bag.Count>=inv.MaxBagSlots) { msg="Cần một ô trống trong hành trang."; return false; }
        string id=$"map_equip_{pool.First+rng.Next(pool.Count)}";
        var gear=CraftedGear.Single(x=>x.Id==id);
        if (!inv.AddItem(id,1,false)) { msg="Không thể nhận trang bị."; return false; }
        stock[a]-=3;
        stock[b]-=3;
        msg=$"Đã chế tạo {gear.Name}.";
        return true;
    }
}
