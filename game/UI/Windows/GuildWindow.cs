using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Bang Hội (H) chuẩn VLKT 2.396:
/// phong cách cuộn giấy tuyên chỉ cổ viền gỗ nâu, thanh tiến độ cống hiến, các tab con (Tổng quan / Thành viên / Phúc lợi)
/// và chân trang Lệnh Bài Bang Hội + nút hành động.
/// </summary>
public partial class GuildWindow : GameWindow
{
    private readonly MainController _main;
    private Label _guildHeader = null!;
    private Label _levelLine = null!;
    private Label _contribLine = null!;
    private Label _fundLine = null!;
    private ProgressBar _expBar = null!;
    private Label _badgeFooter = null!;
    private VBoxContainer _tabContent = null!;
    private int _activeTab;
    private readonly Button[] _tabBtns = new Button[3];

    public GuildWindow(MainController main)
    {
        _main = main;
        WindowId = "guild"; WindowTitle = "Bang Hội";
        ChromeStyle = WindowStyle.Parchment;
        HelpText = "Xem cấp Bang Hội, cống hiến, ngân quỹ và Lệnh Bài Bang Hội. Gặp Sứ Giả Bang Hội tại Biện Kinh để nhận nhiệm vụ Bang.";
        SetContentSize(new Vector2(460, 360));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        Body.AddChild(root);

        // Thanh tab con trên giấy cổ
        var tabRow = new HBoxContainer();
        tabRow.AddThemeConstantOverride("separation", 6);
        string[] names = { "Tổng Quan", "Thành Viên", "Phúc Lợi" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = new Button { Text = names[i], SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 28), FocusMode = FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
            b.AddThemeStyleboxOverride("normal", VlktTheme.Flat(UiColors.ParchmentDark, UiColors.WoodBorder, 3, 1, 8, 4));
            b.AddThemeStyleboxOverride("hover", VlktTheme.Flat(UiColors.Parchment, UiColors.WoodHeader, 3, 1, 8, 4));
            b.AddThemeColorOverride("font_color", UiColors.InkText);
            b.Pressed += () => { _activeTab = idx; Refresh(); };
            _tabBtns[i] = b;
            tabRow.AddChild(b);
        }
        root.AddChild(tabRow);

        // Vùng nội dung chính trên giấy tuyên chỉ
        var contentPanel = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        contentPanel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.ParchmentDark, new Color(UiColors.WoodBorder, 0.55f), 4, 1, 14, 12));
        _tabContent = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _tabContent.AddThemeConstantOverride("separation", 6);
        contentPanel.AddChild(_tabContent);
        root.AddChild(contentPanel);

        // Khởi tạo các nhãn cho tab Tổng Quan
        _guildHeader = MakeInkNote("", VlktTheme.FontHeader, UiColors.InkText, HorizontalAlignment.Center);
        _levelLine = MakeInkLabel("", VlktTheme.FontBody, UiColors.InkRed, HorizontalAlignment.Center);
        _contribLine = MakeInkNote("", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Center);
        _fundLine = MakeInkLabel("", VlktTheme.FontSmall, UiColors.InkBlue, HorizontalAlignment.Center);
        _expBar = new ProgressBar { CustomMinimumSize = new Vector2(0, 14), ShowPercentage = false, MaxValue = 1000 };
        VlktTheme.StyleBar(_expBar, UiColors.WoodBorder);

        // Chân trang: Lệnh Bài Bang Hội (icon gốc) + nút hành động
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 8);
        var badgeIcon = new TextureRect
        {
            Texture = UiAssets.Load("icons/shop/BTNButtonIcon_nhanthuongbanghoi.png"),
            CustomMinimumSize = new Vector2(24, 24),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        foot.AddChild(badgeIcon);
        _badgeFooter = MakeInkLabel("Lệnh Bài Bang Hội: 0", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Left);
        _badgeFooter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _badgeFooter.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_badgeFooter);

        var questBtn = MakeWoodButton("Nhiệm vụ Bang", () =>
        {
            _main.Ui.Windows.Open("quests");
            ToastService.Show("Gặp Sứ Giả Bang Hội tại Biện Kinh để nhận nhiệm vụ cống hiến.", ToastKind.Info, 4);
        });
        foot.AddChild(questBtn);
        root.AddChild(foot);
    }

    private const float NoteWidth = 400;

    /// <summary>Dòng chữ dài trong tab: tự xuống dòng ở bề rộng của khung giấy.</summary>
    private static Label MakeInkNote(string text, int size, Color col, HorizontalAlignment align)
    {
        var l = MakeInkLabel(text, size, col, align);
        l.CustomMinimumSize = new Vector2(NoteWidth, 0);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    private static Label MakeInkLabel(string text, int size, Color col, HorizontalAlignment align)
    {
        var l = new Label { Text = text, HorizontalAlignment = align };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", col);
        return l;
    }

    private static Button MakeWoodButton(string text, System.Action onClick)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(130, 30), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.AddThemeColorOverride("font_color", UiColors.GoldBright);
        b.AddThemeStyleboxOverride("normal", VlktTheme.Flat(UiColors.WoodHeader, UiColors.WoodBorder, 4, 1, 10, 4));
        b.AddThemeStyleboxOverride("hover", VlktTheme.Flat(UiColors.WoodBorder, UiColors.GoldBright, 4, 1, 10, 4));
        b.Pressed += () => onClick();
        return b;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _tabContent == null) return;
        var p = s.Progression;

        for (int i = 0; i < 3; i++)
            _tabBtns[i].AddThemeColorOverride("font_color", i == _activeTab ? UiColors.InkRed : UiColors.InkDim);

        foreach (var c in _tabContent.GetChildren())
        {
            _tabContent.RemoveChild(c);
            if (c != _guildHeader && c != _levelLine && c != _contribLine && c != _fundLine && c != _expBar) c.QueueFree();   // năm nhãn này dùng lại
        }

        int gLevel = p.GuildLevel;
        string gName = gLevel == 0 ? "Chưa Có Bang Hội" : p.GuildName;
        long nextCap = GuildRank.RequiredFor(gLevel + 1);
        _badgeFooter.Text = $"Lệnh Bài Bang Hội: {p.GuildTokens}";

        if (_activeTab == 0)
        {
            _guildHeader.Text = gName;
            _levelLine.Text = $"- Bang hội cấp {gLevel}";
            _contribLine.Text = $"- Cống hiến bang: {UiTextFormatter.Number(p.HiepNghia)}  /  Cống hiến tăng cấp: {UiTextFormatter.Number(nextCap)}";
            _fundLine.Text = $"- Ngân quỹ bang: {UiTextFormatter.Number(p.GuildFund)}";
            _expBar.MaxValue = nextCap;
            _expBar.Value = Mathf.Clamp(p.HiepNghia, 0, nextCap);

            _tabContent.AddChild(_guildHeader);
            _tabContent.AddChild(_levelLine);
            _tabContent.AddChild(_contribLine);
            _tabContent.AddChild(_expBar);
            _tabContent.AddChild(_fundLine);
            var note = MakeInkNote("Hoạt bát, phụ bản, nhiệm vụ và yến tiệc bang hội đều cho cống hiến bang. Đủ 1.000 điểm là có bang hội cấp 1.", VlktTheme.FontTiny, UiColors.InkDim, HorizontalAlignment.Center);
            _tabContent.AddChild(note);
        }
        else if (_activeTab == 1)
        {
            _tabContent.AddChild(MakeInkNote($"Danh Sách Thành Viên — {gName}", VlktTheme.FontBody, UiColors.InkText, HorizontalAlignment.Center));
            _tabContent.AddChild(MakeInkNote($"• {s.Entity.Name}  ·  Cấp {s.Entity.Level}  ·  {(gLevel > 0 ? "Bang Chủ" : "Tự Do")}", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Left));
            _tabContent.AddChild(MakeInkNote("Mời đồng đội qua phòng Co-op để cùng tham gia hoạt động Bang Hội.", VlktTheme.FontTiny, UiColors.InkDim, HorizontalAlignment.Left));
        }
        else
        {
            _tabContent.AddChild(MakeInkLabel("Phúc Lợi Cấp Bang Hội", VlktTheme.FontBody, UiColors.InkRed, HorizontalAlignment.Center));
            _tabContent.AddChild(MakeInkNote($"• Cấp 3+: Phá địch và Vô cụ tăng {(GuildRank.BonusPct(3) * 100):0}%, mỗi cấp sau thêm 3%. Đang có: {(GuildRank.BonusPct(gLevel) * 100):0}%.", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Left));
            _tabContent.AddChild(MakeInkNote($"• Cấp {GuildQuestRules.MinGuildLevel}+: nhận nhiệm vụ bang hội.", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Left));
            _tabContent.AddChild(MakeInkNote("• Cấp 2 đến 10: mỗi cấp nhận một lần thưởng vàng, thiên thạch và ngân quỹ; mở thêm hàng ở cửa hàng bang.", VlktTheme.FontSmall, UiColors.InkText, HorizontalAlignment.Left));
        }
    }
}
