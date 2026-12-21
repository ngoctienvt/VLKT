using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core.AutoPlay;

/// <summary>
/// Giai đoạn 3: Quản lý tài nguyên phái (Nộ khí / Tụ khí, giữ nộ cho chiêu mạnh, cảnh báo vật phẩm tiêu hao).
/// </summary>
public static class AutoResourceRules
{
    public static int NetNoKhiCost(SkillDefinition sk) => Math.Max(0, sk.NoKhiCost - sk.NoKhiGain);

    public static bool IsNoKhiBuilder(SkillDefinition sk)
        => !sk.IsPassive && sk.NoKhiCost == 0 && (sk.NoKhiGain > 0 || sk.Cast?.NoKhiTickSeconds > 0);

    public static bool IsNoKhiSpender(SkillDefinition sk)
        => !sk.IsPassive && sk.NoKhiCost > 0;

    /// <summary>
    /// Kiểm tra điều kiện "giữ nộ" và chọn chiêu tích/xả nộ phù hợp.
    /// Trả về danh sách chiêu xả bị khóa tạm thời (để không xả mất nộ đang giữ) qua out param.
    /// </summary>
    public static AutoIntent? DecideNoKhi(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        AutoEntityInfo target,
        out HashSet<string> blockedSpenders,
        out string warningKey,
        out string warningMsg)
    {
        blockedSpenders = new HashSet<string>();
        warningKey = "";
        warningMsg = "";
        if (!target.IsAlive) return null;

        var self = snap.Self;
        var builders = new List<SkillDefinition>();
        var spenders = new List<SkillDefinition>();

        for (int i = 0; i < snap.BranchSkills.Count; i++)
        {
            var sk = snap.BranchSkills[i];
            if (self.SkillLevels.GetValueOrDefault(sk.Id, 0) <= 0) continue;
            if (IsNoKhiBuilder(sk)) builders.Add(sk);
            if (IsNoKhiSpender(sk)) spenders.Add(sk);
        }

        if (builders.Count == 0 && spenders.Count == 0)
            return null;

        // 1. Luật "Giữ nộ" (ví dụ Thánh Chiến giữ 10 ô cho Càn Khôn Đại Na Di khi gặp boss/tinh anh)
        if (config.HoldNoKhiForBoss && preset?.HoldResource is { Skill.Length: > 0 } hold)
        {
            bool condMet = hold.When.ToLowerInvariant() switch
            {
                "always" => true,
                "boss" => target.IsBoss,
                "elite" => target.IsBoss || target.IsElite,
                _ => false
            };

            var heldSkill = snap.BranchSkills.FirstOrDefault(s => s.Id == hold.Skill);
            if (condMet && heldSkill != null
                && self.SkillLevels.GetValueOrDefault(heldSkill.Id, 0) > 0
                && !config.IsSkillDisabled(heldSkill.Id)
                && self.SkillCooldowns.GetValueOrDefault(heldSkill.Id, 0) <= 1e-9)
            {
                if (self.NoKhi >= heldSkill.NoKhiCost)
                {
                    bool needRange = heldSkill.Cast?.Targeting != SkillTargeting.Self;
                    if (AutoCastGate.Check(heldSkill, snap, config, target, checkRange: needRange, out var wk, out var wm) == CastGateResult.Ready)
                        return AutoIntent.CastSkill(heldSkill.Id, target.Id, target.X, target.Z, $"Xả nộ giữ ({heldSkill.Name})");
                    if (wk.Length > 0) { warningKey = wk; warningMsg = wm; }
                }
                else
                {
                    // Chưa đủ nộ -> chặn mọi chiêu xả có NetNoKhiCost > 0 (vẫn cho phép chiêu hoàn nộ 100% như Dương Viêm Bạo nếu đủ nộ)
                    foreach (var sp in spenders)
                        if (sp.Id != heldSkill.Id && NetNoKhiCost(sp) > 0)
                            blockedSpenders.Add(sp.Id);

                    // Ưu tiên chiêu hoàn nộ 100% trước nếu sẵn sàng, rồi tới chiêu tích nộ
                    foreach (var sp in spenders)
                    {
                        if (sp.Id == heldSkill.Id || NetNoKhiCost(sp) > 0) continue;
                        if (AutoCastGate.Check(sp, snap, config, target, checkRange: true, out _, out _) == CastGateResult.Ready)
                            return AutoIntent.CastSkill(sp.Id, target.Id, target.X, target.Z, $"Xả hoàn nộ ({sp.Name}, giữ nộ cho {heldSkill.Name})");
                    }

                    var buildIntent = TryCastBestBuilder(builders, snap, config, target, $"Tích nộ cho {heldSkill.Name}");
                    if (buildIntent != null) return buildIntent;
                }
            }
        }

        // 2. Nếu nộ < chi phí nhỏ nhất của các chiêu xả -> ưu tiên chiêu tích nộ
        if (spenders.Count > 0 && builders.Count > 0)
        {
            int minSpenderCost = spenders.Min(s => s.NoKhiCost);
            if (self.NoKhi < minSpenderCost)
            {
                var buildIntent = TryCastBestBuilder(builders, snap, config, target, $"Tích nộ ({self.NoKhi}/{minSpenderCost})");
                if (buildIntent != null) return buildIntent;
            }
        }

        return null;
    }

    public static AutoIntent? TryCastBestBuilder(
        IReadOnlyList<SkillDefinition> builders,
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoEntityInfo target,
        string reasonPrefix)
    {
        foreach (var b in builders.OrderByDescending(s => s.NoKhiGain).ThenBy(s => s.Cooldown))
        {
            bool needRange = b.Cast?.Targeting != SkillTargeting.Self;
            if (AutoCastGate.Check(b, snap, config, target, checkRange: needRange, out _, out _) == CastGateResult.Ready)
                return AutoIntent.CastSkill(b.Id, target.Id, target.X, target.Z, $"{reasonPrefix}: {b.Name}");
        }
        return null;
    }

    public static void CheckLowItemWarnings(
        AutoPlaySnapshot snap,
        AutoPlayConfig config,
        AutoBranchPreset? preset,
        out string warningKey,
        out string warningMsg)
    {
        warningKey = "";
        warningMsg = "";
        var thresholds = config.ItemWarnThresholds.Count > 0 ? config.ItemWarnThresholds : preset?.ItemWarn;
        if (thresholds == null || thresholds.Count == 0) return;

        foreach (var (itemId, minQty) in thresholds)
        {
            if (minQty <= 0) continue;
            int have = snap.CountBagItem(itemId);
            if (have < minQty)
            {
                warningKey = "low_item_" + itemId;
                warningMsg = $"Auto: vật phẩm {itemId} còn ít ({have}/{minQty}).";
                return;
            }
        }
    }
}
