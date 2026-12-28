using System.Collections.Generic;
using Godot;
using VLKT.AutoPlay;
using VLKT.Core;
using VLKT.Core.AutoPlay;

namespace VLKT.UI;

/// <summary>Bảng nhỏ dưới theo dõi nhiệm vụ, chỉ hiện khi đang treo máy: đang làm gì, tốc độ làm nhiệm vụ và lên kinh nghiệm.</summary>
public partial class AutoStatusPanel : PanelContainer
{
    private readonly Label _text = new() { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(230, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private Button _pause = null!, _pull = null!;
    private readonly AutoModePicker _mode = new() { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(226, 34), TooltipText = "Chọn việc cho Auto, hoặc chọn tên đồng đội để theo sau." };
    private AutoPlayDriver? _auto;

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _text.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddChild(_mode);
        box.AddChild(_text);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        _pause = ScreenKit.Small("Tạm dừng", () => _auto?.TogglePause(), 110);
        var stop = ScreenKit.Small("Dừng Auto", () => _auto?.SetTier(AutoPlayTier.Off), 110);
        foreach (var b in new[] { _pause, stop }) { b.FocusMode = FocusModeEnum.None; row.AddChild(b); }
        box.AddChild(row);
        _pull = ScreenKit.Small("Gom quái: Bật", () => _auto?.SetPull(!_auto.PullOn), 226);
        _pull.FocusMode = FocusModeEnum.None;
        _pull.TooltipText = "Kéo nhiều quái lại rồi mới tung chiêu diện rộng. Nhân vật còn yếu thì nên tắt.";
        box.AddChild(_pull);
        AddChild(box);
    }

    public void Refresh(AutoPlayDriver auto)
    {
        _auto = auto;
        Visible = auto.Config.Tier == AutoPlayTier.Afk;
        if (!Visible) return;
        _mode.Refresh(auto);
        double now = _auto.NowSeconds;
        var lines = new List<string> { "Auto: " + _auto.ActivityText() };
        if (_auto.ActiveTask == AutoTaskKind.DaTau) lines.Add($"Dã Tẩu · {_auto.DaTau.Quest.DaTauDone}/{DaTauRules.RoundLength} · {_auto.DaTau.Quest.DaTauPoints} điểm");
        if (_auto.ActiveTask == AutoTaskKind.SuMon)
        {
            double perHour = _auto.SuMon.QuestsPerHour(now);
            lines.Add($"Xong {_auto.SuMon.Completed} nhiệm vụ" + (perHour > 0 ? $" · {perHour:F0}/giờ" : ""));
        }
        if (_auto.State.Pull.AverageHits > 1) lines.Add($"Mỗi lượt gom trúng khoảng {_auto.State.Pull.AverageHits:F1} con");
        long exp = _auto.Stats.ExpPerHour(now);
        if (exp > 0) lines.Add($"{UiTextFormatter.Number(exp)} kinh nghiệm/giờ");
        _text.Text = string.Join("\n", lines);
        _pull.Text = _auto.PullOn ? "Gom quái: Bật" : "Gom quái: Tắt";
        _pause.Text = _auto.Paused ? "Tiếp tục" : "Tạm dừng";
    }
}
