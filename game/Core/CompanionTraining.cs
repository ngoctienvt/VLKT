namespace VLKT.Core;

public sealed class CompanionTraining
{
    public CompanionEssence? Active { get; set; }
    public int Level { get; set; }
    public int Spirit { get; set; }
    public int Attribute { get; set; }
    public List<int> Skills { get; set; } = new();
    public int Power => Active == null ? 0 : 400 * Level + 300 * Skills.Count;

    private static readonly StatKey[] Keys = [StatKey.SucManh,StatKey.GanCot,StatKey.NoiCong,StatKey.ThanPhap];

    /// <summary>S85: từ cấp 2 thu thập nhanh hơn 0,7 giây (20% của 3,5 giây) khi đang xuất chiến.</summary>
    public const double GatherCut = .7;
    public double GatherCutSeconds => Active != null && Level >= 2 ? GatherCut : 0;
    /// <summary>zcs: số kỹ năng cao cấp học được theo tư chất.</summary>
    public static int AdvancedSkillCap(int aptitude) => aptitude switch { >= 90 => 6, >= 70 => 5, >= 50 => 4, >= 40 => 3, >= 30 => 2, _ => 1 };
    /// <summary>Số ô kỹ năng đang mở: cấp 4 mở ô đầu, cấp 9 đủ 6 ô.</summary>
    public int SkillSlots => Math.Clamp(Level - 3, 0, 6);

    public string Deploy(List<CompanionEssence> bag, int slot)
    {
        if (Active != null) return "Cần thu hồi Đồng Hành đang xuất chiến trước.";
        if (slot < 0 || slot >= bag.Count || bag[slot].Type is < 1 or > 23) return "Không tìm thấy Chân Nguyên.";
        Active = bag[slot];
        bag.RemoveAt(slot);
        Level = Math.Max(1, Level);
        Attribute = CompanionSpecies.Get(Active.Type)!.Attribute;
        return $"{CompanionSpecies.Get(Active.Type)!.Name} xuất chiến: cấp {Level}, tư chất {Active.Aptitude}/120, linh lực {Spirit}.";
    }

    public string Recall(List<CompanionEssence> bag)
    {
        if (Active == null) return "Chưa xuất chiến.";
        if (Skills.Count != 0) return "Cần xóa hết kỹ năng Đồng Hành đang lĩnh ngộ trước.";
        if (bag.Count >= 4) return "Đã đủ 4 Chân Nguyên, cần giải tán bớt 1.";
        bag.Add(Active);
        Active = null;
        return "Đã thu hồi Đồng Hành về Chân Nguyên.";
    }

    /// <summary>zcQ: giải tán một Chân Nguyên trong 4 ô.</summary>
    public static string Dissolve(List<CompanionEssence> bag, int slot)
    {
        if (slot < 0 || slot >= bag.Count) return "Không tìm thấy Chân Nguyên.";
        string name = CompanionSpecies.Get(bag[slot].Type)?.Name ?? "Chân Nguyên";
        bag.RemoveAt(slot);
        return $"Đã giải tán {name}.";
    }

    /// <summary>zf1: xóa một kỹ năng đang lĩnh ngộ và trả lại sách kỹ năng đó.</summary>
    public string Forget(RepeatableQuestEnv env, int index)
    {
        if (index < 0 || index >= Skills.Count) return "Ô này chưa có kỹ năng.";
        int skill = Skills[index];
        if (!env.GiveItem(CompanionSpecies.FirstSkillBook + skill - 1)) return "Không trả lại được sách kỹ năng.";
        Skills.RemoveAt(index);
        return $"Đã xóa {CompanionSpecies.Skills[skill - 1].Name}, sách kỹ năng trả về hành trang.";
    }

    private (long Silver, long Energy, int Fruits) AdvanceCost => ((Level+1)*(Level+1)*11000L, Level*Level*15000L, 1 + Level/2);

    /// <summary>Dòng trạng thái dưới lựa chọn "Tiến Cấp Đồng Hành": cấp hiện tại và chi phí lên cấp kế.</summary>
    public string AdvanceStatus()
    {
        if (Active == null) return "Chưa có Đồng Hành xuất chiến.";
        if (Level >= 9) return "Đồng Hành đã đạt cấp tối đa.";
        var (silver, energy, fruits) = AdvanceCost;
        return $"Cấp {Level} lên {Level + 1}: {silver:N0} bạc, {energy:N0} chân khí, {fruits} Tiên Linh Quả, linh lực {Spirit:N0}/{Level * 1000:N0}.";
    }

    public string Advance(RepeatableQuestEnv env)
    {
        if (Active == null) return "Cần Đồng Hành đang xuất chiến.";
        if (Level is < 1 or >= 9) return "Đồng Hành đã đạt cấp tối đa.";
        var (silver, energy, fruits) = AdvanceCost;
        if (Spirit < Level*1000) return $"Cần {Level*1000} linh lực, hiện có {Spirit}.";
        if (env.Prog.ChanKhi < energy || env.CountItem(135) < fruits || !env.SpendBac(silver))
            return $"Cần {silver:N0} bạc, {energy:N0} chân khí và {fruits} Tiên Linh Quả.";
        if (!env.Inv.TryConsume(env.ResolveItem(135)!, fruits)) throw new InvalidOperationException("Missing Tiên Linh Quả");
        env.Prog.ChanKhi -= energy;
        Spirit -= Level*1000;
        Level++;
        return $"Đồng Hành tăng lên cấp {Level}.";
    }

    public static bool Handles(int id) => id is 191 or >= 105 and <= 118 or >= 246 and <= 249;
    public (bool used, string message) Use(int id)
    {
        if (Active == null) return (false, "Cần Đồng Hành đang xuất chiến.");
        if (id == 191)
        {
            if (Level >= 9) return (false, "Đồng Hành đã đạt cấp tối đa.");
            Spirit += 300;
            return (true, $"Linh lực +300, hiện có {Spirit}.");
        }
        if (id is >= 246 and <= 249)
        {
            if (Attribute == id-245) return (false,"Đồng Hành đang có căn cốt này.");
            Attribute = id-245;
            return (true, "Đã thay đổi căn cốt Đồng Hành.");
        }
        int skill = id - 104;
        if (skill is < 1 or > 14 || Skills.Count >= Level-3) return (false,"Không còn ô kỹ năng Đồng Hành.");
        if (Skills.Contains(skill)) return (false,"Đã học kỹ năng này.");
        int cap = AdvancedSkillCap(Active.Aptitude);
        if (skill >= 8 && Skills.Count(x => x >= 8) >= cap) return (false, $"Tư chất chỉ cho phép {cap} kỹ năng cao cấp.");
        Skills.Add(skill);
        return (true, $"Đồng Hành đã lĩnh ngộ {CompanionSpecies.Skills[skill - 1].Name}.");
    }

    public List<StatModifier> Modifiers()
    {
        var mods = new List<StatModifier>();
        if (Active == null || Attribute is < 1 or > 4) return mods;
        void Add(StatKey key, double value) => mods.Add(new("companion",key,value));
        Add(Keys[Attribute-1], Active.Aptitude + (15 + Active.Aptitude/10)*Level);
        Add(StatKey.ExpBonusPct,.2);
        if (Level >= 3) foreach (var key in Keys) Add(key,40);
        foreach (int skill in Skills)
        {
            switch (skill)
            {
                case 1: Add(StatKey.TangStNgoaiPct,.15); Add(StatKey.TangStNoiPct,.15); break;
                case 2: Add(StatKey.TocDoXuatChieuPct,.1); break;
                case 3: foreach (var key in Keys) Add(key,40); break;
                case 4: Add(StatKey.MaxHpPct,.2); Add(StatKey.MaxMpPct,.2); break;
                case 5: Add(StatKey.NoiPhong,20); Add(StatKey.NgoaiPhong,20); break;
                case 6: Add(StatKey.NoiKich,200); Add(StatKey.NgoaiCong,200); break;
                case 7: Add(StatKey.DocSat,2000); break;
                case 8: Add(StatKey.MienDichPct,.1); break;
                case 9: Add(StatKey.TiLeDocSatPct,.15); break;
                case 10: Add(StatKey.TiLePhatDongPhuPct,.1); break;
                case 11: Add(StatKey.BaoKich,150); break;
                case 12: Add(StatKey.StBaoKichPct,.3); break;
                case 13: Add(StatKey.PhaDichPct,.2); break;
                case 14: Add(StatKey.VoCuPct,.2); break;
            }
        }
        return mods;
    }
}
