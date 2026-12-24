using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Bảng kết quả phụ bản: thắng (thời gian, xếp hạng, thưởng) hoặc thất bại do hết giờ.</summary>
public partial class DungeonResultWindow : GameWindow
{
    private const int Columns = 7, MaxCards = 21;
    private readonly MainController _main;
    private string _name = ""; private bool _success; private int _seconds, _stages, _gold, _chanKhi;
    private readonly VBoxContainer _box = new();

    public DungeonResultWindow(MainController main)
    {
        _main = main;
        WindowId = "dungeon_result"; WindowTitle = "Kết quả phụ bản";
        Centered = true;
        SetContentSize(new Vector2(680, 260));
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
        string summary = _success
            ? $"{UiTextFormatter.Duration(_seconds)}  ·  {_stages} ải  ·  Hạng {Rank(_seconds)}"
            : $"{UiTextFormatter.Duration(_seconds)}  ·  Đã qua {_stages} ải";
        _box.AddChild(ScreenKit.Text(summary, VlktTheme.FontBody, UiColors.TextDim, true, HorizontalAlignment.Center));
        AddDamage();
        AddRewards("Đã nhận", UiColors.GoldBright, _main.Net.ResultRewards.Where(e => !e.Dropped));
        if (AddRewards("Còn dưới đất", UiColors.Accent, _main.Net.ResultRewards.Where(e => e.Dropped)))
        {
            var go = ScreenKit.Big("Đi tới chỗ rơi", () => {
                var target = _main.Net.ResultDropTarget;
                _main.Ui.Windows.Close("dungeon_result");
                _main.Net.SendMoveOrder(target.X, target.Y);
            }, 220);
            go.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            _box.AddChild(go);
        }
        var btns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        btns.AddThemeConstantOverride("separation", 12);
        btns.AddChild(ScreenKit.Big("Đóng", () => _main.Ui.Windows.Close("dungeon_result"), 160));
        if (_success) btns.AddChild(ScreenKit.Big("Rời phụ bản", () => { _main.Net.DoUiAction("leave_dungeon"); _main.Ui.Windows.Close("dungeon_result"); }, 180, true));
        _box.AddChild(btns);
    }

    /// <summary>Mỗi người một dòng: tên, thanh so với người cao nhất, tổng sát thương, DPS, phần trăm.</summary>
    private void AddDamage()
    {
        if (_main.Net.ResultDamage is not { TotalDamage: > 0 } run) return;
        _box.AddChild(ScreenKit.Text("DPS cả lượt", VlktTheme.FontBody, UiColors.GoldBright, true, HorizontalAlignment.Center));
        string selfId = _main.Net.LocalSession?.PlayerId ?? "";
        double longest = run.Players.Max(p => p.Damage);
        var rows = new GridContainer { Columns = 5 };
        rows.AddThemeConstantOverride("h_separation", 12);
        rows.AddThemeConstantOverride("v_separation", 6);
        foreach (var p in run.Players)
        {
            var color = p.PlayerId == selfId ? UiColors.Good : UiColors.Text;
            var name = Cell(DamageSourceLabels.PlayerName(p), 240, color, HorizontalAlignment.Left);
            name.ClipText = true;
            name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            rows.AddChild(name);
            var bar = new ElementDamageBar();
            bar.ShowPlayer(p, longest);
            rows.AddChild(bar);
            rows.AddChild(Cell(DamageSourceLabels.Compact(p.Damage), 80, UiColors.TextDim));
            rows.AddChild(Cell(DamageSourceLabels.Compact(run.DpsOf(p)) + "/s", 90, UiColors.Accent));
            rows.AddChild(Cell($"{run.ShareOf(p) * 100:0}%", 48, color));
        }
        _box.AddChild(rows);
    }

    private static Label Cell(string text, float width, Color color, HorizontalAlignment align = HorizontalAlignment.Right)
    {
        var label = ScreenKit.Text(text, VlktTheme.FontBody, color, true, align);
        label.CustomMinimumSize = new Vector2(width, 0);
        return label;
    }

    private bool AddRewards(string title, Color color, IEnumerable<RewardEntry> entries)
    {
        var list = entries.ToList();
        if (list.Count == 0) return false;
        _box.AddChild(ScreenKit.Text(title, VlktTheme.FontBody, color, true, HorizontalAlignment.Center));
        _box.AddChild(RewardCards.Grid(list, _main, Columns, MaxCards, interactive: true));
        return true;
    }
}
