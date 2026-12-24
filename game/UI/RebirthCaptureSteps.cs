#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp tab Chuyển Sinh: chưa chọn nhánh, vừa chọn nhánh bằng nút thật (còn thiếu), đủ điều kiện, sau khi chuyển sinh.
/// Chạy: Godot --path game -- ui-capture rebirth
/// </summary>
public static class RebirthCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        void Act(string code) { main.Net.DoUiAction("chuyensinh", code); main.Ui!.Windows.Get("progression")!.Refresh(); }

        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-rebirth-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("rebirth_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 6));
        steps.Add(("no-path", () => { main.Hud.NewHud?.HideTutorial(); main.Ui!.Windows.Open("progression"); }, 1.5));
        steps.Add(("path-chosen", () => Act("Ho"), 1.5));
        steps.Add(("ready", () =>
        {
            var s = main.Net.LocalSession!;
            var slot = RebirthRequirements.NextSlot(main.Content, s.Progression)!;
            s.Entity.Level = 100;
            s.Progression.DanhVong = slot.RequiredDanhVong;
            s.Progression.SuMonPoints = slot.RequiredSuMonPoints;
            s.Progression.ChanKhi = slot.ChanKhiCost;
            s.Inventory.Gold = slot.PriceGold;
            s.Inventory.AddItem(slot.ReqMaterials[0].ItemId, 1, true);
            main.Ui!.Windows.Get("progression")!.Refresh();
        }, 1.5));
        steps.Add(("done", () => Act("Ho"), 1.5));
        steps.Add(("path-changed", () => Act("Long"), 1.5));
    }
}
#endif
