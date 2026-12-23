using System;
using System.Collections.Generic;
using System.Globalization;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Tên hiển thị của nguồn sát thương và cách viết số trong bảng DPS boss.</summary>
public static class DamageSourceLabels
{
    public const string Legend = "Xanh lá: có lợi, khắc boss. Xám: trung tính. Đỏ: bất lợi, bị khắc.";
    public const string MechanicName = "Cơ chế phụ bản";
    private static readonly CultureInfo Vi = new("vi-VN");

    public static string Name(ContentDatabase content, DamageTag tag)
    {
        string name = tag.Origin switch
        {
            DamageOrigin.BasicAttack => "Đánh thường",
            DamageOrigin.JianghuTome => "Mật Tịch Giang Hồ",
            DamageOrigin.Companion => "Hiệp Khách",
            DamageOrigin.Reflect => "Phản đòn",
            DamageOrigin.Mechanic => MechanicName,
            DamageOrigin.Pet => PetSource(content, tag),
            _ => SkillName(content, tag),
        };
        return name + (tag.IsDot ? " (độc)" : "") + (tag.IsHpLoss ? " (trừ % sinh lực)" : "");
    }

    private static string SkillName(ContentDatabase content, DamageTag tag) =>
        content.Skills.GetValueOrDefault(tag.SkillId)?.Name ?? (tag.Name.Length > 0 ? tag.Name : tag.SkillId.Length > 0 ? tag.SkillId : "Khác");

    private static string PetSource(ContentDatabase content, DamageTag tag)
    {
        string pet = CuongThiData.ByUnit(tag.PetUnit)?.Name ?? "Thú triệu hồi";
        if (tag.IsDot) return pet;
        return tag.SkillId switch
        {
            "" => $"{pet}: đòn đánh",
            CombatWorld.PetAttackSkillId => $"{pet}: tuyệt kỹ",
            CombatWorld.PetAuraSkillId => $"{pet}: hào quang độc",
            _ => $"{pet}: {SkillName(content, tag)}",
        };
    }

    /// <summary>Icon của nguồn sát thương: icon thật của kỹ năng hoặc phổ mật tịch, còn lại dùng icon hợp nghĩa có sẵn trong game.</summary>
    public static string IconPath(ContentDatabase content, DamageTag tag) => tag.Origin switch
    {
        DamageOrigin.BasicAttack => "icons/PASBTNCleavingAttack.png",
        DamageOrigin.JianghuTome => $"icons/shop/{tag.SkillId}.png",
        DamageOrigin.Companion => "icons/PASBTNGnollCommandAura.png",
        DamageOrigin.Reflect => "icons/PASBTNThorns.png",
        DamageOrigin.Mechanic => "icons/BTNGolemThunderclap.png",
        DamageOrigin.Pet when tag.IsDot || tag.SkillId == CombatWorld.PetAuraSkillId => "icons/BTNCorpseExplode.png",
        DamageOrigin.Pet when tag.SkillId.Length == 0 => "icons/BTNRaiseDeadOn.png",
        DamageOrigin.Pet when tag.SkillId == CombatWorld.PetAttackSkillId => "icons/BTNAnimateDead.png",
        _ => content.Skills.GetValueOrDefault(tag.SkillId)?.IconPath ?? "",
    };

    /// <summary>Lý do của màu thanh, hiện khi rê chuột.</summary>
    public static string Explain(DamageTag tag) => DamageTag.RelationOf(tag.ElementMult) switch
    {
        ElementRelation.Advantage => $"[color=#4cc261]Có lợi[/color]: ngũ hành khắc boss, sát thương ×{Mult(tag)}.",
        ElementRelation.Disadvantage => $"[color=#ff6b60]Bất lợi[/color]: ngũ hành bị boss khắc chế, sát thương ×{Mult(tag)}.",
        ElementRelation.Neutral => "Trung tính: ngũ hành không khắc và không bị khắc, sát thương ×1.",
        _ => tag switch
        {
            { IsHpLoss: true } => "Trung tính: trừ thẳng % sinh lực, không xét ngũ hành.",
            { Origin: DamageOrigin.Reflect } => "Trung tính: sát thương phản đòn, không xét ngũ hành.",
            { Origin: DamageOrigin.Companion } => "Trung tính: đòn của Hiệp Khách, không xét ngũ hành.",
            { Origin: DamageOrigin.Mechanic } => "Trung tính: boss mất máu do cơ chế của ải.",
            _ => "Trung tính: độc sát và Quang hệ không xét ngũ hành.",
        },
    };

    public static string Mult(DamageTag tag) => (tag.ElementMult ?? 1).ToString("0.##", Vi);

    /// <summary>Số rút gọn: 950, 47,2 N (nghìn), 4,82 Tr (triệu), 1,25 Tỷ.</summary>
    public static string Compact(double value) => value switch
    {
        >= 1e9 => (value / 1e9).ToString("#,##0.00", Vi) + " Tỷ",
        >= 1e6 => (value / 1e6).ToString("0.00", Vi) + " Tr",
        >= 1e4 => (value / 1e3).ToString("0.0", Vi) + " N",
        _ => value.ToString("#,##0", Vi),
    };

    public static string Percent(double share) => (share * 100).ToString("0.0", Vi) + "%";

    public static string PlayerName(BossMeterPlayerDto player) => player.PlayerId.Length == 0 ? MechanicName : player.Name;

    /// <summary>"01:42" khi đang đánh, "Hạ trong 01:42" hoặc "Dừng ở 01:42" khi đã chốt.</summary>
    public static string Clock(BossMeterDto meter)
    {
        var t = TimeSpan.FromSeconds(meter.Seconds);
        string clock = $"{(int)t.TotalMinutes:D2}:{t.Seconds:D2}";
        return !meter.Ended ? clock : meter.Killed ? $"Hạ trong {clock}" : $"Dừng ở {clock}";
    }
}
