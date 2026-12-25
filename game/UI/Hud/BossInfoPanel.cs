using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Core.Wiki;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>
/// Cẩm nang boss: hiện khi đang chọn một boss. Trên cùng là giai đoạn hiện tại, rồi chỉ số, cơ chế của ải, từng chiêu (trúng thì sao, né thế nào)
/// và luật chung. Bấm tiêu đề để thu gọn; trạng thái thu gọn được nhớ.
/// </summary>
public partial class BossInfoPanel : PanelContainer
{
    private const float PanelWidth = 372, MaxBodyHeight = 560, ReservedBelow = 330;
    private readonly VBoxContainer _body = new() { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, MouseFilter = MouseFilterEnum.Stop };
    private readonly Label _title = Text("", VlktTheme.FontBody, UiColors.GoldBright);
    private readonly Label _fold = Text("−", VlktTheme.FontBody, UiColors.TextDim);
    private readonly Label _phase = Text("", VlktTheme.FontSmall, UiColors.Text);
    private readonly PanelContainer _phaseBox = new() { MouseFilter = MouseFilterEnum.Ignore };
    private string _signature = "", _unit = "";
    private bool _enraged;

    /// <summary>Mở trang wiki của boss này (nơi xuất hiện, phần thưởng).</summary>
    public Action<string>? OpenWiki;

    public override void _Ready()
    {
        ThemeTypeVariation = "HudPanel";
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        CustomMinimumSize = new Vector2(PanelWidth, 0);
        var all = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        all.AddThemeConstantOverride("separation", 5);
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        head.AddThemeConstantOverride("separation", 6);
        _title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _title.ClipText = true;
        _title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        head.AddChild(_fold); head.AddChild(_title);
        TooltipService.Attach(head, "Bấm để thu gọn hoặc mở cẩm nang boss.");
        head.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            head.AcceptEvent();
            UiSettings.BossInfoCollapsed = !UiSettings.BossInfoCollapsed;
            UiSettings.Save();
            _signature = "";
        };
        _phaseBox.AddChild(_phase);
        _body.AddThemeConstantOverride("separation", 5);
        _scroll.AddChild(_body);
        all.AddChild(head); all.AddChild(_phaseBox); all.AddChild(_scroll);
        AddChild(all);
    }

    public void Refresh(ActorInfoStore store, string selectedKey, ContentDatabase content)
    {
        var a = selectedKey.Length == 0 ? null : store.Get(selectedKey);
        if (a is not { Kind: "M", IsBoss: true } || a.Hp <= 0) { Visible = false; _signature = ""; return; }
        // Cuồng Bạo bật ở mốc máu này và chỉ tắt khi máu lên lại trên mốc, nên suy ra từ thanh máu là đủ.
        _enraged = a.MaxHp > 0 && a.Hp / a.MaxHp <= BossRageRules.HpThreshold;
        string signature = $"{selectedKey}|{a.UnitTypeId}|{a.ChuyenSinh}|{a.Element}|{a.MaxHp}|{_enraged}|{UiSettings.BossInfoCollapsed}";
        FitHeight();
        if (signature == _signature) return;
        if (BossGuide.For(content, a.UnitTypeId, a.ChuyenSinh, a.Element) is not { } guide) { Visible = false; return; }
        bool newBoss = _unit != selectedKey;
        (_signature, _unit) = (signature, selectedKey);
        Visible = true;
        Rebuild(guide, a);
        if (newBoss) _scroll.ScrollVertical = 0;
    }

    private void Rebuild(BossGuide g, ActorInfo a)
    {
        bool open = !UiSettings.BossInfoCollapsed;
        _fold.Text = open ? "−" : "+";
        _title.Text = $"Cẩm nang: {a.Name}";
        _phase.Text = _enraged ? $"CUỒNG BẠO: chiêu ×{WikiContext.Num(BossRageRules.SkillMult)}, nhanh hơn 50%" : $"Bình thường. Cuồng Bạo khi còn {BossRageRules.HpThreshold * 100:0}% sinh lực";
        _phase.AddThemeColorOverride("font_color", _enraged ? Colors.White : UiColors.Text);
        _phaseBox.AddThemeStyleboxOverride("panel", _enraged ? VlktTheme.Flat(UiColors.CrimsonDark, UiColors.Crimson, 3, 1, 8, 3) : VlktTheme.Flat(UiColors.JadeDeep, UiColors.JadeDark, 3, 1, 8, 3));
        foreach (var c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); }
        _scroll.Visible = open;
        if (open)
        {
            Section("Chỉ số chính");
            _body.AddChild(Stats(g, a));
            if (g.Mechanics.Count > 0)
            {
                Section("Cơ chế riêng của trận này");
                foreach (var n in g.Mechanics) _body.AddChild(NoteCard(n, UiColors.Warn));
            }
            if (g.Moves.Count > 0)
            {
                Section("Chiêu thức");
                foreach (var m in g.Moves) _body.AddChild(MoveCard(g, m));
                _body.AddChild(Wrapped("Sát thương ghi ở đây chưa trừ phòng thủ, né và khắc hệ của bạn.", VlktTheme.FontTiny, UiColors.TextDim));
            }
            Section("Giai đoạn và luật chung");
            foreach (var n in g.Phases) _body.AddChild(NoteCard(n, UiColors.JadeLight));
            if (OpenWiki != null) _body.AddChild(ScreenKit.Small("Nơi xuất hiện và phần thưởng", () => OpenWiki(a.UnitTypeId)));
        }
        FitHeight();
    }

    /// <summary>Bảng cao vừa nội dung nhưng không chạm hàng đáy của HUD.</summary>
    private void FitHeight()
    {
        float room = Mathf.Max(160, GetViewportRect().Size.Y - GlobalPosition.Y / Mathf.Max(0.01f, GetGlobalTransform().Scale.Y) - ReservedBelow);
        float height = Mathf.Min(Mathf.Min(MaxBodyHeight, room), _body.GetCombinedMinimumSize().Y);
        if (!Mathf.IsEqualApprox(_scroll.CustomMinimumSize.Y, height)) _scroll.CustomMinimumSize = new Vector2(0, height);
        ResetSize();
    }

    private void Section(string text)
    {
        _body.AddChild(Text(text, VlktTheme.FontSmall, UiColors.Accent));
    }

    private Control MoveCard(BossGuide g, BossMove m)
    {
        var (card, box) = Card(m.Dangers.Count > 0 ? UiColors.Crimson : UiColors.JadeDark);
        var head = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        var name = Text(m.Title, VlktTheme.FontSmall, UiColors.GoldBright);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(name);
        head.AddChild(Text(m.Cooldown > 0 ? $"{m.Slot} · {WikiContext.Num(m.Cooldown)} giây" : m.Slot, VlktTheme.FontTiny, UiColors.TextDim));
        box.AddChild(head);
        box.AddChild(Wrapped(m.What, VlktTheme.FontTiny, UiColors.Text));
        if (m.HitScale > 0)
            box.AddChild(Wrapped($"Mỗi lần trúng: {UiTextFormatter.Number((long)g.HitDamage(m, _enraged))} {(m.Internal ? "nội công" : "ngoại công")}", VlktTheme.FontTiny, _enraged && m.RageScales ? UiColors.Error : UiColors.Text));
        if (m.Dangers.Count > 0) box.AddChild(Wrapped(string.Join(" · ", m.Dangers), VlktTheme.FontTiny, UiColors.Error));
        box.AddChild(Wrapped("Né: " + m.Avoid, VlktTheme.FontTiny, UiColors.Good));
        return card;
    }

    private static Control NoteCard(BossNote n, Color accent)
    {
        var (card, box) = Card(new Color(accent, 0.55f));
        box.AddChild(Wrapped(n.When, VlktTheme.FontSmall, accent));
        box.AddChild(Wrapped(n.What, VlktTheme.FontTiny, UiColors.Text));
        if (n.Do.Length > 0) box.AddChild(Wrapped(n.Do, VlktTheme.FontTiny, UiColors.Good));
        return card;
    }

    private static Control Stats(BossGuide g, ActorInfo a)
    {
        var s = g.Stats;
        var strong = StrongElements(a.Element);
        var rows = new List<(string, string)>
        {
            ("Sinh lực", UiTextFormatter.Number((long)a.MaxHp)),
            ("Công kích", UiTextFormatter.Number((long)g.Attack)),
            ("Ngoại phòng", UiTextFormatter.Number((long)s.NgoaiPhong)),
            ("Nội phòng", UiTextFormatter.Number((long)s.NoiPhong)),
            ("Chính xác", UiTextFormatter.Number((long)s.ChinhXac)),
            ("Né tránh", UiTextFormatter.Number((long)s.NeTranh)),
            ("Bạo kích", UiTextFormatter.Number((long)s.BaoKich)),
            ("Phòng bạo", UiTextFormatter.Number((long)s.PhongThuBaoKich)),
            ("Tầm đánh", $"{WikiContext.Num(g.AttackRange)} m"),
            ("Nhịp đánh", $"{WikiContext.Num(s.AttackCooldownSeconds)} giây"),
        };
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 3);
        var grid = new GridContainer { Columns = 4, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 1);
        foreach (var (label, value) in rows)
        {
            grid.AddChild(Text(label, VlktTheme.FontTiny, UiColors.TextDim));
            var v = Text(value, VlktTheme.FontTiny, UiColors.Text);
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            grid.AddChild(v);
        }
        box.AddChild(grid);
        string element = $"Hệ {UiTextFormatter.Element(a.Element)}. " + (strong.Count > 0 ? $"Đánh lợi nhất bằng hệ {string.Join(", ", strong)}." : "Không hệ nào có lợi thế.");
        box.AddChild(Wrapped(element, VlktTheme.FontTiny, UiColors.Good));
        box.AddChild(Wrapped($"Boss kháng {ControlResistRules.BossControlImmunePct:0}% trạng thái khống chế.", VlktTheme.FontTiny, UiColors.TextDim));
        return box;
    }

    private static List<string> StrongElements(ElementType boss)
    {
        var all = Enum.GetValues<ElementType>().Where(e => e != ElementType.VoHe).Select(e => (Element: e, Mult: DamageCalculator.GetElementMultiplier(e, boss))).ToList();
        double best = all.Max(x => x.Mult);
        return best <= 1 || all.All(x => x.Mult == best) ? new() : all.Where(x => x.Mult == best).Select(x => $"{UiTextFormatter.Element(x.Element)} (×{WikiContext.Num(x.Mult)})").ToList();
    }

    private static (PanelContainer Card, VBoxContainer Box) Card(Color border)
    {
        var card = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(UiColors.JadeDeep, 0.8f), border, 4, 1, 8, 4));
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 1);
        card.AddChild(box);
        return (card, box);
    }

    private static Label Text(string text, int size, Color color)
    {
        var l = ScreenKit.Text(text, size, color, true);
        l.MouseFilter = MouseFilterEnum.Ignore;
        return l;
    }

    private static Label Wrapped(string text, int size, Color color) => WikiBlockView.Wrapped(text, size, color);
}
