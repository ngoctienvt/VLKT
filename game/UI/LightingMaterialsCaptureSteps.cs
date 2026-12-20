using System;
using System.Collections.Generic;
using Godot;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>
/// Chụp so sánh ánh sáng/hậu kỳ và vật liệu model ở Biện Kinh, sân chùa Thiếu Lâm, cổng Hoa Dung Đạo,
/// và cận cảnh cổng dịch chuyển (D069) cùng khói (D018) vẽ bằng vật liệu cộng sáng.
/// Mỗi điểm chụp bản semi (terrain + vật liệu model nâng cấp) và bản WC3; sân chùa thêm ảnh toàn cảnh để soi điểm cắt bóng.
/// Cuối cùng đo FPS và bộ nhớ texture ở Biện Kinh.
/// Chạy: Godot --path game --resolution 1600x900 -- ui-capture lighting [spot=temple]
/// </summary>
public static class LightingMaterialsCaptureSteps
{
    private static readonly (string name, Vector2 pos, bool thieuLam)[] Spots =
    {
        ("bien-kinh", new Vector2(-316f, 328f), false),
        ("temple", new Vector2(-73f, 303f), true),
        ("gate", new Vector2(-329.75f, 71.25f), false),
        // Doodad cộng sáng: cổng dịch chuyển D069 cạnh cổng Hoa Dung Đạo và ở Biện Kinh, khói D018 gần đó.
        ("portal-gate", new Vector2(-346.9f, 68.0f), false),
        ("portal-bien-kinh", new Vector2(-336.2f, 295.2f), false),
        ("smoke", new Vector2(-296.3f, 102.8f), false),
    };

    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        steps.Add(("", () => main.StartHostGame("capture", "HiepKhach", "thieu_lam", "tuc_gia"), 11));
        string? only = Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("spot="))?[5..];
        foreach (var (name, pos, thieuLam) in Spots)
        {
            if (only != null && name != only)
                continue;
            var p = pos;
            var profile = thieuLam ? RegionAtmosphereCatalog.ThieuLam : RegionAtmosphereCatalog.Default;
            steps.Add(("", () =>
            {
                main.World.UpdateStreamingAround(p.X, p.Y);
                main.Wc3Cam.PanTo(p.X, p.Y);
                main.Wc3Cam.SetZoom(36f);
                main.World.SetSemiRealisticTerrain(true);
                main.Graphics.PreviewProfile(profile, main.World.SampleActorHeight(p.X, p.Y));
            }, 4));
            steps.Add(($"{name}-a-semi", () => { }, 0.3));
            steps.Add(($"{name}-b-wc3", () => main.World.SetSemiRealisticTerrain(false), 0.8));
            if (!thieuLam)
                continue;
            steps.Add(($"{name}-c-wide-semi", () =>
            {
                main.World.SetSemiRealisticTerrain(true);
                main.Wc3Cam.SetZoom(70f);
            }, 1.5));
        }

        var fpsSpot = Spots[0].pos;
        steps.Add(("", () =>
        {
            main.World.UpdateStreamingAround(fpsSpot.X, fpsSpot.Y);
            main.Wc3Cam.PanTo(fpsSpot.X, fpsSpot.Y);
            main.Wc3Cam.SetZoom(36f);
            main.World.SetSemiRealisticTerrain(true);
            main.Graphics.PreviewProfile(RegionAtmosphereCatalog.Default, main.World.SampleActorHeight(fpsSpot.X, fpsSpot.Y));
        }, 3));
        steps.Add(("", () => main.AddChild(new FpsProbe("bien-kinh-zoom36", 5.0)), 6));
        steps.Add(("", () => GD.Print($"[MODEL_MATERIALS] {main.World.DoodadMaterialStats}"), 0.1));
    }
}
