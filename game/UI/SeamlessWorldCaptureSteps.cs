using System;
using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp chỗ nối của "thế giới liền mạch" và cho nhân vật tự đi bộ hai chiều qua mọi lối nối.
/// Chạy: Godot --path game --resolution 1600x900 -- the-gioi-lien-mach ui-capture seamless [spot=di-bo|toan-canh|nga-tu|di-bo-vo-dang|...]
/// </summary>
public static class SeamlessWorldCaptureSteps
{
    /// <summary>Chuyến đi bộ thử: từ ô cổng cũ tới đầu ra của nó ở vùng kia, rồi quay lại.</summary>
    private static readonly (string name, string gate)[] Walks =
    {
        ("thieu-lam", "P->D2"), ("nga-my", "w->Dg"), ("duong-mon", "N->DF"), ("giang-tan", "f->DE"),
        ("nga-my-vo-dang", "h->DA"), ("vo-dang-giang-tan", "Q->D9"),
    };
    /// <summary>Chỗ chụp trên phần đất nối (ô địa hình).</summary>
    private static readonly (string name, double tx, double ty, float zoom)[] Spots =
    {
        ("nga-my-giua", 262.8, 656.5, 52), ("thieu-lam-giua", 311.6, 659.5, 52), ("song", 242, 656.5, 52),
        ("cong-tay-bac", 208, 647, 42), ("nga-tu", 148, 657, 52), ("cong-vo-dang-nam", 105, 668, 42), ("nga-tu-bac", 148, 708, 52),
        ("duong-nui", 148, 748, 52), ("cong-duong-mon", 136, 784, 42), ("cong-giang-tan-tay", 44, 635, 42),
        ("duong-nam", 120, 586, 52), ("cong-giang-tan-nam", 59, 591, 42), ("cong-tay", 200, 588.5, 42), ("ho", 190, 618, 52),
    };
    /// <summary>Tốc độ chạy chậm nhất của nhân vật mới (m/giây), để chờ đủ lâu.</summary>
    private const double WalkSpeed = 4;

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

        if (shots)
        {
            foreach (var (name, tx, ty, zoom) in Spots) AddSpot(steps, main, only, name, tx, ty, zoom);
            if (only is null or "toan-canh") AddOverview(steps, main);
        }

        var raw = MapPortals.LoadRawPoints(main.World.RawDataDir);
        foreach (var (name, gate) in Walks)
        {
            if (only != null && only != "di-bo" && only != "di-bo-" + name) continue;
            if (raw.Find(p => p.Id == gate) is not { } portal) continue;
            var (ax, az) = layout.Forward(portal.SrcX, portal.SrcZ);
            var (bx, bz) = layout.Forward(portal.DstX, portal.DstZ);
            AddWalk(steps, main, shots, name, (ax, az), (bx, bz));
            AddWalk(steps, main, shots, name + "-ve", (bx, bz), (ax, az));
        }
    }

    private static void AddWalk(List<(string name, Action setup, double wait)> steps, MainController main, bool shots, string name,
        (double x, double z) from, (double x, double z) to)
    {
        double length = 0;
        steps.Add(("", () =>
        {
            var hero = main.Net.LocalSession!.Entity;
            (hero.X, hero.Z) = main.Net.Pathing!.SnapToWalkable(from.x, from.z, 8);
            hero.CurrentHp = 1e9;   // quái dọc đường không làm hỏng chuyến thử
            main.Wc3Cam.SnapToTarget();
            var at = (x: hero.X, z: hero.Z);
            foreach (var p in SeamlessRoads.FindPath(main.Net.Pathing!, WorldLayout.Active, hero.X, hero.Z, to.x, to.z))
            {
                length += double.Hypot(p.x - at.x, p.z - at.z);
                at = p;
            }
            main.Net.SendMoveOrder((float)to.x, (float)to.z);
        }, 4));
        steps.Add((shots ? $"di-bo-{name}" : "", () => { }, 0.3));
        steps.Add(("", () => { }, double.Hypot(to.x - from.x, to.z - from.z) * 1.6 / WalkSpeed + 6));
        steps.Add((shots ? $"di-bo-{name}-toi-noi" : "", () =>
        {
            var hero = main.Net.LocalSession!.Entity;
            double left = double.Hypot(hero.X - to.x, hero.Z - to.z);
            GD.Print($"[SEAMLESS] walk {name}: {length:0} m, stopped {left:0.0} m from the old gate {(left < 6 ? "OK" : "FAILED")}");
        }, 0.3));
    }

    /// <summary>Nhìn từ trên cao xuống phần đất nối, ẩn giao diện.</summary>
    private static void AddOverview(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        const float x = 2 * 170 - 480, z = 480 - 2 * 668;
        Camera3D? cam = null;
        steps.Add(("", () =>
        {
            main.World.UpdateStreamingAround(x, z);
            main.Wc3Cam.PanTo(x, z);
            main.Hud.NewHud!.Visible = false;
            cam = new Camera3D { Fov = 45, Far = 1500, Position = new Vector3(x, 330, z + 230) };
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
