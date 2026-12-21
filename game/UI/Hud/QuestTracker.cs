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
    private readonly RichTextLabel _text = new() { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(230, 0) };
    private string _last = "";

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _text.AddThemeFontSizeOverride("normal_font_size", VlktTheme.FontSmall);
        _text.AddThemeFontSizeOverride("bold_font_size", VlktTheme.FontSmall);
        AddChild(_text);
        GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) OnClicked?.Invoke(); };
        TooltipService.Attach(this, "Bấm để mở Sổ Nhiệm Vụ (J)");
    }

    public void Refresh(PlayerSession s, ContentDatabase content)
    {
        var sb = new StringBuilder();
        int shown = 0;
        foreach (var q in s.Quests.Where(q => !q.TurnedIn))
        {
            if (!content.Quests.TryGetValue(q.QuestId, out var def)) continue;
            if (shown++ >= 3) break;
            sb.Append(shown > 1 ? "\n" : "").Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{def.Title}[/color][/b]");
            if (q.Completed) { sb.Append($"\n  [color=#{UiColors.Hex(UiColors.Good)}]Hoàn thành — về trả nhiệm vụ[/color]"); continue; }
            foreach (var o in def.Objectives)
            {
                int have = Math.Min(q.Counts.GetValueOrDefault(o.TargetId, 0), o.RequiredCount);
                sb.Append($"\n  {ObjectiveText(o, content)}: {have}/{o.RequiredCount}");
            }
        }
        var extra = RepeatableQuestTracker.Lines(s.Progression.Repeatable, id =>
            content.Sandbox?.Units.GetValueOrDefault(id)?.Name ?? id);
        if (content.Story != null) extra.AddRange(StoryQuestRules.TrackerLines(content.Story, s.Progression));
        foreach (var (title, detail) in extra)
        {
            if (shown++ >= 3) break;
            sb.Append(shown > 1 ? "\n" : "").Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{title}[/color][/b]\n  {detail}");
        }
        string text = shown == 0 ? "[color=#9fb5b0]Chưa nhận nhiệm vụ nào.\nNói chuyện với NPC có dấu ! để nhận.[/color]" : sb.ToString();
        if (text != _last) { _last = text; _text.Text = text; }
    }

    private static string ObjectiveText(QuestObjectiveDef o, ContentDatabase c) => o.Kind switch
    {
        "kill" => "Hạ " + (c.Mobs.TryGetValue(o.TargetId, out var m) ? m.Name : "quái"),
        "collect" => "Thu thập " + (c.Items.TryGetValue(o.TargetId, out var it) ? it.Name : "vật phẩm"),
        "talk" => "Gặp NPC",
        "dungeon" => "Hoàn thành " + UiTextFormatter.Dungeon(c, o.TargetId),
        _ => "Mục tiêu",
    };
}
