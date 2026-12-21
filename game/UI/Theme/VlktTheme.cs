using Godot;

namespace VLKT.UI;

/// <summary>
/// Theme duy nhất của game: font, thang cỡ chữ, StyleBox cho mọi control.
/// Dựng bằng code (art đọc từ data/raw/ui lúc chạy) và gán ở UiRoot, nên mọi control con tự nhận.
/// Thang chữ: Title 28, Header 20, Body 16, Small 14, Tiny 12 (chỉ cho số trên icon).
/// </summary>
public static class VlktTheme
{
    // Bậc nhỏ được nâng (12→14, 14→15) vì chữ phụ/HUD dùng nhiều nhất và trước đây khó đọc
    public const int FontTitle = 28, FontHeader = 21, FontBody = 17, FontSmall = 15, FontTiny = 14;

    public static StyleBoxFlat Flat(Color bg, Color border, int radius = 4, int borderW = 1, int mx = 10, int my = 6)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border,
            BorderWidthLeft = borderW, BorderWidthRight = borderW, BorderWidthTop = borderW, BorderWidthBottom = borderW,
            ContentMarginLeft = mx, ContentMarginRight = mx, ContentMarginTop = my, ContentMarginBottom = my,
        };
        s.SetCornerRadiusAll(radius);
        return s;
    }

    private static Theme? _shared;

    /// <summary>Theme dùng chung (dựng một lần).</summary>
    public static Theme Shared => _shared ??= Build();

    public static Theme Build()
    {
        var t = new Theme();
        var font = UiAssets.Font;
        if (font != null) t.DefaultFont = font;
        t.DefaultFontSize = FontBody;

        // Label
        t.SetColor("font_color", "Label", UiColors.Text);
        t.SetFontSize("font_size", "Label", FontBody);
        // Nhãn có viền cho chữ nằm trên nền 3D hoặc nền trong suốt
        t.AddType("OutlinedLabel");
        t.SetTypeVariation("OutlinedLabel", "Label");
        t.SetColor("font_outline_color", "OutlinedLabel", new Color(0, 0, 0, 0.95f));
        t.SetConstant("outline_size", "OutlinedLabel", 4);
        t.AddType("HeaderLabel");
        t.SetTypeVariation("HeaderLabel", "Label");
        t.SetFontSize("font_size", "HeaderLabel", FontHeader);
        t.SetColor("font_color", "HeaderLabel", UiColors.Accent);
        t.AddType("DimLabel");
        t.SetTypeVariation("DimLabel", "Label");
        t.SetFontSize("font_size", "DimLabel", FontSmall);
        t.SetColor("font_color", "DimLabel", UiColors.TextDim);

        // RichTextLabel
        t.SetColor("default_color", "RichTextLabel", UiColors.Text);
        t.SetFontSize("normal_font_size", "RichTextLabel", FontBody);
        t.SetFontSize("bold_font_size", "RichTextLabel", FontBody);
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());

        // Panel
        t.SetStylebox("panel", "Panel", Flat(UiColors.PanelBody, UiColors.Jade, 4, 2));
        t.SetStylebox("panel", "PanelContainer", Flat(UiColors.PanelBody, UiColors.Jade, 4, 2));
        t.AddType("HudPanel");
        t.SetTypeVariation("HudPanel", "PanelContainer");
        t.SetStylebox("panel", "HudPanel", Flat(UiColors.PanelHud, new Color(UiColors.Jade, 0.65f), 5, 1, 10, 6));
        t.AddType("InsetPanel");
        t.SetTypeVariation("InsetPanel", "PanelContainer");
        t.SetStylebox("panel", "InsetPanel", Flat(UiColors.PanelDark, UiColors.JadeDark, 3, 1, 8, 6));
        t.AddType("GoldPillPanel");
        t.SetTypeVariation("GoldPillPanel", "PanelContainer");
        t.SetStylebox("panel", "GoldPillPanel", Flat(new Color(0.06f, 0.11f, 0.10f, 0.88f), UiColors.GoldDark, 4, 2, 10, 4));
        t.AddType("CrimsonBanner");
        t.SetTypeVariation("CrimsonBanner", "PanelContainer");
        t.SetStylebox("panel", "CrimsonBanner", Flat(UiColors.CrimsonDark, UiColors.Crimson, 4, 1, 14, 4));
        t.AddType("ParchmentPanel");
        t.SetTypeVariation("ParchmentPanel", "PanelContainer");
        t.SetStylebox("panel", "ParchmentPanel", Flat(UiColors.Parchment, UiColors.WoodBorder, 4, 2, 10, 8));

        // Button
        t.SetFontSize("font_size", "Button", FontBody);
        t.SetColor("font_color", "Button", UiColors.Text);
        t.SetColor("font_hover_color", "Button", Colors.White);
        t.SetColor("font_pressed_color", "Button", UiColors.Accent);
        t.SetColor("font_disabled_color", "Button", new Color(0.5f, 0.55f, 0.55f));
        t.SetStylebox("normal", "Button", Flat(new Color(0.20f, 0.36f, 0.34f), UiColors.Jade, 4, 1, 12, 6));
        t.SetStylebox("hover", "Button", Flat(new Color(0.27f, 0.48f, 0.45f), UiColors.JadeLight, 4, 1, 12, 6));
        t.SetStylebox("pressed", "Button", Flat(new Color(0.13f, 0.26f, 0.25f), UiColors.Accent, 4, 1, 12, 6));
        t.SetStylebox("disabled", "Button", Flat(new Color(0.16f, 0.22f, 0.22f, 0.85f), new Color(0.3f, 0.38f, 0.37f), 4, 1, 12, 6));
        t.SetStylebox("focus", "Button", Flat(new Color(0, 0, 0, 0), UiColors.Accent, 4, 1, 12, 6));
        // Nút lớn cho màn tiêu đề
        t.AddType("BigButton");
        t.SetTypeVariation("BigButton", "Button");
        t.SetFontSize("font_size", "BigButton", FontHeader);
        t.SetStylebox("normal", "BigButton", Flat(new Color(0.12f, 0.26f, 0.25f, 0.92f), UiColors.Jade, 6, 2, 24, 12));
        t.SetStylebox("hover", "BigButton", Flat(new Color(0.22f, 0.46f, 0.42f, 0.96f), UiColors.Accent, 6, 2, 24, 12));
        t.SetStylebox("pressed", "BigButton", Flat(new Color(0.09f, 0.18f, 0.18f), UiColors.Accent, 6, 2, 24, 12));
        t.SetStylebox("disabled", "BigButton", Flat(new Color(0.12f, 0.18f, 0.18f, 0.8f), new Color(0.3f, 0.38f, 0.37f), 6, 2, 24, 12));
        // Nút ô vuông trong suốt (menu icon, ô kỹ năng)
        t.AddType("SlotButton");
        t.SetTypeVariation("SlotButton", "Button");
        t.SetStylebox("normal", "SlotButton", Flat(UiColors.SlotBg, UiColors.JadeDark, 3, 1, 2, 2));
        t.SetStylebox("hover", "SlotButton", Flat(new Color(0.10f, 0.20f, 0.22f), UiColors.Accent, 3, 2, 2, 2));
        t.SetStylebox("pressed", "SlotButton", Flat(new Color(0.03f, 0.07f, 0.08f), UiColors.Accent, 3, 2, 2, 2));
        t.SetStylebox("disabled", "SlotButton", Flat(new Color(0.04f, 0.07f, 0.08f, 0.8f), UiColors.JadeDark, 3, 1, 2, 2));
        t.SetStylebox("focus", "SlotButton", new StyleBoxEmpty());
        t.SetConstant("icon_max_width", "SlotButton", 64);

        // LineEdit
        t.SetStylebox("normal", "LineEdit", Flat(new Color(0.04f, 0.09f, 0.10f, 0.95f), UiColors.JadeDark, 3, 1, 8, 6));
        t.SetStylebox("focus", "LineEdit", Flat(new Color(0.05f, 0.11f, 0.12f, 0.98f), UiColors.Accent, 3, 1, 8, 6));
        t.SetStylebox("read_only", "LineEdit", Flat(new Color(0.08f, 0.12f, 0.12f, 0.9f), UiColors.JadeDark, 3, 1, 8, 6));
        t.SetColor("font_color", "LineEdit", UiColors.Text);
        t.SetColor("font_placeholder_color", "LineEdit", new Color(0.5f, 0.6f, 0.58f));
        t.SetColor("caret_color", "LineEdit", UiColors.Accent);
        t.SetFontSize("font_size", "LineEdit", FontBody);

        // ProgressBar
        t.SetStylebox("background", "ProgressBar", Flat(UiColors.BarBg, new Color(0, 0, 0, 0.9f), 3, 1, 0, 0));
        t.SetStylebox("fill", "ProgressBar", Flat(UiColors.Good, new Color(0, 0, 0, 0), 3, 0, 0, 0));
        t.SetFontSize("font_size", "ProgressBar", FontSmall);

        // Tooltip mặc định (tooltip giàu nội dung dùng TooltipService)
        t.SetStylebox("panel", "TooltipPanel", Flat(new Color(0.04f, 0.09f, 0.10f, 0.97f), UiColors.Jade, 4, 1, 10, 8));
        t.SetFontSize("font_size", "TooltipLabel", FontSmall);
        t.SetColor("font_color", "TooltipLabel", UiColors.Text);

        // Tab
        t.SetStylebox("tab_selected", "TabContainer", Flat(UiColors.PanelBody, UiColors.Accent, 3, 1, 14, 6));
        t.SetStylebox("tab_unselected", "TabContainer", Flat(new Color(0.10f, 0.18f, 0.19f), UiColors.JadeDark, 3, 1, 14, 6));
        t.SetStylebox("tab_hovered", "TabContainer", Flat(new Color(0.18f, 0.32f, 0.31f), UiColors.Jade, 3, 1, 14, 6));
        t.SetStylebox("panel", "TabContainer", Flat(UiColors.PanelDark, UiColors.JadeDark, 3, 1, 8, 8));
        t.SetColor("font_selected_color", "TabContainer", UiColors.Accent);
        t.SetColor("font_unselected_color", "TabContainer", UiColors.TextDim);
        t.SetColor("font_hovered_color", "TabContainer", Colors.White);
        t.SetFontSize("font_size", "TabContainer", FontBody);
        t.SetStylebox("tab_selected", "TabBar", Flat(UiColors.PanelBody, UiColors.Accent, 3, 1, 14, 6));
        t.SetStylebox("tab_unselected", "TabBar", Flat(new Color(0.10f, 0.18f, 0.19f), UiColors.JadeDark, 3, 1, 14, 6));
        t.SetStylebox("tab_hovered", "TabBar", Flat(new Color(0.18f, 0.32f, 0.31f), UiColors.Jade, 3, 1, 14, 6));
        t.SetColor("font_selected_color", "TabBar", UiColors.Accent);
        t.SetColor("font_unselected_color", "TabBar", UiColors.TextDim);

        // Scrollbar mảnh
        var grab = Flat(new Color(UiColors.Jade, 0.65f), new Color(0, 0, 0, 0), 4, 0, 0, 0);
        var grabHi = Flat(UiColors.JadeLight, new Color(0, 0, 0, 0), 4, 0, 0, 0);
        var track = Flat(new Color(0, 0, 0, 0.25f), new Color(0, 0, 0, 0), 4, 0, 0, 0);
        foreach (var bar in new[] { "VScrollBar", "HScrollBar" })
        {
            t.SetStylebox("scroll", bar, track);
            t.SetStylebox("grabber", bar, grab);
            t.SetStylebox("grabber_highlight", bar, grabHi);
            t.SetStylebox("grabber_pressed", bar, grabHi);
        }

        // CheckBox / OptionButton / PopupMenu / Slider
        t.SetColor("font_color", "CheckBox", UiColors.Text);
        t.SetFontSize("font_size", "CheckBox", FontBody);
        t.SetFontSize("font_size", "OptionButton", FontBody);
        t.SetStylebox("normal", "OptionButton", Flat(new Color(0.20f, 0.36f, 0.34f), UiColors.Jade, 4, 1, 12, 6));
        t.SetStylebox("hover", "OptionButton", Flat(new Color(0.27f, 0.48f, 0.45f), UiColors.JadeLight, 4, 1, 12, 6));
        t.SetStylebox("pressed", "OptionButton", Flat(new Color(0.13f, 0.26f, 0.25f), UiColors.Accent, 4, 1, 12, 6));
        t.SetStylebox("panel", "PopupMenu", Flat(new Color(0.05f, 0.10f, 0.11f, 0.98f), UiColors.Jade, 4, 1, 6, 6));
        t.SetStylebox("hover", "PopupMenu", Flat(new Color(0.27f, 0.48f, 0.45f), UiColors.JadeLight, 3, 0, 6, 4));
        t.SetFontSize("font_size", "PopupMenu", FontBody);
        t.SetStylebox("slider", "HSlider", Flat(UiColors.BarBg, UiColors.JadeDark, 3, 1, 0, 2));
        t.SetStylebox("grabber_area", "HSlider", Flat(UiColors.Jade, new Color(0, 0, 0, 0), 3, 0, 0, 2));
        t.SetStylebox("grabber_area_highlight", "HSlider", Flat(UiColors.JadeLight, new Color(0, 0, 0, 0), 3, 0, 0, 2));
        return t;
    }

    /// <summary>Gán màu thanh cho ProgressBar theo tên loại (Hp, Mp, Exp, Good).</summary>
    public static void StyleBar(ProgressBar bar, Color fill)
    {
        bar.AddThemeStyleboxOverride("fill", Flat(fill, new Color(0, 0, 0, 0), 3, 0, 0, 0));
    }
}
