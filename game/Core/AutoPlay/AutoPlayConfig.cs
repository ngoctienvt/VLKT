using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

public enum AutoPlayTier
{
    Off = 0,
    Survival = 1,
    Combat = 2,
    Afk = 3
}

public enum PotionPickMode
{
    Strongest = 0,
    Economical = 1
}

public enum ReserveSkillMode
{
    Auto = 0,
    BossOnly = 1,
    Manual = 2
}

/// <summary>
/// Cấu hình Auto riêng cho từng nhân vật (lưu trong CharacterSaveData).
/// Không dùng giá trị null để tương thích kiểm tra PersonalSave.
/// </summary>
public sealed class AutoPlayConfig
{
    public AutoPlayTier Tier { get; set; } = AutoPlayTier.Off;

    // Giai đoạn 1: Sinh tồn
    public double HpPotionThresholdPct { get; set; } = 65.0;
    public double MpPotionThresholdPct { get; set; } = 40.0;
    public double EmergencyHpThresholdPct { get; set; } = 30.0;
    public PotionPickMode PotionMode { get; set; } = PotionPickMode.Strongest;

    // Giai đoạn 2: Xoay vòng và để dành
    public List<string> DisabledSkillIds { get; set; } = new();
    public Dictionary<string, ReserveSkillMode> ReserveModes { get; set; } = new();
    public List<string> SkillPriorityOrder { get; set; } = new();
    public int BurstAoeThreshold { get; set; } = 4;
    public int AoeSkillThreshold { get; set; } = 3;

    // Giai đoạn 3: Tài nguyên, chuỗi chiêu, mật tịch giang hồ
    public bool HoldNoKhiForBoss { get; set; } = true;
    public int ComboMinNoKhi { get; set; } = 0;
    public bool EnableLangBaAuto { get; set; } = false;
    public Dictionary<string, int> ItemWarnThresholds { get; set; } = new();

    // Giai đoạn 4: Treo máy
    public double AnchorRadiusMeters { get; set; } = 20.0;
    public bool AvoidElites { get; set; } = false;
    public int MaxLevelDiffAbove { get; set; } = 10;
    public bool AutoPickupLoot { get; set; } = true;
    public bool UseMobilityInAfk { get; set; } = true;

    // Giai đoạn 6: Hỗ trợ đồng đội
    public bool EnablePartySupport { get; set; } = true;
    public double AllyHealThresholdPct { get; set; } = 60.0;

    public bool IsSkillDisabled(string skillId) => DisabledSkillIds.Contains(skillId);

    public void SetSkillDisabled(string skillId, bool disabled)
    {
        if (disabled)
        {
            if (!DisabledSkillIds.Contains(skillId)) DisabledSkillIds.Add(skillId);
        }
        else
        {
            DisabledSkillIds.RemoveAll(id => id == skillId);
        }
    }

    public ReserveSkillMode GetReserveMode(string skillId) =>
        ReserveModes.TryGetValue(skillId, out var mode) ? mode : ReserveSkillMode.Auto;

    public void Normalize()
    {
        DisabledSkillIds ??= new();
        ReserveModes ??= new();
        SkillPriorityOrder ??= new();
        ItemWarnThresholds ??= new();
        HpPotionThresholdPct = Math.Clamp(HpPotionThresholdPct, 5.0, 99.0);
        MpPotionThresholdPct = Math.Clamp(MpPotionThresholdPct, 5.0, 99.0);
        EmergencyHpThresholdPct = Math.Clamp(EmergencyHpThresholdPct, 5.0, 90.0);
        BurstAoeThreshold = Math.Clamp(BurstAoeThreshold, 1, 20);
        AoeSkillThreshold = Math.Clamp(AoeSkillThreshold, 1, 20);
        AnchorRadiusMeters = Math.Clamp(AnchorRadiusMeters, 5.0, 80.0);
        MaxLevelDiffAbove = Math.Clamp(MaxLevelDiffAbove, 1, 100);
        AllyHealThresholdPct = Math.Clamp(AllyHealThresholdPct, 10.0, 95.0);
    }

    public AutoPlayConfig Clone() => new()
    {
        Tier = Tier,
        HpPotionThresholdPct = HpPotionThresholdPct,
        MpPotionThresholdPct = MpPotionThresholdPct,
        EmergencyHpThresholdPct = EmergencyHpThresholdPct,
        PotionMode = PotionMode,
        DisabledSkillIds = new List<string>(DisabledSkillIds),
        ReserveModes = new Dictionary<string, ReserveSkillMode>(ReserveModes),
        SkillPriorityOrder = new List<string>(SkillPriorityOrder),
        BurstAoeThreshold = BurstAoeThreshold,
        AoeSkillThreshold = AoeSkillThreshold,
        HoldNoKhiForBoss = HoldNoKhiForBoss,
        ComboMinNoKhi = ComboMinNoKhi,
        EnableLangBaAuto = EnableLangBaAuto,
        ItemWarnThresholds = new Dictionary<string, int>(ItemWarnThresholds),
        AnchorRadiusMeters = AnchorRadiusMeters,
        AvoidElites = AvoidElites,
        MaxLevelDiffAbove = MaxLevelDiffAbove,
        AutoPickupLoot = AutoPickupLoot,
        UseMobilityInAfk = UseMobilityInAfk,
        EnablePartySupport = EnablePartySupport,
        AllyHealThresholdPct = AllyHealThresholdPct,
    };

    public void ApplyPresetDefaults(AutoBranchPreset? preset)
    {
        DisabledSkillIds.Clear();
        ReserveModes.Clear();
        SkillPriorityOrder.Clear();
        ItemWarnThresholds.Clear();
        HoldNoKhiForBoss = true;
        ComboMinNoKhi = 0;
        EnableLangBaAuto = false;
        if (preset == null) return;
        if (preset.Priority.Count > 0)
            SkillPriorityOrder.AddRange(preset.Priority);
        foreach (var (itemId, threshold) in preset.ItemWarn)
            ItemWarnThresholds[itemId] = threshold;
    }
}
