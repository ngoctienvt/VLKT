using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Theo dõi tối đa 3 nhiệm vụ đang làm (kèm tiến độ). Bấm vào để mở sổ nhiệm vụ.</summary>
public partial class QuestTracker : PanelContainer
{
    public Action? OnClicked;
    /// <summary>Chỉ đường nhiệm vụ cốt truyện (gán khi thế giới đã nạp).</summary>
    public StoryQuestGuide? Guide;
    /// <summary>Vị trí nhân vật trên bản đồ Godot (x, z).</summary>
    public Func<Vector2?>? PlayerPos;
    /// <summary>Điểm cần tới của các chuỗi cốt truyện đang làm (minimap vẽ dấu).</summary>
    public IReadOnlyList<Vector2> TargetPoints { get; private set; } = Array.Empty<Vector2>();
    private readonly RichTextLabel _text = new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(230, 0) };
    private string _last = "";
    /// <summary>Nút đi nhanh của nhiệm vụ Sư Môn: "target" = bãi quái, "master" = Chưởng Môn.</summary>
    public Action<string>? SuMonTravel;
    private Button _toTarget = null!, _toMaster = null!, _auto = null!;
    /// <summary>Bật / tắt tự làm Sư Môn và cho biết đang bật hay không.</summary>
    public Action? ToggleAuto;
    public Func<bool>? AutoRunning;

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _text.AddThemeFontSizeOverride("normal_font_size", VlktTheme.FontSmall);
        _text.AddThemeFontSizeOverride("bold_font_size", VlktTheme.FontSmall);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddChild(_text);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 6);
        _toTarget = ScreenKit.Small("Tới bãi quái", () => SuMonTravel?.Invoke("target"), 110);
        _toMaster = ScreenKit.Small("Về sư môn", () => SuMonTravel?.Invoke("master"), 110);
        // Không giữ tiêu điểm bàn phím: phím kỹ năng / Space phải tới nhân vật.
        _auto = ScreenKit.Small("Tự làm", () => ToggleAuto?.Invoke(), 90);
        foreach (var b in new[] { _toTarget, _toMaster, _auto }) { b.FocusMode = FocusModeEnum.None; row.AddChild(b); }
        TooltipService.Attach(_toTarget, "Xa Phu đưa tới gần mục tiêu Sư Môn rồi tự chạy tới (niệm 3 giây)");
        TooltipService.Attach(_toMaster, "Xa Phu đưa về Chưởng Môn (niệm 3 giây)");
        TooltipService.Attach(_auto, "Auto tự nhận, đánh, trả nhiệm vụ Sư Môn liên tục. Bấm lần nữa để dừng.");
        box.AddChild(row);
        AddChild(box);
        GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) OnClicked?.Invoke(); };
        TooltipService.Attach(this, () => $"Bấm để mở bảng Nhiệm Vụ (phím {Keybinds.Label("quests")})");
    }

    public void Refresh(PlayerSession s, ContentDatabase content)
    {
        var sb = new StringBuilder();
        int shown = 0;
        var extra = RepeatableQuestTracker.Lines(s.Progression.Repeatable, id =>
            Guide?.UnitName(id) ?? content.Sandbox?.Units.GetValueOrDefault(id)?.Name ?? id);
        var targets = new List<Vector2>();
        var suMon = s.Progression.Repeatable;
        bool suMonHunting = suMon.SuMonActive && suMon.SuMonRemaining > 0;
        string? suMonUnit = suMonHunting ? SuMonRules.TargetUnit(suMon) : suMon.SuMonActive ? Core.SuMonTravel.MasterOf(s.Entity.SectId) : null;
        string suMonWay = "";
        if (suMonUnit != null && PlayerPos?.Invoke() is { } here && Guide?.Nearest(suMonUnit, here) is { } spot)
        {
            targets.Add(spot);
            suMonWay = $" [color=#{UiColors.Hex(UiColors.Link)}]({StoryQuestGuide.Bearing(here, spot)})[/color]";
        }
        _toTarget.Visible = suMonHunting;
        bool running = AutoRunning?.Invoke() == true;
        _auto.Visible = !string.IsNullOrEmpty(s.Entity.SectId);
        _auto.Text = running ? "Dừng Auto" : "Tự làm";
        _auto.Modulate = running ? UiColors.GoldBright : Colors.White;
        _toMaster.Visible = !string.IsNullOrEmpty(s.Entity.SectId) && !suMonHunting;
        foreach (var (title, detail) in extra)
        {
            if (shown++ >= 3) break;
            string way = title == RepeatableQuestTracker.SuMonTitle ? suMonWay : "";
            sb.Append(shown > 1 ? "\n" : "").Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{title}[/color][/b]\n  {detail}{way}");
        }
        if (Guide != null)
        {
            var me = PlayerPos?.Invoke();
            foreach (var (_, title, lines) in Guide.Active(s))
            {
                // Mục tiêu đầu tiên chưa xong là việc cần làm ngay: kèm hướng đi và dấu trên minimap.
                var main = lines.FirstOrDefault(l => !l.Done && !l.Blocked && l.Target != null);
                if (main != null && me is { } from && Guide.Nearest(main.Target!, from) is { } at) targets.Add(at);
                if (shown++ >= 3) continue;
                sb.Append(shown > 1 ? "\n" : "").Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{title}[/color][/b]");
                if (lines.Count == 0) sb.Append($"\n  [color=#9fb5b0]Mở bảng Nhiệm Vụ ({Keybinds.Label("quests")}) để xem diễn biến[/color]");
                foreach (var l in lines)
                {
                    string col = l.Done ? UiColors.Hex(UiColors.Good) : l.Blocked ? UiColors.Hex(UiColors.Warn) : "e8e2cf";
                    sb.Append($"\n  [color=#{col}]{(l.Done ? "✔" : "▸")} {l.Text}[/color]");
                    if (l == main && me is { } p && Guide.Nearest(l.Target!, p) is { } t)
                        sb.Append($" [color=#{UiColors.Hex(UiColors.Link)}]({StoryQuestGuide.Bearing(p, t)})[/color]");
                }
            }
        }
        TargetPoints = targets;
        string text = shown == 0 ? "[color=#9fb5b0]Chưa nhận nhiệm vụ nào.\nNói chuyện với NPC có dấu ! để nhận.[/color]" : sb.ToString();
        if (text != _last) { _last = text; _text.Text = text; }
    }
}
