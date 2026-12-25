using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Chi tiết sát thương lên boss phụ bản: chọn boss, chọn người, xem từng kỹ năng kèm màu ngũ hành.</summary>
public partial class BossDpsWindow : GameWindow
{
    private const float PlayersWidth = 270, SourcesWidth = 520, ListHeight = 380, IconSize = 34;
    private readonly MainController _main;
    private readonly HBoxContainer _bosses = new();
    private readonly HBoxContainer _title = new();
    private readonly VBoxContainer _players = new();
    private readonly VBoxContainer _sources = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private int _serial;
    private string? _playerId;

    public BossDpsWindow(MainController main)
    {
        _main = main;
        WindowId = "boss_dps"; WindowTitle = "Sát thương lên boss và quái Thái Hư";
        HelpText = "Đo từ đòn đầu tiên lên boss tới khi boss chết. Thái Hư Huyễn Cảnh không có boss nên đo cả đợt quái của mỗi ải. DPS = tổng sát thương chia thời gian trận. " + DamageSourceLabels.Legend
            + " Đánh boss hoặc ải kế tiếp thì bảng cũ bị xoá.";
        SetContentSize(new Vector2(PlayersWidth + SourcesWidth + 50, ListHeight + 110));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        _bosses.AddThemeConstantOverride("separation", 6);
        _title.AddThemeConstantOverride("separation", 6);
        root.AddChild(_bosses);
        root.AddChild(_title);

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 12);
        _players.CustomMinimumSize = new Vector2(PlayersWidth, 0);
        _players.AddThemeConstantOverride("separation", 6);
        columns.AddChild(_players);
        columns.AddChild(new VSeparator());
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(SourcesWidth, ListHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _sources.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_sources);
        columns.AddChild(scroll);
        root.AddChild(columns);
        root.AddChild(Legend());
        Body.AddChild(root);

        _main.Net.OnBossMetersChanged += RefreshIfVisible;
        TreeExiting += () => _main.Net.OnBossMetersChanged -= RefreshIfVisible;
        Refresh();
    }

    /// <summary>Mở từ bảng trên HUD: xem đúng người vừa bấm, ở boss mà HUD đang hiện.</summary>
    public void ShowPlayer(string playerId)
    {
        _playerId = playerId;
        _serial = 0;
        Refresh();
    }

    private void RefreshIfVisible() { if (Visible) Refresh(); }

    public override void Refresh()
    {
        if (Body == null) return;
        Clear(_bosses); Clear(_title); Clear(_players); Clear(_sources);
        var meters = _main.Net.BossMeters;
        _bosses.Visible = meters.Count > 1;
        if (meters.Count == 0)
        {
            _sources.AddChild(ScreenKit.Wrapped("Chưa có số liệu. Vào phụ bản và đánh boss, hoặc đánh quái Thái Hư, bảng sẽ tự đo.", SourcesWidth - 20, VlktTheme.FontBody, UiColors.TextDim));
            return;
        }
        var meter = meters.FirstOrDefault(m => m.Serial == _serial) ?? meters.LastOrDefault(m => !m.Ended) ?? meters[^1];
        foreach (var m in meters) _bosses.AddChild(BossTab(m, m == meter));
        FillTitle(meter);

        string self = _main.Net.LocalSession?.PlayerId ?? "";
        var player = meter.Players.FirstOrDefault(p => p.PlayerId == (_playerId ?? self)) ?? meter.Players[0];
        double longest = meter.Players.Max(p => p.Damage);
        foreach (var p in meter.Players) _players.AddChild(PlayerRow(meter, p, longest, p == player, p.PlayerId == self && self.Length > 0));
        FillSources(player);
    }

    private Control BossTab(BossMeterDto meter, bool on)
    {
        var b = ScreenKit.Small(meter.BossName, () => { _serial = meter.Serial; CallDeferred(nameof(Refresh)); });
        if (on) b.AddThemeColorOverride("font_color", UiColors.Accent);
        return b;
    }

    private void FillTitle(BossMeterDto meter)
    {
        if (meter.BossElement != ElementType.VoHe)
        {
            var icon = new ElementIcon();
            icon.Show(meter.BossElement, 16);
            _title.AddChild(icon);
        }
        var name = ScreenKit.Text($"{meter.BossName} · hệ {UiTextFormatter.Element(meter.BossElement)}", VlktTheme.FontBody, UiColors.GoldBright, true);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.AddChild(name);
        _title.AddChild(ScreenKit.Text($"{DamageSourceLabels.Clock(meter)} · Tổng {DamageSourceLabels.Compact(meter.TotalDamage)}",
            VlktTheme.FontBody, meter.Killed ? UiColors.Good : UiColors.Text));
    }

    private Control PlayerRow(BossMeterDto meter, BossMeterPlayerDto p, double longest, bool selected, bool self)
    {
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        card.AddThemeStyleboxOverride("panel", VlktTheme.Flat(selected ? UiColors.JadeDark : UiColors.PanelDark,
            selected ? UiColors.Accent : UiColors.JadeDark, 4, 1, 8, 5));
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        v.AddThemeConstantOverride("separation", 2);
        v.AddChild(Pair(DamageSourceLabels.PlayerName(p), DamageSourceLabels.Percent(meter.ShareOf(p)), VlktTheme.FontBody, self ? UiColors.Good : UiColors.Text));
        var bar = new ElementDamageBar();
        bar.ShowPlayer(p, longest);
        v.AddChild(bar);
        v.AddChild(Pair(DamageSourceLabels.Compact(p.Damage), DamageSourceLabels.Compact(meter.DpsOf(p)) + "/s", VlktTheme.FontSmall, UiColors.TextDim));
        card.AddChild(v);
        card.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            card.AcceptEvent();
            _playerId = p.PlayerId;
            CallDeferred(nameof(Refresh));
        };
        return card;
    }

    private void FillSources(BossMeterPlayerDto player)
    {
        if (player.Sources.Count == 0)
        {
            _sources.AddChild(ScreenKit.Text("Chưa gây sát thương lên mục tiêu này.", VlktTheme.FontBody, UiColors.TextDim));
            return;
        }
        double longest = player.Sources[0].Damage;
        foreach (var s in player.Sources)
        {
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(SourceIcon(s.Tag));
            var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            v.AddThemeConstantOverride("separation", 2);
            string mult = DamageTag.RelationOf(s.Tag.ElementMult) is ElementRelation.Advantage or ElementRelation.Disadvantage
                ? $"  ×{DamageSourceLabels.Mult(s.Tag)}" : "";
            v.AddChild(Pair(DamageSourceLabels.Name(_main.Content, s.Tag) + mult,
                $"{DamageSourceLabels.Compact(s.Damage)}   {DamageSourceLabels.Percent(s.Damage / player.Damage)}", VlktTheme.FontBody, UiColors.Text));
            var bar = new ElementDamageBar { CustomMinimumSize = new Vector2(0, 9) };
            bar.ShowSource(s, longest);
            v.AddChild(bar);
            row.AddChild(v);
            TooltipService.Attach(row, DamageSourceLabels.Explain(s.Tag));
            _sources.AddChild(row);
        }
    }

    /// <summary>Icon của kỹ năng; thiếu ảnh thì hiện chữ cái đầu để các dòng vẫn thẳng hàng.</summary>
    private Control SourceIcon(DamageTag tag)
    {
        var size = new Vector2(IconSize, IconSize);
        if (UiAssets.Load(DamageSourceLabels.IconPath(_main.Content, tag)) is { } texture)
            return new TextureRect
            {
                Texture = texture, CustomMinimumSize = size, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore
            };
        var letter = ScreenKit.Text(DamageSourceLabels.Name(_main.Content, tag)[..1], VlktTheme.FontBody, UiColors.GoldBright, true, HorizontalAlignment.Center);
        letter.CustomMinimumSize = size;
        letter.VerticalAlignment = VerticalAlignment.Center;
        letter.MouseFilter = MouseFilterEnum.Ignore;
        return letter;
    }

    private static Control Pair(string left, string right, int size, Color color)
    {
        var h = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var l = ScreenKit.Text(left, size, color);
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        l.ClipText = true;
        l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        l.MouseFilter = MouseFilterEnum.Ignore;
        var r = ScreenKit.Text(right, size, color, false, HorizontalAlignment.Right);
        r.MouseFilter = MouseFilterEnum.Ignore;
        h.AddChild(l); h.AddChild(r);
        return h;
    }

    private static Control Legend()
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 6);
        foreach (var (color, text) in new[]
        {
            (UiColors.ElementAdvantage, "Có lợi (khắc mục tiêu)"), (UiColors.ElementNeutral, "Trung tính"), (UiColors.ElementDisadvantage, "Bất lợi (bị khắc)")
        })
        {
            h.AddChild(new ColorRect { Color = color, CustomMinimumSize = new Vector2(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter });
            h.AddChild(ScreenKit.Text(text + "   ", VlktTheme.FontSmall, UiColors.TextDim));
        }
        return h;
    }

    private static void Clear(Node n)
    {
        foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
    }
}
