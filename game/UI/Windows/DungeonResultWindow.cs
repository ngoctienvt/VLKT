using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Bảng kết quả phụ bản: thắng (thời gian, xếp hạng, thưởng) hoặc thất bại do hết giờ.</summary>
public partial class DungeonResultWindow : GameWindow
{
    private readonly MainController _main;
    private string _name = ""; private bool _success; private int _seconds, _stages, _gold, _chanKhi;
    private readonly VBoxContainer _box = new();

    public DungeonResultWindow(MainController main)
    {
        _main = main;
        WindowId = "dungeon_result"; WindowTitle = "Kết quả phụ bản";
        SetContentSize(new Vector2(460, 380));
    }

    private string _reason = "";

    public void SetResult(string name, bool success, int seconds, int stages, int gold, int chanKhi, string reason = "")
    {
        _name = name; _success = success; _seconds = seconds; _stages = stages; _gold = gold; _chanKhi = chanKhi; _reason = reason;
        Refresh();
    }

    protected override void Build()
    {
        _box.AddThemeConstantOverride("separation", 10);
        Body.AddChild(_box);
    }

    /// <summary>Hạng theo tỉ lệ thời gian đã dùng so với giới hạn (30 phút).</summary>
    public static string Rank(int seconds, double limit = 1800) => seconds < limit * 0.4 ? "S" : seconds < limit * 0.7 ? "A" : "B";

    public override void Refresh()
    {
        if (_box == null) return;
        foreach (var c in _box.GetChildren()) { _box.RemoveChild(c); c.QueueFree(); }
        _box.AddChild(ScreenKit.Text(_name, VlktTheme.FontTitle, UiColors.Accent, true, HorizontalAlignment.Center));
        _box.AddChild(ScreenKit.Text(_success ? "HOÀN THÀNH" : $"THẤT BẠI — {(string.IsNullOrEmpty(_reason) ? "Hết giờ" : _reason).ToUpperInvariant()}", VlktTheme.FontHeader, _success ? UiColors.Good : UiColors.Error, true, HorizontalAlignment.Center));
        _box.AddChild(Line("Thời gian", UiTextFormatter.Duration(_seconds)));
        if (_success)
        {
            _box.AddChild(Line("Số ải", $"{_stages}/{_stages}"));
            _box.AddChild(Line("Xếp hạng", Rank(_seconds)));
            if (_gold > 0 || _chanKhi > 0)
                _box.AddChild(Line("Thưởng mỗi người", $"+{_gold} Vàng, +{_chanKhi} Chân Khí"));
            if (_main.Net.ResultDrops.Length > 0)
            {
                var list = ScreenKit.Text("Đồ còn trên đất: " + _main.Net.ResultDrops, VlktTheme.FontBody, UiColors.Accent);
                list.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                list.CustomMinimumSize = new Vector2(420, 0);
                _box.AddChild(list);
                _box.AddChild(ScreenKit.Big("Đi tới chỗ rơi", () => {
                    var target = _main.Net.ResultDropTarget;
                    _main.Ui.Windows.Close("dungeon_result");
                    _main.Net.SendMoveOrder(target.X, target.Y);
                }, 220));
            }
        }
        else _box.AddChild(Line("Đã qua", $"{_stages} ải"));
        var btns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        btns.AddThemeConstantOverride("separation", 12);
        btns.AddChild(ScreenKit.Big("Đóng", () => _main.Ui.Windows.Close("dungeon_result"), 160));
        if (_success) btns.AddChild(ScreenKit.Big("Rời phụ bản", () => { _main.Net.DoUiAction("leave_dungeon"); _main.Ui.Windows.Close("dungeon_result"); }, 180, true));
        _box.AddChild(btns);
    }

    private static Control Line(string k, string v)
    {
        var h = new HBoxContainer();
        var l = ScreenKit.Text(k, VlktTheme.FontBody, UiColors.TextDim); l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        h.AddChild(l); h.AddChild(ScreenKit.Text(v, VlktTheme.FontBody, UiColors.Text, true));
        return h;
    }
}
