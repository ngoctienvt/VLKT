using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Kịch bản chụp kiểm tra tooltip kỹ năng mới và Sổ Nhiệm Vụ Tân Thủ ("ui-capture tanthu-ui"):
/// rê chuột lên một chiêu có đòn phát động, mở mục Tân Thủ, bấm bỏ qua rồi chụp lại kết quả.
/// Chạy: Godot --path game --resolution 1920x1080 -- ui-capture tanthu-ui
/// </summary>
public static class TanThuCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        void Hover(string window, string skillName)
        {
            var slot = main.Ui.Windows.Open(window)!.FindChildren("*", "Control", true, false)
                .OfType<ItemSlot>().First(x => x.TooltipProvider?.Invoke().Contains(skillName) == true);
            slot.EmitSignal(Control.SignalName.MouseEntered);
        }

        steps.Add(("", () => main.StartHostGame("tanthu_ui", "HiepKhach", "thieu_lam", "tuc_gia"), 5));
        steps.Add(("", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            var e = main.Net.LocalSession!.Entity;
            e.SkillLevels["thieu_lam_03"] = 3;
            e.SkillPoints = 2;
            main.Ui.Windows.Open("skills")!.Refresh();
        }, 0.6));
        steps.Add(("skill_tooltip_active", () => Hover("skills", "Trảm Ma Đao Pháp"), 0.7));
        steps.Add(("skill_tooltip_passive", () => Hover("skills", "Hỗn Nguyên Nhất Khí Công"), 0.7));
        steps.Add(("", () => { main.Ui.Windows.Close("skills"); main.Ui.Windows.Open("quests")!.Refresh(); }, 0.6));
        steps.Add(("quest_tanthu_before", () => main.Ui.Windows.Open("quests")!.Refresh(), 0.4));
        steps.Add(("", () =>
        {
            var s = main.Net.LocalSession!;
            int lv = s.Entity.Level;
            var r = main.Net.DoUiAction("tanthu_skip");
            GD.Print($"[TanThuCapture] skip ok={r.Ok} level {lv} -> {s.Entity.Level} done={TanThuRules.IsDone(s.Progression.Repeatable)} msg={r.Message.Replace("\n", " | ")}");
            if (!r.Ok || !TanThuRules.IsDone(s.Progression.Repeatable) || s.Entity.Level < 10) main.GetTree().Quit(4);
            main.Ui.Windows.Open("quests")!.Refresh();
        }, 0.8));
        steps.Add(("quest_tanthu_after", () => { }, 0.1));
    }
}
