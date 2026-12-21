using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Danh hiệu (map gốc: bảng nút danhhieubutton, bL4s). Đủ điều kiện thì bấm "Kích hoạt" để nhận thuộc tính vĩnh viễn;
/// danh hiệu đã kích hoạt có thể chọn hiển thị (zq9), bấm lại để tắt.
/// </summary>
public partial class TitleWindow : GameWindow
{
    private readonly MainController _main;
    private Label[] _status = null!;
    private Button[] _act = null!;
    private Label _header = null!;

    public TitleWindow(MainController main)
    {
        _main = main;
        WindowId = "titles"; WindowTitle = "Danh Hiệu";
        HelpText = "Mỗi danh hiệu đạt điều kiện cần bấm Kích hoạt một lần để nhận thuộc tính vĩnh viễn. Danh hiệu đã kích hoạt có thể chọn hiển thị.";
        SetContentSize(new Vector2(560, 460));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 6);
        Body.AddChild(root);
        _header = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Accent);
        root.AddChild(_header);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(list);
        root.AddChild(scroll);
        _status = new Label[TitleRules.Count];
        _act = new Button[TitleRules.Count];
        foreach (var d in TitleRules.All)
        {
            int idx = d.Index;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddChild(ScreenKit.Text(d.Name, VlktTheme.FontSmall, UiColors.GoldBright));
            var cond = ScreenKit.Text(d.Condition + (d.Effect.Length > 0 ? "\n" + d.Effect : ""), VlktTheme.FontTiny, UiColors.TextDim);
            cond.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            text.AddChild(cond);
            row.AddChild(text);
            _status[idx - 1] = ScreenKit.Text("", VlktTheme.FontTiny, UiColors.TextDim);
            _status[idx - 1].CustomMinimumSize = new Vector2(70, 0);
            row.AddChild(_status[idx - 1]);
            var b = new Button { CustomMinimumSize = new Vector2(96, 26), FocusMode = Control.FocusModeEnum.None };
            b.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
            b.Pressed += () => Press(idx);
            _act[idx - 1] = b;
            row.AddChild(b);
            list.AddChild(row);
        }
    }

    private void Press(int idx)
    {
        var p = _main.Net.LocalSession?.Progression;
        if (p == null) return;
        _main.Net.DoUiAction("danh_hieu", TitleRules.Owns(p, idx) ? "display" : "activate", "", idx);
    }

    public override void Refresh()
    {
        var p = _main.Net.LocalSession?.Progression;
        if (p == null || _status == null) return;
        _header.Text = $"Đã kích hoạt {p.Titles.Count}/{TitleRules.Count}"
            + (p.DisplayTitle > 0 ? $"  ·  Đang hiển thị: {TitleRules.Get(p.DisplayTitle).Name}" : "");
        foreach (var d in TitleRules.All)
        {
            int i = d.Index - 1;
            bool own = TitleRules.Owns(p, d.Index), ok = TitleRules.Eligible(p, d.Index, _main.Net.LocalSession?.Entity.Level ?? 0);
            _status[i].Text = own ? "Đã kích hoạt" : $"{System.Math.Min(TitleRules.Progress(p, d), d.Need)}/{d.Need}";
            _status[i].Modulate = own ? UiColors.GoldBright : ok ? UiColors.JadeLight : UiColors.TextDim;
            _act[i].Text = own ? (p.DisplayTitle == d.Index ? "Tắt hiển thị" : "Hiển thị") : "Kích hoạt";
            _act[i].Disabled = !own && !ok;
        }
    }

    private double _tick;

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!Visible || (_tick += delta) < 0.5) return;
        _tick = 0;
        Refresh();
    }
}
