using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Dòng giờ phó bản nằm trên cùng bảng DPS ở góc phải: vàng, cam khi còn 5 phút, đỏ nhấp nháy khi còn 1 phút.
/// Máy khách chỉ nhận trạng thái theo nhịp nên giữa hai nhịp tự đếm tiếp.
/// </summary>
public partial class DungeonClockPanel : VBoxContainer
{
    private const int ClockFont = 20;
    private readonly Label _title = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Text, true);
    private readonly Label _time = ScreenKit.Text("00:00", ClockFont, UiColors.GoldBright, true, HorizontalAlignment.Right);
    private readonly Label _note = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Warn, true);
    private DungeonStateDto? _state;
    private double _remaining, _boss, _next, _blink;
    private string _run = "";
    private DungeonClockLevel _warned;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var l in new[] { _title, _time, _note }) l.MouseFilter = MouseFilterEnum.Ignore;
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_title);
        row.AddChild(_time);
        AddChild(row);
        AddChild(_note);
    }

    /// <summary>Đồng hồ chỉ hiện cho người đang ở trong phó bản.</summary>
    public void Refresh(DungeonStateDto? d, string zoneId)
    {
        if (d == null || d.Completed || d.Failed || d.ZoneId != zoneId) { Visible = false; _state = null; _run = ""; return; }
        if (ReferenceEquals(d, _state)) return;
        // Vào phó bản khác, hoặc ải có giờ riêng đặt lại đồng hồ: bắt đầu nhắc lại từ mức hiện tại.
        if (_run != d.DungeonId || d.Remaining > _remaining + 5) _warned = DungeonClock.LevelOf(d.Remaining);
        _run = d.DungeonId;
        _state = d;
        (_remaining, _boss, _next) = (d.Remaining, d.BossRemaining, d.NextStageIn);
        Visible = true;
        Draw();
    }

    public override void _Process(double delta)
    {
        if (_state is not { } d || !Visible) return;
        _blink += delta;
        if (!d.ClockPaused)
        {
            _remaining = System.Math.Max(0, _remaining - delta);
            if (!d.TimeoutCompletes && DungeonClock.WarningFor(_warned, _remaining) is { } warning)
            {
                _warned = DungeonClock.LevelOf(_remaining);
                ToastService.Show(warning, ToastKind.Error, 4);
            }
        }
        if (_boss > 0) _boss = System.Math.Max(0, _boss - delta);
        if (_next > 0) _next = System.Math.Max(0, _next - delta);
        Draw();
    }

    private void Draw()
    {
        var d = _state!;
        var level = d.TimeoutCompletes || d.ClockPaused ? DungeonClockLevel.Normal : DungeonClock.LevelOf(_remaining);
        _title.Text = d.ClockPaused ? "Đồng hồ tạm dừng" : d.TimeoutCompletes ? "Kết thúc sau" : level == DungeonClockLevel.Critical ? "SẮP HẾT GIỜ" : "Thời gian phó bản còn";
        _time.Text = DungeonClock.Format(_remaining);
        var color = level switch
        {
            DungeonClockLevel.Critical => UiColors.Error,
            DungeonClockLevel.Warning => UiColors.Warn,
            _ => UiColors.GoldBright
        };
        _time.AddThemeColorOverride("font_color", color);
        _time.Modulate = level == DungeonClockLevel.Critical && _blink % 1 > .6 ? new Color(1, 1, 1, .45f) : Colors.White;
        _note.Text = _next >= 0 && d.WaitingForNextStage ? $"Ải kế bắt đầu sau {System.Math.Ceiling(_next):0} giây"
            : _boss >= 0 ? $"Boss biến mất sau {DungeonClock.Format(_boss)}" : "";
        _note.Visible = _note.Text.Length > 0;
        bool bossSoon = _boss >= 0 && DungeonClock.LevelOf(_boss) == DungeonClockLevel.Critical;
        _note.AddThemeColorOverride("font_color", bossSoon && !d.WaitingForNextStage ? UiColors.Error : UiColors.Warn);
    }
}
