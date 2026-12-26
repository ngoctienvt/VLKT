using System;
using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Khung chat (dưới-trái): tab Tất cả / Đội / Sự kiện / Thưởng / Hệ thống, Enter để gõ, mờ dần khi không dùng.
/// Lệnh test (-sm, -nc, -save, /test...) vẫn gửi nguyên văn lên máy chủ; riêng /help xử lý tại chỗ.
/// </summary>
public partial class ChatBox : PanelContainer
{
    public const string Placeholder = "Enter để chat, /help để xem lệnh";
    public static readonly Vector2 BoxSize = new(440, 250);
    public Action<string>? Submit;

    private readonly string[] _tabs = { "Tất cả", "Đội", "Sự kiện", "Thưởng", "Hệ thống" };   // sau "Tất cả" là đúng thứ tự ChatChannel
    private readonly RichTextLabel[] _logs = new RichTextLabel[5];
    private TabBar _bar = null!;
    private LineEdit _input = null!;
    private double _idle;
    private bool _hover;

    public bool InputFocused => _input != null && _input.HasFocus();

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.03f, 0.06f, 0.07f, 0.88f), UiColors.JadeDark, 4, 1, 6, 6));
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = BoxSize;
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        v.AddThemeConstantOverride("separation", 4);
        _bar = new TabBar { TabCloseDisplayPolicy = TabBar.CloseButtonDisplayPolicy.ShowNever, FocusMode = FocusModeEnum.None };
        _bar.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        foreach (var t in _tabs) _bar.AddTab(t);
        _bar.TabChanged += _ => ShowTab();
        v.AddChild(_bar);
        var holder = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        for (int i = 0; i < _logs.Length; i++)
        {
            var l = new RichTextLabel { BbcodeEnabled = true, ScrollFollowing = true, MouseFilter = MouseFilterEnum.Pass, Visible = i == 0 };
            l.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            l.AddThemeFontSizeOverride("normal_font_size", VlktTheme.FontSmall);
            l.AddThemeFontSizeOverride("bold_font_size", VlktTheme.FontSmall);
            l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
            l.AddThemeConstantOverride("outline_size", 3);
            _logs[i] = l;
            holder.AddChild(l);
        }
        v.AddChild(holder);
        _input = new LineEdit { PlaceholderText = Placeholder, CustomMinimumSize = new Vector2(0, 32), FocusMode = FocusModeEnum.Click };
        _input.TextSubmitted += OnSubmitted;
        v.AddChild(_input);
        AddChild(v);
        MouseEntered += () => _hover = true;
        MouseExited += () => _hover = false;
    }

    public void Add(ChatChannel ch, string bbcode)
    {
        if (string.IsNullOrWhiteSpace(bbcode)) return;
        _logs[0].AppendText(bbcode + "\n");
        _logs[1 + (int)ch].AppendText(bbcode + "\n");
        _idle = 0;
    }

    public void FocusInput() { _input.GrabFocus(); _idle = 0; }
    public void ReleaseInput() => _input.ReleaseFocus();

    private void ShowTab()
    {
        for (int i = 0; i < _logs.Length; i++) _logs[i].Visible = i == _bar.CurrentTab;
    }

    private void OnSubmitted(string text)
    {
        _input.Text = "";
        _input.ReleaseFocus();
        string t = text.Trim();
        if (t.Length == 0) return;
        if (t.Equals("/help", StringComparison.OrdinalIgnoreCase)) { ShowHelp(); return; }
        Submit?.Invoke(t);
    }

    private void ShowHelp()
    {
        Add(ChatChannel.System, "[b][color=#ffd166]Danh sách lệnh[/color][/b]");
        foreach (var (syntax, meaning, example) in ChatCommandHelp.Commands)
            Add(ChatChannel.System, $"[color=#9fe8e0]{syntax}[/color] — {meaning}" + (example.Length > 0 ? $" Ví dụ: [i]{example}[/i]" : ""));
    }

    /// <summary>
    /// Chuột không nằm trên khung thì luôn đứng ở tin mới nhất: ScrollFollowing tắt hẳn sau khi lỡ lăn chuột lên, còn
    /// lúc đang rê chuột vào đọc lại tin cũ thì không bị kéo đi.
    /// </summary>
    private void FollowNewest()
    {
        if (GetGlobalRect().HasPoint(GetGlobalMousePosition())) return;
        var bar = _logs[_bar.CurrentTab].GetVScrollBar();
        bar.Value = bar.MaxValue;
    }

    public override void _Process(double delta)
    {
        _idle = (InputFocused || _hover) ? 0 : _idle + delta;
        FollowNewest();
        float target = _idle > 8 ? 0.55f : 1f;
        Modulate = new Color(1, 1, 1, Mathf.MoveToward(Modulate.A, target, (float)delta * 1.5f));
    }
}
