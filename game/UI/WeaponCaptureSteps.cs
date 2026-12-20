using System;
using System.Collections.Generic;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Chụp hero của một phái cận cảnh để kiểm tra vũ khí gắn vào tay.
/// Chạy: Godot --path game --resolution 1600x900 -- ui-capture weapons [sect=minh_giao] [branch=thanh_chien]
/// </summary>
public static class WeaponCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        string[] args = OS.GetCmdlineUserArgs();
        string sect = Array.Find(args, a => a.StartsWith("sect="))?[5..] ?? "minh_giao";
        string branch = Array.Find(args, a => a.StartsWith("branch="))?[7..] ?? "thanh_chien";
        steps.Add(("", () => main.StartHostGame("capture", "HiepKhach", sect, branch), 11));
        steps.Add(("", () => main.Wc3Cam.SetZoom(0f), 1));
        steps.Add(($"weapon-{sect}-{branch}", () => { }, 0.3));
    }
}
