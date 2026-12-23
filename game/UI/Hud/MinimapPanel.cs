using System;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Khung minimap (dưới-trái, ngay trên khung chat): thanh tiêu đề mỏng ghi tên khu vực và các nút nhỏ, bản đồ nằm trọn bên dưới
/// nên không nút nào che bản đồ.
/// </summary>
public partial class MinimapPanel : PanelContainer
{
    private static readonly Vector2 ButtonSize = new(22, 20);

    public Minimap Map { get; }
    private readonly Label _area = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Accent, true);

    /// <summary>Tổng bề rộng khung (kể cả viền) khi bản đồ chưa phóng to là <paramref name="width"/>.</summary>
    public MinimapPanel(float width)
    {
        const int margin = 4;
        Map = new Minimap(width - 2 * margin);
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.JadeDeep, UiColors.JadeDark, 4, 1, margin, margin));

        var header = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        header.AddThemeConstantOverride("separation", 2);
        _area.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _area.ClipText = true;
        _area.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        header.AddChild(_area);
        header.AddChild(HeaderButton("−", "Thu nhỏ (cuộn chuột xuống)", Map.ZoomOut));
        header.AddChild(HeaderButton("+", "Phóng to (cuộn chuột lên)", Map.ZoomIn));
        header.AddChild(HeaderButton("◎", "Về nhân vật (chuột phải lên bản đồ)", Map.Recenter));
        header.AddChild(HeaderButton("⤢", "Mở rộng / thu gọn khung bản đồ", Map.ToggleLarge));

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 3);
        column.AddChild(header);
        column.AddChild(Map);
        AddChild(column);
    }

    public void SetArea(string name) { if (_area.Text != name) _area.Text = name; }

    /// <summary>Nút phẳng không nền, rê chuột mới sáng.</summary>
    private static Button HeaderButton(string text, string tip, Action act)
    {
        var b = new Button { Text = text, CustomMinimumSize = ButtonSize, FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.AddThemeColorOverride("font_color", UiColors.JadeLight);
        b.AddThemeColorOverride("font_hover_color", UiColors.GoldBright);
        b.AddThemeStyleboxOverride("normal", VlktTheme.Flat(Colors.Transparent, Colors.Transparent, 3, 0, 0, 0));
        b.AddThemeStyleboxOverride("hover", VlktTheme.Flat(UiColors.JadeDark, Colors.Transparent, 3, 0, 0, 0));
        b.AddThemeStyleboxOverride("pressed", VlktTheme.Flat(UiColors.SlotBg, Colors.Transparent, 3, 0, 0, 0));
        b.Pressed += act;
        TooltipService.Attach(b, tip);
        return b;
    }
}
