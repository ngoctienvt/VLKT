using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>Một loại Cương Thi (Vek): bậc Thi Phù, máu (×10000), phòng ngoại/nội, sát thương, Trị Tà Linh cần có.</summary>
public sealed record CuongThiType(
    int Tier, string UnitId, string Name, double HpUnits, double NgoaiPhong, double NoiPhong, double Damage,
    int TaLinhRequired, int ThiPhuItem, string Glb, double ModelScale, double AttackRange, double AttackCooldown,
    double MoveSpeed, double CollisionRadius);

public static partial class CuongThiData
{
    public static CuongThiType? ByTier(int tier) => Types.FirstOrDefault(t => t.Tier == tier);
    public static CuongThiType? ByUnit(string unitId) => Types.FirstOrDefault(t => t.UnitId == unitId);
    public static CuongThiType? ByThiPhuItem(int jassItem) => Types.FirstOrDefault(t => t.ThiPhuItem == jassItem);
}

/// <summary>Thi thể nằm trên đất (Thi Phù gọi ra), chờ Ngự Thi Thuật hồi sinh.</summary>
public sealed class Corpse
{
    public string Id { get; init; } = "";
    public string OwnerId { get; init; } = "";
    public string UnitId { get; init; } = "";
    public string Name { get; init; } = "";
    public double X { get; init; }
    public double Z { get; init; }
    public double Remaining { get; set; }
}

/// <summary>Ngự Thi Thuật (zmO/zmm/zmB): hồi sinh thi thể của bản thân trong bán kính thành Cương Thi.</summary>
public sealed class RaiseCorpseDef
{
    /// <summary>Bán kính tìm thi thể quanh điểm thi triển (vtkaq: 200 wc3).</summary>
    public double Radius { get; set; } = 3.125;
    /// <summary>Hệ số chỉ số = StatBase + StatPerLevel × cấp chiêu (zmB: .9 + .1 × cấp).</summary>
    public double StatBase { get; set; } = 0.9;
    public double StatPerLevel { get; set; } = 0.1;
    public string PetKind { get; set; } = "cuong_thi";
}

/// <summary>Thi Bộc Thuật (tl467): thú của mình có máu ≤ MaxHpPct% thì nổ tại chỗ, gây (ScaleBase + ScalePerLevel × L) × công kích gốc
/// lên kẻ địch trong Radius, thú biến mất, và các effect sát thương còn lại của chiêu nhân ThenDamageMult.</summary>
public sealed class PetDetonateDef
{
    public string PetKind { get; set; } = "cuong_thi";
    public double MaxHpPct { get; set; } = 20;
    public double Radius { get; set; } = 250 / 64.0;
    public double ScaleBase { get; set; } = 7;
    public double ScalePerLevel { get; set; } = 3;
    public DamageKind DamageKind { get; set; } = DamageKind.Physical;
    public double ThenDamageMult { get; set; } = 2;
}

/// <summary>Trị Tà Linh (Vạn Độc Tâm Pháp): (Base + PerLevel × cấp) × Thân pháp.</summary>
public sealed class TaLinhDef
{
    public double Base { get; set; } = 5;
    public double PerLevel { get; set; } = 1;
}

/// <summary>Chỉ số bị động cộng cho thú triệu hồi của chủ (vd. Tạp Thi Tà Khí: Cương Thi miễn dịch .08 + .02L).</summary>
public sealed class PetModDef
{
    public string PetKind { get; set; } = "cuong_thi";
    public StatKey Stat { get; set; }
    public double Base { get; set; }
    public double PerLevel { get; set; }
}

public static class CuongThiRules
{
    /// <summary>Thời gian thi thể nằm lại (mặc định WC3: thịt 2s + xương 88s).</summary>
    public const double CorpseSeconds = 90;
    public const double HpUnit = 10000;

    public static double TaLinh(CombatEntity e)
    {
        double factor = 0;
        if (e.SkillCatalog == null) return 0;
        foreach (var (id, lv) in e.SkillLevels)
            if (lv > 0 && e.SkillCatalog.TryGetValue(id, out var sk) && sk.TaLinh is { } t) factor += t.Base + t.PerLevel * lv;
        return Math.Floor(factor * e.GetEffectiveStats().ThanPhapTotal);
    }

    /// <summary>Dựng thực thể Cương Thi theo zmB (chưa có mật tịch qo/qd ô 2, ô 6).</summary>
    public static CombatEntity Build(CuongThiType t, CombatEntity owner, int level, string id)
    {
        double k = 0.9 + 0.1 * level;
        var stats = new CombatStats
        {
            MaxHp = Math.Floor(t.HpUnits * HpUnit * k),
            NgoaiCong = Math.Floor(t.Damage * k),
            NgoaiPhong = t.NgoaiPhong * k,
            NoiPhong = t.NoiPhong * k,
            BaseAttackCooldown = t.AttackCooldown,
            TocChay = t.MoveSpeed,
        };
        return new CombatEntity
        {
            Id = id, Name = t.Name, UnitTypeId = t.UnitId, Team = owner.Team, OwnerId = owner.Id, IsSummon = true,
            PetKind = "cuong_thi", LifetimeRemaining = double.PositiveInfinity, Level = owner.Level,
            CollisionRadius = t.CollisionRadius, BaseStats = stats, CurrentHp = stats.MaxHp,
            X = owner.X, Z = owner.Z, FacingDeg = owner.FacingDeg,
        };
    }

    /// <summary>Cộng chỉ số bị động của chủ cho thú (PetMods của các kỹ năng chủ đã học).</summary>
    public static void ApplyOwnerPetMods(CombatEntity pet, CombatEntity owner)
    {
        if (owner.SkillCatalog == null) return;
        foreach (var (id, lv) in owner.SkillLevels)
        {
            if (lv <= 0 || !owner.SkillCatalog.TryGetValue(id, out var sk)) continue;
            foreach (var m in sk.PetMods.Where(m => m.PetKind == pet.PetKind))
                pet.ExternalModifiers.Add(new StatModifier($"pet_{id}", m.Stat, m.Base + m.PerLevel * lv));
        }
    }
}
