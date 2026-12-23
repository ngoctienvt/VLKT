using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.Wiki;

/// <summary>Điều cần biết về một nhánh để chọn đồ. Kind lấy từ chính các chiêu gây sát thương, không theo nhãn ghi trong sects.json.</summary>
public sealed record BranchProfile(SectDefinition Sect, SectBranchDef Branch, int B2, DamageKind Kind, bool UsesPoison, double SkillScale, IReadOnlyList<PotentialRule> Rules)
{
    public StatKey MainPotential => Kind == DamageKind.Physical ? StatKey.SucManh : StatKey.NoiCong;
}

/// <summary>Đồ gợi ý ở một mốc. Damage và Toughness là số so sánh nội bộ, chỉ dùng để tính tỉ lệ giữa hai lựa chọn.</summary>
public sealed record BuildPick(IReadOnlyList<int> Codes, double Damage, double Toughness);

/// <summary>
/// Chọn sáu món mạnh nhất cho một nhánh ở một mốc chuyển sinh, chấm bằng CombatStats.Compute và DamageCalculator đang chạy trong game.
/// Mốc so: cấp 100, tiềm năng chia đôi cho tiềm năng chính và Gân cốt, trang bị chưa cường hóa, chưa khảm, chưa uẩn linh.
/// Không tính tốc độ xuất chiêu, tỉ lệ phát động và hiệu ứng riêng của chiêu vì chúng tùy cách đánh.
/// </summary>
public sealed class BuildAdvisor
{
    public const int Level = 100, PointsPerLevel = 4, PointsPerRebirth = 240;
    private static readonly EquipSlot[] Slots = { EquipSlot.Weapon, EquipSlot.Helm, EquipSlot.Armor, EquipSlot.Pants, EquipSlot.Ring1, EquipSlot.Ring2 };

    private sealed record Piece(int Code, EquipSlot Slot, int ChuyenSinh, string SetId, List<StatModifier> Mods);

    private readonly ContentDatabase _db;
    private readonly BranchProfile _branch;
    private readonly List<Piece> _pieces;

    public BuildAdvisor(ContentDatabase db, GearCosts costs, BranchProfile branch)
    {
        _db = db;
        _branch = branch;
        _pieces = SectGear.TiersOf(branch.B2).SelectMany(t => t.Codes).Concat(GearFamilies.All.SelectMany(f => f.CodesFor(branch.B2))).Distinct()
            .Select(code => (code, item: costs.Item(code))).Where(x => x.item != null && Suits(x.item!, branch) && !costs.Unobtainable(x.code))
            .Select(x => new Piece(x.code, x.item!.Slot, x.item.ReqChuyenSinh, x.item.SetId ?? "", x.item.BaseModifiers)).ToList();
    }

    public static BranchProfile Profile(ContentDatabase db, GearCosts costs, SectDefinition s, SectBranchDef b)
    {
        int b2 = KinhMachCatalog.ResolveWc3SectIndex(s.Id, b.Id);
        var (kind, scale) = MainKind(db, s, b);
        bool poison = SectGear.TiersOf(b2).SelectMany(t => t.Codes).Select(costs.Item)
            .Any(i => i?.BaseModifiers.Any(m => m.Stat is StatKey.DocSat or StatKey.TiLeDocSatPct) == true);
        return new(s, b, b2, kind, poison, scale, b.PotentialRules.Count > 0 ? b.PotentialRules : s.PotentialRules);
    }

    /// <summary>Loại sát thương chiếm phần lớn hệ số của các chiêu chủ động, và hệ số trung bình của loại đó. Chưa có chiêu thì theo nhãn của nhánh.</summary>
    public static (DamageKind Kind, double Scale) MainKind(ContentDatabase db, SectDefinition s, SectBranchDef b)
    {
        // Hệ số 1 là giá trị mặc định của hiệu ứng không gây sát thương.
        var main = db.Skills.Values.Where(k => k.SectId == s.Id && k.Branch == b.Id && !k.IsPassive).SelectMany(k => k.Effects)
            .Where(e => e.StatScale > 1 && e.DamageKind != DamageKind.Poison)
            .GroupBy(e => e.DamageKind).OrderByDescending(g => g.Sum(e => e.StatScale)).FirstOrDefault();
        return main == null ? (b.PrimaryDamageKind, 1) : (main.Key, main.Average(e => e.StatScale));
    }

    /// <summary>Món nghiêng hẳn về loại sát thương nhánh không dùng, hoặc chỉ hơn ở độc sát mà nhánh không có độc, thì loại.</summary>
    public static bool Suits(ItemDefinition item, BranchProfile b)
    {
        bool phys = b.Kind == DamageKind.Physical;
        int own = 0, other = 0;
        foreach (var m in item.BaseModifiers)
            switch (m.Stat)
            {
                case StatKey.NgoaiCong or StatKey.TangStNgoaiPct or StatKey.SucManh: if (phys) own++; else other++; break;
                case StatKey.NoiKich or StatKey.TangStNoiPct or StatKey.NoiCong: if (phys) other++; else own++; break;
                case StatKey.DocSat or StatKey.TiLeDocSatPct when !b.UsesPoison: other++; break;
            }
        return other <= own;
    }

    /// <summary>Đồ tốt nhất mặc được ở mốc này. balanced: tích sát thương × độ trụ; không thì chỉ sát thương.</summary>
    public BuildPick Best(int chuyenSinh, bool balanced)
    {
        var bySlot = Slots.Select(s => _pieces.Where(p => p.Slot == s && p.ChuyenSinh <= chuyenSinh).ToArray()).ToArray();
        // Đi từng ô có thể kẹt vì chưa đủ món để bật thuộc tính bộ, nên thử lần lượt từ mỗi bộ ba món nón, áo, quần.
        var starts = bySlot.SelectMany(x => x).Where(p => p.SetId.Length > 0).GroupBy(p => p.SetId)
            .Where(g => g.Select(p => p.Slot).Distinct().Count() >= 3).OrderByDescending(g => g.Max(p => p.ChuyenSinh)).Take(4).Select(g => g.Key).Prepend("");
        Piece[]? best = null;
        double bestScore = double.MinValue;
        foreach (string set in starts)
        {
            var worn = bySlot.Select(c => c.LastOrDefault(p => set.Length > 0 && p.SetId == set) ?? c.LastOrDefault()).ToArray();
            double score = Climb(worn, bySlot, chuyenSinh, balanced);
            if (score > bestScore) { bestScore = score; best = worn.OfType<Piece>().ToArray(); }
        }
        var (damage, tough) = Rate(best!, chuyenSinh);
        return new(best!.Select(p => p.Code).ToList(), damage, tough);
    }

    private double Climb(Piece?[] worn, Piece[][] bySlot, int cs, bool balanced)
    {
        double score = Score(worn, cs, balanced);
        for (bool better = true; better;)
        {
            better = false;
            for (int i = 0; i < worn.Length; i++)
                foreach (var p in bySlot[i])
                {
                    var old = worn[i];
                    if (ReferenceEquals(p, old)) continue;
                    worn[i] = p;
                    double s = Score(worn, cs, balanced);
                    if (s > score * (1 + 1e-9)) { score = s; better = true; }
                    else worn[i] = old;
                }
        }
        return score;
    }

    private double Score(IEnumerable<Piece?> worn, int cs, bool balanced)
    {
        var (damage, tough) = Rate(worn.OfType<Piece>().ToArray(), cs);
        return balanced ? damage * tough : damage;
    }

    private (double Damage, double Toughness) Rate(Piece[] worn, int cs)
    {
        var mods = new List<StatModifier>(64);
        foreach (var p in worn) mods.AddRange(p.Mods);
        foreach (var g in worn.Where(p => p.SetId.Length > 0).GroupBy(p => p.SetId))
            if (_db.Sets.TryGetValue(g.Key, out var set))
                foreach (var (need, bonus) in set.PieceBonuses)
                    if (g.Count() >= need) mods.AddRange(bonus);
        int half = (PointsPerLevel * Level + PointsPerRebirth * cs) / 2;
        var potentials = new PotentialStats { GanCot = half };
        if (_branch.Kind == DamageKind.Physical) potentials.SucManh = half; else potentials.NoiCong = half;
        // Như anh hùng lúc tạo (CoopNetworkManager): 100 sinh lực, 100 chính xác, bạo kích ×1,5.
        var hero = CombatStats.Compute(new CombatStats { MaxHp = 100, ChinhXac = 100, StBaoKichPct = 1.5 }, potentials, mods, _branch.Rules, JassCombatCurves.StartingPotential);
        return (Damage(hero), hero.MaxHp / Taken(hero));
    }

    private static readonly CombatStats Target = new(), Foe = new() { NgoaiCong = 1000, NoiKich = 1000, StBaoKichPct = 1.5, BaoKich = 100 };

    private double Damage(CombatStats hero)
    {
        double hit = Expected(hero, Target, _branch.Kind, _branch.SkillScale) * (1 + 0.15 * hero.ProcDamageBonusPct);
        return _branch.UsesPoison ? hit + DamageCalculator.Calculate(hero, Target, DamageKind.Poison, 0, 1, false, 1, 1).FinalDamage : hit;
    }

    /// <summary>Sát thương phải nhận trung bình từ một kẻ địch đánh nửa nội nửa ngoại.</summary>
    private static double Taken(CombatStats hero)
        => (Expected(Foe, hero, DamageKind.Physical, 1) + Expected(Foe, hero, DamageKind.Internal, 1)) / 2;

    private static double Expected(CombatStats attacker, CombatStats defender, DamageKind kind, double scale)
    {
        double hit = DamageCalculator.Calculate(attacker, defender, kind, 0, scale, false, 1, 1).FinalDamage;
        double crit = JassCombatCurves.CritChancePct(JassCombatCurves.CritDelta(attacker, defender), attacker.CritCapBonus) / 100;
        return hit * (1 + crit * (JassCombatCurves.CritMultiplier(attacker.StBaoKichPct, defender.GiamStBaoKichPct) - 1));
    }
}
