using System;
using Godot;

namespace VLKT.UI;

/// <summary>Nút trên HUD: icon, tên đầy đủ bên dưới và nắp phím ở góc. Không nút nào chỉ có mỗi chữ cái của phím.</summary>
public partial class HudButton : Button
{
    private readonly Label _name = ScreenKit.Text("", VlktTheme.FontTiny - 1, UiColors.Text, true, HorizontalAlignment.Center);
    private readonly TextureRect _icon;

    public KeyCap Key { get; } = new();
    public string Caption { get => _name.Text; set => _name.Text = value; }
    /// <summary>Tô màu tên và icon theo trạng thái (đang bật, chưa dùng được).</summary>
    public Color Tint { set { _name.SelfModulate = value; _icon.Modulate = new Color(1, 1, 1, value.A); } }

    public HudButton(string name, string iconPath, string action, Vector2 size, float iconSize)
    {
        CustomMinimumSize = size;
        FocusMode = FocusModeEnum.None;
        ThemeTypeVariation = "SlotButton";
        _icon = new TextureRect
        {
            Texture = UiAssets.Load(iconPath),
            CustomMinimumSize = new Vector2(iconSize, iconSize),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _name.Text = name;
        _name.MouseFilter = MouseFilterEnum.Ignore;
        _name.AddThemeConstantOverride("line_spacing", 0);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 0);
        col.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        col.AddChild(_icon);
        col.AddChild(_name);
        AddChild(col);
        Key.Position = new Vector2(3, 3);
        Key.Action = action;
        AddChild(Key);
    }

    /// <summary>Tooltip luôn mở đầu bằng tên và phím hiện hành, sau đó là phần giải thích.</summary>
    public void Describe(Func<string> title, Func<string> body) => TooltipService.Attach(this, () =>
        $"[b]{title()}[/b]" + (Key.Text.Length > 0 ? $"   [color=#ffd166]Phím {Key.Text}[/color]" : "") + $"\n{body()}");
}
