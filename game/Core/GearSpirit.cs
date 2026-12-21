using static VLKT.Core.StatKey;

namespace VLKT.Core;

// BV/OX are stored by armor slot, independently of enhancement and gems.
public sealed record GearSpirit(int Level, int Variant)
{
    public static (EquipSlot slot, int level) Decode(int id) => id switch
    {
        >= 250 and <= 255 => (EquipSlot.Helm, id - 249),
        >= 256 and <= 261 => (EquipSlot.Armor, id - 255),
        >= 262 and <= 267 => (EquipSlot.Pants, id - 261),
        _ => (EquipSlot.None, 0)
    };

    public static (bool used, string message) Apply(Inventory inv, int id, Random rng)
    {
        var (slot, level) = Decode(id);
        if (!inv.Equipped.ContainsKey(slot)) return (false, "Cần mặc trang bị tương ứng.");
        var current = inv.Spirits.GetValueOrDefault(slot) ?? new(0, 0);
        int variant = current.Variant;
        if (level == current.Level + 1)
        {
            if (rng.NextDouble() * 100 > 95 - 15 * current.Level)
                return (true, "Uẩn linh thất bại. Đã tiêu hao phù.");
            if (current.Level == 0) variant = rng.Next(1,5);
        }
        else if (level == current.Level)
        {
            // zfi tries up to 31 times to pick a different attribute.
            for (int i = 0; i <= 30 && variant == current.Variant; i++)
                variant = rng.Next(1, 3 + 2 * level);
        }
        else return (false, "Cần phù cùng cấp để đổi thuộc tính hoặc cao hơn một cấp để nâng.");
        var next = new GearSpirit(level, variant);
        inv.Spirits[slot] = next;
        return (true, $"Uẩn linh cấp {level}. " + string.Join(", ", next.Modifiers(slot).Select(StatLabels.Line)));
    }

    // zfz / zfL / zfH. Percentage arguments are expressed in percentage points.
    public List<StatModifier> Modifiers(EquipSlot slot)
    {
        int n = Level;
        var result = new List<StatModifier>();
        if (n is < 1 or > 6 || Variant < 1 || Variant > 2 + 2*n) return result;
        void Add(StatKey key, int value) => result.Add(new("spirit", key, value));
        void Pct(StatKey key, int value) => result.Add(new("spirit", key, value / 100d, true));
        int hp = 10+2*n, attack = 220+80*n;
        switch (slot)
        {
            case EquipSlot.Helm:
                StatKey[] stats = Variant switch
                {
                    1 or 7 => [SucManh], 2 or 8 => [NoiCong], 3 or 5 => [ThanPhap], 4 or 6 => [GanCot],
                    9 => [SucManh,GanCot], 10 => [NoiCong,GanCot], 11 => [SucManh,ThanPhap], 12 => [NoiCong,ThanPhap],
                    13 => [SucManh,ThanPhap,GanCot], _ => [NoiCong,ThanPhap,GanCot]
                };
                foreach (var key in stats) Add(key, (30-5*stats.Length)*n);
                if (Variant is >= 5 and <= 8) Add(PhongThuBaoKich,20*n);
                break;
            case EquipSlot.Armor:
                switch (Variant)
                {
                    case 1: Add(MaxHp,1500*n); break;
                    case 2: Add(MaxMp,600*n); break;
                    case 3: Add(NgoaiPhong,8+4*n); break;
                    case 4: Add(NoiPhong,8+4*n); break;
                    case 5: Pct(MaxHpPct,hp); Pct(HpRegenPct,7*n); break;
                    case 6: Pct(MaxMpPct,hp); Pct(MpRegenPct,7*n); break;
                    case 7: Pct(MaxHpPct,hp); Pct(GiamStBaoKichPct,hp); break;
                    case 8: Pct(MaxMpPct,hp); Pct(GiamStBaoKichPct,hp); break;
                    case 9: Add(NgoaiPhong,4+4*n); Add(NoiPhong,4+4*n); break;
                    case 10: Pct(MaxHpPct,hp); Pct(HieuLucThuocPct,7*n); break;
                    case 11: Pct(ControlDurationReducePct,5*n); break;
                    case 12: Add(PhongThuBaoKich,20*n); Pct(GiamStBaoKichPct,hp); break;
                    case 13: Pct(TangStNgoaiPct,12+4*n); Pct(TakeExtraNgoaiPct,6+2*n); break;
                    case 14: Pct(TangStNoiPct,12+4*n); Pct(TakeExtraNoiPct,6+2*n); break;
                }
                break;
            case EquipSlot.Pants:
                switch (Variant)
                {
                    case 1: Add(NeTranh,100+60*n); break;
                    case 2: Add(ChinhXac,100+60*n); break;
                    case 3: Add(TocDanh,20+6*n); break;
                    case 4: Pct(TocDoXuatChieuPct,12+4*n); break;
                    case 5: Add(NgoaiCong,attack); break;
                    case 6: Add(NoiKich,attack); break;
                    case 7: Pct(TiLeDocSatPct,12+3*n); break;
                    case 8: Add(BaoKich,18*n); break;
                    case 9: Add(NgoaiCong,attack); Add(BaoKich,16*n); break;
                    case 10: Add(NoiKich,attack); Add(BaoKich,16*n); break;
                    case 11: Add(BaoKich,18*n); Pct(StBaoKichPct,12+3*n); break;
                    case 12: Pct(TangStNgoaiPct,12+3*n); Pct(TangStNoiPct,12+3*n); Pct(ChinhXacPct,12+2*n); break;
                    case 13: Add(NgoaiCong,attack); Pct(TangStNgoaiPct,12+2*n); break;
                    case 14: Add(NoiKich,attack); Pct(TangStNoiPct,12+2*n); break;
                }
                break;
        }
        return result;
    }
}
