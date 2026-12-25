using System;
using System.Collections.Generic;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Góc trên-phải chuẩn VLKT 2.396:
/// Thanh Tiết Khí đếm ngược tới lần Hạ Vũ Tiên Tử xuất hiện (viền vàng), thanh Chiến Tích và tiến độ Phụ Bản khi đang đi ải.
/// </summary>
public partial class ZoneInfoPanel : VBoxContainer
{
    private readonly Label _term = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.GoldBright, true);
    private readonly Label _clock = ScreenKit.Text("--:--", VlktTheme.FontSmall, UiColors.Text, true, HorizontalAlignment.Right);
    private readonly Label _rank = ScreenKit.Text("Chiến Tích (Tân Thủ)", VlktTheme.FontSmall, UiColors.Good, true, HorizontalAlignment.Center);
    private readonly PanelContainer _dungeonCard = new() { ThemeTypeVariation = "HudPanel", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _dungeon = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Warn, false, HorizontalAlignment.Center);
    private readonly ChienTichBoard _board = new() { Visible = false };
    private PlayerSession? _session;
    /// <summary>Các dòng bảng Chiến Tích do host gửi (CoopNetworkManager.ChienTich).</summary>
    public Func<IReadOnlyList<ChienTichRow>>? Rows;
    public Func<PlayerSession, long>? Power;
    /// <summary>Số giây lịch Hạ Vũ Tiên Tử đã chạy theo host; null khi chưa nhận được.</summary>
    public Func<double?>? SolarTermElapsed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);

        // Thẻ Tiết Khí & Đồng hồ viền vàng kim
        var timePill = new PanelContainer { ThemeTypeVariation = "GoldPillPanel", CustomMinimumSize = new Vector2(HudRoot.RightColumnWidth, 0), MouseFilter = MouseFilterEnum.Stop };
        var tRow = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        tRow.AddThemeConstantOverride("separation", 8);
        _term.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        tRow.AddChild(_term);
        tRow.AddChild(_clock);
        timePill.AddChild(tRow);
        AddChild(timePill);
        TooltipService.Attach(timePill, () => "[b]Tiết khí[/b]\nĐếm ngược tới lần Hạ Vũ Tiên Tử xuất hiện ở một bản đồ môn phái ngẫu nhiên. Tới gặp để nhận quà Tiết Hạ, mỗi đợt một lần."
            + (SolarTermElapsed?.Invoke() is { } t && SolarTermClock.At(t).FairyPresent ? "\n[color=#7fff00]Hạ Vũ Tiên Tử đang có mặt.[/color]" : ""));

        // Thẻ Chiến Tích (tên khu vực nằm trên khung minimap)
        var rankPill = new PanelContainer { ThemeTypeVariation = "GoldPillPanel", CustomMinimumSize = new Vector2(HudRoot.RightColumnWidth, 0), MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand };
        rankPill.AddChild(_rank);
        AddChild(rankPill);
        // Bấm dòng Chiến Tích để mở/thu bảng như multiboard gốc
        rankPill.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            _board.Visible = !_board.Visible;
            if (_board.Visible && _session != null) _board.Refresh(Rows?.Invoke() ?? Array.Empty<ChienTichRow>(), _session, Power?.Invoke(_session) ?? 0);
            AcceptEvent();
        };
        TooltipService.Attach(rankPill, "[b]Chiến Tích[/b]\nBấm để mở/thu bảng Chiến Tích: cấp, lực chiến, thời gian chơi, hoạt bát của từng người.");
        AddChild(_board);

        // Thẻ thông tin Phụ bản (chỉ hiện khi vào ải)
        _dungeon.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _dungeon.CustomMinimumSize = new Vector2(194, 0);
        _dungeonCard.AddChild(_dungeon);
        AddChild(_dungeonCard);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        if (SolarTermElapsed?.Invoke() is not { } elapsed) { (_term.Text, _clock.Text) = ("Tiết khí", "--:--"); return; }
        var state = SolarTermClock.At(elapsed);
        _term.Text = state.Title;
        _clock.Text = DungeonClock.Format(state.Remaining);
    }

    public void Refresh(PlayerSession s, DungeonStateDto? d)
    {
        string rankName = s.Progression.CongTrang >= 50000 ? "Đô Thống"
            : s.Progression.CongTrang >= 20000 ? "Tướng Quân"
            : s.Progression.CongTrang >= 5000 ? "Hiệu Úy"
            : s.Entity.Level >= 40 ? "Hiệp Khách"
            : "Tân Thủ";
        _rank.Text = $"Chiến Tích ({rankName})";
        _session = s;
        if (_board.Visible) _board.Refresh(Rows?.Invoke() ?? Array.Empty<ChienTichRow>(), s, Power?.Invoke(s) ?? 0);

        if (d == null || d.Completed || d.Failed)
        {
            _dungeonCard.Visible = d != null;
            if (d != null) _dungeon.Text = d.Completed ? $"{d.Name}: hoàn thành!" : $"{d.Name}: thất bại";
            return;
        }
        _dungeonCard.Visible = true;
        string counter;
        if (d.WaitingForNextStage)
            counter = d.NextStageIn >= 0 ? $"Đã dọn xong ải • Ải kế sau {Math.Ceiling(d.NextStageIn):0} giây" : "Đã dọn xong ải • Chờ chuyển ải";
        else if (d.TotalMobs > 0 && d.RemainingMobs > 0 && d.BossSpawned && d.RemainingBosses > 0)
            counter = $"Quái: {d.RemainingMobs}/{d.TotalMobs} • Boss: {d.RemainingBosses}/{d.TotalBosses}";
        else if (d.BossSpawned && d.TotalBosses > 0)
            counter = d.TotalBosses > 1
                ? $"Boss còn lại: {d.RemainingBosses}/{d.TotalBosses}"
                : "Mục tiêu: Tiêu diệt Boss!";
        else if (d.TotalMobs == 0 && d.TotalBosses > 0)
            counter = "Boss chưa xuất hiện";
        else
            counter = $"Mục tiêu còn lại: {d.RemainingMobs}/{d.TotalMobs}";
        string objLine = !string.IsNullOrWhiteSpace(d.ObjectiveText) ? $"\n{d.ObjectiveText}" : "";
        _dungeon.Text = $"{d.Name}\nQuái: {MobRebirthTag.Full(d.ChuyenSinh)}\nẢi {d.Stage}/{d.StageCount}: {d.StageName}\n{counter}{objLine}";
    }
}
