using Godot;

namespace VLKT.UI;

/// <summary>Nút mở bảng dạng dòng: icon, tên rồi nắp phím ở mép phải.</summary>
public partial class HudEntryButton : Button
{
    private const int IconSize = 24, KeyInset = 6;

    public HudEntryButton(string action, string name, string iconPath, string what)
    {
        Text = name;
        Icon = UiAssets.Load(iconPath);
        Alignment = HorizontalAlignment.Left;
        CustomMinimumSize = new Vector2(150, 34);
        FocusMode = FocusModeEnum.None;
        ThemeTypeVariation = "SlotButton";
        AddThemeConstantOverride("icon_max_width", IconSize);
        AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);

        var key = new KeyCap();
        if (action == "pause") key.SetKey(Keybinds.EscapeLabel); else key.Action = action;
        key.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight);
        key.GrowHorizontal = GrowDirection.Begin;
        key.GrowVertical = GrowDirection.Both;
        key.OffsetLeft = key.OffsetRight = -KeyInset;
        AddChild(key);
        TooltipService.Attach(this, () => $"[b]{name}[/b]" + (key.Text.Length > 0 ? $"   [color=#ffd166]Phím {key.Text}[/color]" : "") + $"\n{what}");
    }
}
