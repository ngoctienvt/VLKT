using System;
using Godot;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Màn tiêu đề + menu chính: Chơi đơn, Tạo phòng co-op, Vào phòng bạn bè, Cài đặt, Thoát.</summary>
public partial class TitleScreen : UiScreen
{
    public Action? OnSolo, OnHost, OnJoin, OnSettings;

    protected override void Build()
    {
        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 12);

        var logo = ScreenKit.Text("VÕ LÂM KỲ TRUYỆN", 64, UiColors.Accent, true, HorizontalAlignment.Center);
        logo.AddThemeConstantOverride("outline_size", 8);
        col.AddChild(logo);
        col.AddChild(ScreenKit.Text("Giang hồ hội tụ · Co-op tối đa 4 người", VlktTheme.FontHeader, UiColors.JadeLight, true, HorizontalAlignment.Center));
        col.AddChild(new Control { CustomMinimumSize = new Vector2(0, 36) });

        AddMenu(col, "Chơi đơn", () => OnSolo?.Invoke(), true);
        AddMenu(col, "Tạo phòng co-op", () => OnHost?.Invoke());
        AddMenu(col, "Vào phòng bạn bè", () => OnJoin?.Invoke());
        var settings = AddMenu(col, "Cài đặt", () => OnSettings?.Invoke());
        settings.Disabled = OnSettings == null;
        AddMenu(col, "Thoát", () => GetTree().Quit());
        AddChild(ScreenKit.Centered(col));

        var ver = ScreenKit.Dim($"Phiên bản {CoopNetworkManager.GameVersion}", VlktTheme.FontTiny);
        ver.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight, LayoutPresetMode.KeepSize, 16);
        ver.HorizontalAlignment = HorizontalAlignment.Right;
        AddChild(ver);
    }

    private Button AddMenu(Control col, string text, Action act, bool primary = false)
    {
        var b = ScreenKit.Big(text, act, 360, primary);
        b.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        col.AddChild(b);
        return b;
    }

    protected override void OnConfirm() { OnSolo?.Invoke(); }
}
