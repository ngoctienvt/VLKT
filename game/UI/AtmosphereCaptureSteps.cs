using System;
using System.Collections.Generic;
using Godot;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>
/// Chụp so sánh không khí khu vực Thiếu Lâm: sân chùa thật (quanh Huyền Từ Phương Trượng), trước/sau hồ sơ,
/// kèm một ảnh ở cổng Hoa Dung Đạo (điểm dịch chuyển "Núi Thiếu Lâm" cũ) để kiểm tra mảng khói xám.
/// Chạy: Godot --path game --resolution 1600x900 -- ui-capture atmosphere
/// </summary>
public static class AtmosphereCaptureSteps
{
    private static readonly Vector2 TempleCourtyard = new(-73f, 303f);
    private static readonly Vector2 HoaDungGate = new(-329.75f, 71.25f);

    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        float GroundY() => main.World.SampleActorHeight(main.Wc3Cam.GlobalPosition.X, main.Wc3Cam.GlobalPosition.Z);
        void Show(RegionAtmosphereProfile p) => main.Graphics.PreviewProfile(p, GroundY());
        void LookAt(Vector2 p)
        {
            main.World.UpdateStreamingAround(p.X, p.Y);
            main.Wc3Cam.PanTo(p.X, p.Y);
        }
        var thieuLam = RegionAtmosphereCatalog.ThieuLam;

        steps.Add(("", () => main.StartHostGame("capture", "HiepKhach", "thieu_lam", "tuc_gia"), 7));
        steps.Add(("", () => main.TeleportLocalPlayerToZone("thieu_lam_son"), 8));

        steps.Add(("", () => LookAt(TempleCourtyard), 4));
        steps.Add(("temple-a-before", () => Show(RegionAtmosphereCatalog.Default), 1.0));
        steps.Add(("temple-b-after", () => Show(thieuLam), 1.5));
        steps.Add(("temple-c-after-wide", () => main.Wc3Cam.SetZoom(70f), 1.5));
        steps.Add(("temple-d-before-wide", () => Show(RegionAtmosphereCatalog.Default), 1.0));

        steps.Add(("", () => { Show(thieuLam); main.Wc3Cam.SetZoom(36f); LookAt(HoaDungGate); }, 3));
        steps.Add(("gate-after", () => { }, 0.3));
    }
}
