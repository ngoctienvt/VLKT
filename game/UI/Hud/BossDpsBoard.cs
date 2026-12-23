using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Bảng DPS gọn trên HUD: mỗi người một dòng số và một thanh màu theo ngũ hành. Hiện boss mới nhất đang đánh,
/// hoặc boss vừa đánh xong. Bấm tiêu đề để thu gọn, bấm một người để xem từng kỹ năng.
/// </summary>
public partial class BossDpsBoard : PanelContainer
{
    private const float BoardWidth = 300, NameWidth = 104;
    private readonly VBoxContainer _box = new() { MouseFilter = MouseFilterEnum.Ignore };
    private IReadOnlyList<BossMeterDto> _meters = Array.Empty<BossMeterDto>();
    private string _selfId = "";

    /// <summary>Mở cửa sổ chi tiết của người có mã này.</summary>
    public Action<string>? OpenDetails;
    public bool HasData => _meters.Count > 0;

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        Visible = false;
        CustomMinimumSize = new Vector2(BoardWidth, 0);
        _box.AddThemeConstantOverride("separation", 3);
        AddChild(_box);
    }

    public void Refresh(IReadOnlyList<BossMeterDto> meters, string selfId)
    {
        (_meters, _selfId) = (meters, selfId);
        Rebuild();
    }

    private void Rebuild()
    {
        foreach (var c in _box.GetChildren()) { _box.RemoveChild(c); c.QueueFree(); }
        if (_meters.Count == 0) { Visible = false; return; }
        var meter = _meters.LastOrDefault(m => !m.Ended) ?? _meters[^1];
        _box.AddChild(Header(meter));
        if (!UiSettings.BossDpsCollapsed)
        {
            double longest = meter.Players.Max(p => p.Damage);
            foreach (var p in meter.Players) _box.AddChild(Row(meter, p, longest));
        }
        ResetSize();
    }

    private Control Header(BossMeterDto meter)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        row.AddThemeConstantOverride("separation", 5);
        row.AddChild(Text(UiSettings.BossDpsCollapsed ? "+" : "−", UiColors.TextDim));
        if (meter.BossElement != ElementType.VoHe)
        {
            var icon = new ElementIcon { MouseFilter = MouseFilterEnum.Ignore };
            icon.Show(meter.BossElement, 13);
            row.AddChild(icon);
        }
        row.AddChild(Clipped(meter.BossName, UiColors.GoldBright));
        row.AddChild(Text(DamageSourceLabels.Clock(meter), meter.Killed ? UiColors.Good : UiColors.TextDim));
        TooltipService.Attach(row, () => "[b]Sát thương lên boss[/b]\nBấm để thu gọn hoặc mở. Bấm tên một người, hoặc phím "
            + $"{Keybinds.Label("boss_dps")}, để xem từng kỹ năng.\n{DamageSourceLabels.Legend}");
        OnClick(row, () =>
        {
            UiSettings.BossDpsCollapsed = !UiSettings.BossDpsCollapsed;
            UiSettings.Save();
            CallDeferred(nameof(Rebuild));
        });
        return row;
    }

    private Control Row(BossMeterDto meter, BossMeterPlayerDto p, double longest)
    {
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        v.AddThemeConstantOverride("separation", 1);
        var color = p.PlayerId.Length == 0 ? UiColors.TextDim : p.PlayerId == _selfId ? UiColors.Good : UiColors.Text;
        var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 4);
        var name = Clipped(DamageSourceLabels.PlayerName(p), color);
        name.CustomMinimumSize = new Vector2(NameWidth, 0);
        line.AddChild(name);
        line.AddChild(Number(DamageSourceLabels.Compact(p.Damage), 66, color));
        line.AddChild(Number(DamageSourceLabels.Compact(meter.DpsOf(p)) + "/s", 72, UiColors.Accent));
        line.AddChild(Number($"{meter.ShareOf(p) * 100:0}%", 36, color));
        v.AddChild(line);
        var bar = new ElementDamageBar();
        bar.ShowPlayer(p, longest);
        v.AddChild(bar);
        OnClick(v, () => OpenDetails?.Invoke(p.PlayerId));
        return v;
    }

    private static void OnClick(Control c, Action action) => c.GuiInput += e =>
    {
        if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
        c.AcceptEvent();
        action();
    };

    private static Label Text(string text, Color color)
    {
        var l = ScreenKit.Text(text, VlktTheme.FontTiny, color, true);
        l.MouseFilter = MouseFilterEnum.Ignore;
        return l;
    }

    private static Label Clipped(string text, Color color)
    {
        var l = Text(text, color);
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        l.ClipText = true;
        l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return l;
    }

    private static Label Number(string text, float width, Color color)
    {
        var l = Text(text, color);
        l.CustomMinimumSize = new Vector2(width, 0);
        l.HorizontalAlignment = HorizontalAlignment.Right;
        return l;
    }
}
