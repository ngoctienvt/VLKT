#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp quảng trường Biện Kinh, bản đồ nhỏ phóng to và hội thoại của vài NPC thật.
/// Chạy: Godot --path game -- ui-capture npcs
/// </summary>
public static class NpcCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        void Talk(string unitId) => main.Hud.OpenNpcDialog("npc", null, unitId);

        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-npcs-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("npcs_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 6));
        steps.Add(("plaza", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            var (x, z) = WorldLayout.Map(-316, 330);
            (main.Net.LocalSession!.Entity.X, main.Net.LocalSession!.Entity.Z) = (x, z);
            main.Wc3Cam.PanTo((float)x, (float)z);
            for (int i = 0; i < 3; i++) main.Hud.NewHud?.Map.ZoomIn();
        }, 8));
        foreach (string unit in new[] { "n05L", "n0EN", "n02P", "n022", "n02X" })
        {
            steps.Add(("talk-" + unit, () => Talk(unit), 1.2));
            steps.Add(("", () => main.Ui!.Windows.Close("npc"), .3));
        }
    }
}
#endif
