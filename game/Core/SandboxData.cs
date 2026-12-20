namespace VLKT.Core;

public sealed record MapItemLink(int ItemId, string Name, string? RuntimeId);
public sealed record JournalStep(int Step, string Title, string Description);
public sealed record MapJournal(int Id, string Title, int Level, int Cs, string? Npc, string? Location, int Line, JournalStep[] Steps);
public sealed record RewardResolution(string Status, int[] CandidateIds);
public sealed record MapGrant(int Line, string Function, string ItemIdExpression, string QuantityExpression, RewardResolution ItemResolution);
public sealed record WorldItemSite(int Line, string Function, string ItemCodeExpression, string XExpression, string YExpression);
public sealed partial record SandboxData(int Version, RecoveryRate[] Recovery, Dictionary<string,string> MaterialNames, ItemDefinition[] CraftedGear, GearPool[] GearPools, Dictionary<string,string[]> LegacyGear, ItemDefinition[] TierGear, ItemDefinition[] AssassinWeapons, ItemDefinition[] ThaiHu, ItemDefinition[] Rings, PotionRule[] Potions, Dictionary<string, int> StealItems, ItemDefinition[] Additions, Dictionary<string, MobCatalogEntry> Units, NpcCatalogData Npc,
    MapItemLink[] Links, MapJournal[] Quests, MapGrant[] Grants, WorldItemSite[] WorldItems)
{
    public void Apply(ContentDatabase db)
    {
        if (Version != 8 || Recovery is not { Length: 19 } || Recovery.Any(r=>r is null || r.Hp<=0 || r.Mp<=0 || r.Hp+r.Mp!=1) || ThaiHu is not { Length: 6 } || Npc.ShopSlots.Values.Count(s => s.KimXa != null) != 21 || Rings.Length != 9 || Potions.Length != 20 || Units.Count != 358 || Links.Length != 501 || Npc.ShopSlots.Count != 753 ||
            Quests.Length != 19 || Grants.Length != 216 || WorldItems.Length != 10)
            throw new InvalidDataException("Unsupported or incomplete sandbox data");
        var ids = Links.ToDictionary(i => i.ItemId);
        if (StealItems.Count != 64 || StealItems.Any(x => !Units.ContainsKey(x.Key) || !ids.ContainsKey(x.Value)))
            throw new InvalidDataException("Invalid cX/VmP item references");
        var runtimeIds = Links.Select(i => i.RuntimeId).ToHashSet();
        if (runtimeIds.Contains(null) || runtimeIds.Count != Links.Length)
            throw new InvalidDataException("Map item identities must be unique");
        if (AssassinWeapons is not { Length: 18 }) throw new InvalidDataException("Missing assassin weapons");
        for (int i=0;i<AssassinWeapons.Length;i++)
        {
            var weapon=AssassinWeapons[i];
            if (weapon.Id!=$"map_equip_{4901+i}" || weapon.Slot!=EquipSlot.Weapon || weapon.BaseModifiers.Count!=5 || !db.Items.TryAdd(weapon.Id,weapon))
                throw new InvalidDataException($"Invalid assassin weapon {weapon.Id}");
        }
        RegisterCraftGear(db);
        if (TierGear is not { Length: 163 }) throw new InvalidDataException("Missing tier gear");
        foreach (var gear in TierGear)
            if (gear.Slot==EquipSlot.None || !db.Items.TryAdd(gear.Id,gear))
                throw new InvalidDataException($"Invalid tier gear {gear.Id}");
        foreach (var item in Additions)
            if (!runtimeIds.Contains(item.Id) || string.IsNullOrWhiteSpace(item.Name) || !db.Items.TryAdd(item.Id, item))
                throw new InvalidDataException($"Invalid map item {item.Id}");
        foreach (var link in Links)
            if (link.RuntimeId != null && !db.Items.ContainsKey(link.RuntimeId))
                throw new InvalidDataException($"Unknown item {link.RuntimeId}");
        for (int i=0;i<ThaiHu.Length;i++)
        {
            var item=ThaiHu[i];
            if (item.Id!=Npc.GetShopSlot(83+i)?.OutputItemId || !db.Items.ContainsKey(item.Id) ||
                item.Slot!=(i<3 ? EquipSlot.Ring1 : EquipSlot.Ring2))
                throw new InvalidDataException("Invalid Thai Hu equipment");
            db.Items[item.Id]=item;
        }
        var ringIds = Rings.Select(x => x.Id).ToHashSet();
        if (ringIds.Count != 9 || Rings.Any(x => x.Slot != EquipSlot.Ring1 || x.MaxSockets != 2))
            throw new InvalidDataException("Invalid ring variants");
        foreach (var ring in Rings) db.Items[ring.Id] = ring;
        foreach (var potion in Potions)
        {
            var def = db.Items[potion.Id];
            if (def.Potion != null || potion.Amount <= 0 || potion.Level < 1 || potion.Cs < 0)
                throw new InvalidDataException($"Invalid potion at Ve4:{potion.Line}");
            def.Potion = potion;
            def.IsConsumable = true;
            def.Name = potion.Name;
            def.ReqLevel = potion.Level;
            def.ReqChuyenSinh = potion.Cs;
            def.RestoreHp = potion.Hp ? potion.Amount : 0;
            def.RestoreMp = potion.Hp ? 0 : potion.Amount;
            def.Description = $"Hồi {potion.Amount} {(potion.Hp ? "sinh lực" : "nội lực")}/giây trong 10 giây. Giãn cách 15 giây.";
        }
        foreach (var grant in Grants)
            if (grant.ItemResolution.CandidateIds.Any(id => !ids.ContainsKey(id)) ||
                (grant.ItemResolution.Status == "dynamic_item_expression") != (grant.ItemResolution.CandidateIds.Length == 0))
                throw new InvalidDataException($"Invalid grant at {grant.Line}");
        foreach (var (id, unit) in Units)
            if (unit.UnitId != id || unit.MaxHp <= 0 || (!unit.IsStaticDummy && !db.DropTables.ContainsKey(unit.DropTableId)))
                throw new InvalidDataException($"Invalid map unit {id}");
        foreach (var mob in db.Mobs.Values)
        {
            if (mob.RawUnitId == null) continue;
            var unit = Units[mob.RawUnitId];
            mob.Name = unit.Name;
            mob.Level = unit.Level;
            mob.IsBoss = unit.IsBoss;
            mob.MaxHp = unit.MaxHp;
            mob.Attack = unit.Attack;
            mob.Defense = unit.NgoaiPhong;
            mob.TierChuyenSinh = unit.ChuyenSinh;
            mob.ExpReward = unit.ExpReward;
            mob.DropTableId = unit.DropTableId;
        }
    }
}
