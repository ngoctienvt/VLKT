#if DEBUG
using System;
using System.Collections.Generic;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp bảng DPS boss phụ bản ("ui-capture boss-dps") với số liệu mẫu: một người, bốn người, hai boss cùng lúc.
/// Chạy: Godot --path game -- ui-capture boss-dps
/// </summary>
public static class BossDpsCaptureSteps
{
    private static BossMeterDto Meter(int serial, string name, ElementType element, int players, string selfId, bool killed)
    {
        var m = new BossDamageMeter(serial, name, 0) { BossElement = element };
        m.Record(selfId, "HiepKhach", 1_900_000, new DamageTag(DamageOrigin.Skill, "ngu_doc_01", ElementMult: 1.25));
        m.Record(selfId, "HiepKhach", 1_200_000, new DamageTag(DamageOrigin.Pet, PetUnit: "n002", ElementMult: 0.75));
        m.Record(selfId, "HiepKhach", 800_000, new DamageTag(DamageOrigin.Skill, "ngu_doc_03", IsDot: true));
        m.Record(selfId, "HiepKhach", 520_000, new DamageTag(DamageOrigin.Pet, CombatWorld.PetAttackSkillId, "n002", ElementMult: 1));
        m.Record(selfId, "HiepKhach", 410_000, new DamageTag(DamageOrigin.Pet, CombatWorld.PetAttackSkillId, "n002", IsDot: true));
        m.Record(selfId, "HiepKhach", 400_000, new DamageTag(DamageOrigin.BasicAttack, ElementMult: 1.25));
        m.Record(selfId, "HiepKhach", 200_000, new DamageTag(DamageOrigin.JianghuTome, "mattichgh_3"));
        m.Record(selfId, "HiepKhach", 150_000, new DamageTag(DamageOrigin.Skill, "nga_my_tg_01", ElementMult: 1));
        m.Record(selfId, "HiepKhach", 90_000, new DamageTag(DamageOrigin.Companion));
        m.Record(selfId, "HiepKhach", 9_500, new DamageTag(DamageOrigin.Reflect));
        if (players > 1)
        {
            m.Record("b", "Độc Cô Cầu Bại Thiên Hạ", 7_490_000, new DamageTag(DamageOrigin.Skill, "thieu_lam_01", ElementMult: 0.75));
            m.Record("c", "A Phong", 1_490_000, new DamageTag(DamageOrigin.Skill, "thieu_lam_02", ElementMult: 1));
            m.Join("d", "Người Đứng Xem");
            m.Record("", "", 700_000, new DamageTag(DamageOrigin.Mechanic));
        }
        if (killed) m.End(102, killed: true);
        return new[] { m.Snapshot(102) }[0];
    }

    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        string Self() => main.Net.LocalSession!.PlayerId;
        void Show(params BossMeterDto[] meters) => main.Net.PreviewBossMeters(meters);

        steps.Add(("", () => main.StartHostGame("capture", "HiepKhach", "ngu_doc", "thi_hon"), 7));
        steps.Add(("", () =>
        {
            UiSettings.BossDpsCollapsed = false;
            main.Net.LocalSession!.IsDebugTestMode = true;
            main.Net.ActionStartDungeon(1, "luong_son_bac", 6);
        }, 3));
        steps.Add(("dps-1-solo", () => Show(Meter(1, "Lý Quỳ [Boss Ải 7]", ElementType.Moc, 1, Self(), false)), 0.6));
        steps.Add(("dps-2-party", () => Show(Meter(1, "Tiệt Hoành Thú [Boss Ải 5]", ElementType.Hoa, 4, Self(), true)), 0.6));
        steps.Add(("dps-3-window", () => main.Ui.Windows.Open("boss_dps"), 0.8));
        steps.Add(("dps-4-two-bosses", () => Show(Meter(1, "Lý Quỳ [Boss Ải 7]", ElementType.Moc, 4, Self(), true),
            Meter(2, "Lỗ Trí Thâm [Boss Ải 7]", ElementType.VoHe, 1, Self(), false)), 0.8));
        steps.Add(("dps-5-empty", () => Show(), 0.6));
        steps.Add(("", () => { main.Ui.Windows.Close("boss_dps"); UiSettings.BossDpsCollapsed = true; }, 0.2));
        steps.Add(("dps-6-collapsed", () => Show(Meter(1, "Lý Quỳ [Boss Ải 7]", ElementType.Moc, 4, Self(), false)), 0.6));
        steps.Add(("", () => { UiSettings.BossDpsCollapsed = false; main.Ui.Windows.Open("keybinds"); }, 0.6));
        steps.Add(("dps-7-keybinds", () => { }, 0.3));
    }
}
#endif
