using System;
using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp chỗ nối của "thế giới liền mạch" và cho nhân vật tự đi bộ qua hai lối nối.
/// Chạy: Godot --path game --resolution 1600x900 -- the-gioi-lien-mach ui-capture seamless [spot=thieu-lam-mid]
/// </summary>
public static class SeamlessWorldCaptureSteps
{
    /// <summary>Chuyến đi bộ thử: từ lối ra Biện Kinh (map gốc) tới bên trong vùng kia.</summary>
    private static readonly (string name, string gate)[] Walks = { ("thieu-lam", "P->D2"), ("nga-my", "w->Dg") };

    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        if (WorldLayout.Active is not { } layout)
        {
            GD.PushError($"[SEAMLESS] Thiếu tham số {WorldLayout.Argument}");
            return;
        }
        // Chạy với --headless thì chỉ đi bộ thử, không có hình để chụp.
        bool shots = DisplayServer.GetName() != "headless";
        steps.Add((shots ? "00-quang-truong" : "", () => main.StartHostGame("capture", "HiepKhach", "thieu_lam", "tuc_gia"), 11));
        string? only = Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("spot="))?[5..];

        for (int i = 0; shots && i < layout.Roads.Count; i++)
        {
            var r = layout.Roads[i];
            string name = i == 0 ? "nga-my" : "thieu-lam";
            foreach (var (part, t, zoom) in new[] { ("a-tu-bien-kinh", 0.0, 36f), ("b-giua", .5, 52f), ("c-toi-noi", 1.0, 36f) })
                AddSpot(steps, main, only, $"{name}-{part}", r.X1 + (r.X2 - r.X1) * t, r.Y1 + (r.Y2 - r.Y1) * t, zoom);
        }

        if (shots)
        {
            var river = layout.Rivers[0];
            AddSpot(steps, main, only, "song", river.X1 + 6, (river.Y1 + river.Y2) / 2, 52f);
            if (only is null or "toan-canh") AddOverview(steps, main, layout);
        }

        var raw = MapPortals.LoadRawPoints(main.World.RawDataDir);
        foreach (var (name, gate) in Walks)
        {
            if (only != null && only != "di-bo") continue;
            if (raw.Find(p => p.Id == gate) is not { } portal) continue;
            var (ax, az) = layout.Forward(portal.SrcX, portal.SrcZ);
            var (bx, bz) = layout.Forward(portal.DstX, portal.DstZ);
            steps.Add(("", () =>
            {
                var hero = main.Net.LocalSession!.Entity;
                (hero.X, hero.Z) = main.Net.Pathing!.SnapToWalkable(ax, az, 8);
                main.Wc3Cam.SnapToTarget();
                main.Net.SendMoveOrder((float)bx, (float)bz);
            }, 4));
            steps.Add((shots ? $"di-bo-{name}" : "", () => { }, 0.3));
            steps.Add(("", () => { }, 14));
            steps.Add((shots ? $"di-bo-{name}-toi-noi" : "", () =>
            {
                var hero = main.Net.LocalSession!.Entity;
                double left = double.Hypot(hero.X - bx, hero.Z - bz);
                GD.Print($"[SEAMLESS] walk {name}: ({hero.X:0.0}, {hero.Z:0.0}), {left:0.0} m from the old gate exit {(left < 6 ? "OK" : "FAILED")}");
            }, 0.3));
        }
    }

    /// <summary>Nhìn từ trên cao xuống chỗ ba vùng gặp nhau, ẩn giao diện.</summary>
    private static void AddOverview(List<(string name, Action setup, double wait)> steps, MainController main, WorldLayout layout)
    {
        var r = layout.Roads[0];
        var q = layout.Roads[1];
        float x = (float)((r.X1 + q.X2) / 2 * 2 - WorldLayout.HalfExtent), z = (float)(WorldLayout.HalfExtent - (r.Y1 + r.Y2) / 2 * 2);
        Camera3D? cam = null;
        steps.Add(("", () =>
        {
            main.World.UpdateStreamingAround(x, z);
            main.Wc3Cam.PanTo(x, z);
            main.Hud.NewHud!.Visible = false;
            cam = new Camera3D { Fov = 45, Far = 1500, Position = new Vector3(x, 210, z + 150) };
            main.AddChild(cam);
            cam.LookAt(new Vector3(x, 0, z));
            cam.MakeCurrent();
        }, 5));
        steps.Add(("toan-canh", () => { }, 0.3));
        steps.Add(("", () =>
        {
            cam?.QueueFree();
            main.Hud.NewHud!.Visible = true;
            main.Wc3Cam.Camera.MakeCurrent();
        }, 0.5));
    }

    private static void AddSpot(List<(string name, Action setup, double wait)> steps, MainController main, string? only,
        string name, double tx, double ty, float zoom)
    {
        if (only != null && only != name) return;
        float x = (float)(tx * WorldLayout.TileMeters - WorldLayout.HalfExtent), z = (float)(WorldLayout.HalfExtent - ty * WorldLayout.TileMeters);
        steps.Add(("", () =>
        {
            main.World.UpdateStreamingAround(x, z);
            main.Wc3Cam.PanTo(x, z);
            main.Wc3Cam.SetZoom(zoom);
        }, 4));
        steps.Add((name, () => { }, 0.3));
    }
}
