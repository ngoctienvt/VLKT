using System;
using System.Collections.Generic;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Chụp so sánh terrain WC3 và semi-realistic ở vài điểm có nhiều loại mặt đất khác nhau.
/// Chạy: Godot --path game --resolution 1600x900 -- ui-capture terrain [spot=bien-kinh]
/// </summary>
public static class TerrainCaptureSteps
{
    // Toạ độ (x, z) trong không gian Godot.
    private static readonly (string name, Vector2 pos)[] Spots =
    {
        ("bien-kinh", new Vector2(-316f, 328f)),   // quảng trường Biện Kinh: gạch nhỏ cBc2 viền ô gạch lớn Zsan v0
        ("temple", new Vector2(-73f, 303f)),       // sân chùa Thiếu Lâm: gạch lát, cỏ, vách
        ("gate", new Vector2(-329.75f, 71.25f)),   // cổng Hoa Dung Đạo: đường đất, cỏ
        ("snow", new Vector2(58f, 172f)),          // vùng băng tuyết
        ("rocky", new Vector2(-240f, -44f)),       // nền núi đất đá cAc1
        ("wood", new Vector2(190f, -462f)),        // sàn gỗ Zsan v11
        ("terracotta", new Vector2(232f, 108f)),   // gạch đất nung Zsan v4
        ("marble", new Vector2(0f, 174f)),         // đá hoa, khảm xanh Zsan v5/v6
        ("slabs", new Vector2(254f, 204f)),        // đá phiến be/xám Zsan v16/v17
        ("red-mortar", new Vector2(-394f, -124f)), // gạch mạch đỏ Zsan v10
        ("slate-blue", new Vector2(302f, -204f)),  // đá phiến xanh lam cIc2
        ("grass", new Vector2(322f, -80f)),        // bãi cỏ Lgrd/Adrg
        ("shore", new Vector2(-390f, 270f)),       // bờ hồ: bọt, nước nông, cỏ ven bờ
        ("lake", new Vector2(324f, 166f)),         // giữa hồ
    };

    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        // Chờ đủ lâu để camera thôi bám nhân vật vừa vào game, nếu không ảnh đầu tiên bị lệch vị trí.
        steps.Add(("", () => main.StartHostGame("capture", "HiepKhach", "thieu_lam", "tuc_gia"), 11));
        // Tham số "spot=<tên>" chỉ chụp một điểm, vd: -- ui-capture terrain spot=bien-kinh
        string? only = Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("spot="))?[5..];
        foreach (var (name, pos) in Spots)
        {
            if (only != null && name != only)
                continue;
            var p = pos;
            steps.Add(("", () =>
            {
                main.World.UpdateStreamingAround(p.X, p.Y);
                main.Wc3Cam.PanTo(p.X, p.Y);
                main.Wc3Cam.SetZoom(36f);
                main.World.SetSemiRealisticTerrain(true);
            }, 4));
            steps.Add(($"{name}-a-semi", () => { }, 0.3));
            steps.Add(($"{name}-b-wc3", () => main.World.SetSemiRealisticTerrain(false), 0.8));
        }
    }
}
