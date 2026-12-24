using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Core.Wiki;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Đồ người chơi đang có, để thẻ trang bị trong wiki đánh dấu món đang mặc, món trong túi và món chưa mặc được.</summary>
internal sealed class WikiGearState
{
    private readonly ContentDatabase _content;
    private readonly PlayerSession? _session;
    private readonly Dictionary<int, ItemInstance> _worn = new(), _bag = new();

    public WikiGearState(ContentDatabase content, PlayerSession? session)
    {
        _content = content;
        _session = session;
        if (session == null) return;
        foreach (var i in session.Inventory.Equipped.Values) Remember(_worn, i);
        foreach (var i in session.Inventory.Bag) Remember(_bag, i);
    }

    // Một món có thể mang hai id (bản cửa hàng và bản theo mã), nên so bằng mã trang bị.
    private void Remember(Dictionary<int, ItemInstance> map, ItemInstance i)
    {
        if (_content.GearCodeOf(i.ItemId) is { } code) map.TryAdd(code, i);
    }

    public bool Worn(WikiPiece p) => _worn.ContainsKey(p.Code);
    public bool InBag(WikiPiece p) => _bag.ContainsKey(p.Code);

    public bool Usable(WikiPiece p) => _session == null || (_session.Progression.ChuyenSinh >= p.ChuyenSinh
        && (_content.Items.GetValueOrDefault(p.ItemId)?.RequiredLevelFor(_session.Entity) ?? 0) <= _session.Entity.Level
        && (!_content.Items.TryGetValue(p.ItemId, out var def) || GearWearRules.Allows(def, _session.Entity)));

    public int Enhance(WikiPiece p) => (_worn.GetValueOrDefault(p.Code) ?? _bag.GetValueOrDefault(p.Code))?.EnhanceLevel ?? 0;

    public string Tooltip(WikiPiece p)
    {
        if (_session == null) return p.Name;
        var item = _worn.GetValueOrDefault(p.Code) ?? _bag.GetValueOrDefault(p.Code) ?? new ItemInstance { ItemId = p.ItemId };
        return ItemTooltip.Build(item, _session, _content);
    }
}

/// <summary>Vẽ thẻ bộ trang bị và chuỗi tiến hoá của wiki.</summary>
internal static class WikiGearView
{
    private const float SetSlot = 44, StepSlot = 30, StepWidth = 146;

    // ---------------- Thẻ bộ ----------------

    public static Control GearSet(WikiBlock b, WikiGearState state, float labelWidth)
    {
        int worn = b.Pieces.Count(state.Worn);
        bool full = worn > 0 && worn == b.Pieces.Count;
        var card = Panel(full ? UiColors.Good : UiColors.JadeDark, 10, 8);
        var box = Column(5);
        card.AddChild(box);

        var head = Row(10);
        head.AddChild(WikiBlockView.Wrapped(b.Title, VlktTheme.FontBody, UiColors.GoldBright));
        string right = string.Join("  ·  ", new[] { b.Meta, worn > 0 ? $"đang mặc {worn}/{b.Pieces.Count}" : "" }.Where(t => t.Length > 0));
        if (right.Length > 0) head.AddChild(Plain(right, VlktTheme.FontTiny, worn > 0 ? UiColors.Good : UiColors.TextDim));
        box.AddChild(head);

        var pieces = Flow(8, 6);
        foreach (var p in b.Pieces)
        {
            var cell = Column(1);
            cell.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            cell.CustomMinimumSize = new Vector2(SetSlot + 8, 0);
            cell.AddChild(Slot(p, state, SetSlot));
            var name = Plain(UiTextFormatter.Slot(p.Slot), VlktTheme.FontTiny, UiColors.TextDim);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            cell.AddChild(name);
            pieces.AddChild(cell);
        }
        box.AddChild(pieces);

        if (b.Text.Length > 0) box.AddChild(WikiBlockView.Wrapped(b.Text, VlktTheme.FontSmall, UiColors.Text));
        foreach (string bonus in b.Items) box.AddChild(WikiBlockView.Wrapped(bonus, VlktTheme.FontSmall, UiColors.Good));
        foreach (var (label, value) in b.Facts)
        {
            var row = Row(10);
            var name = WikiBlockView.Wrapped(label, VlktTheme.FontSmall, UiColors.TextDim);
            name.CustomMinimumSize = new Vector2(labelWidth * 0.5f, 0);
            name.SizeFlagsHorizontal = Control.SizeFlags.Fill;
            row.AddChild(name);
            row.AddChild(WikiBlockView.Wrapped(value, VlktTheme.FontSmall, UiColors.Text));
            box.AddChild(row);
        }
        return card;
    }

    // ---------------- Chuỗi tiến hoá ----------------

    public static Control Evolution(WikiBlock b, WikiGearState state, Action<string> onLink)
    {
        var box = Column(4);
        box.AddChild(WikiBlockView.Wrapped(b.Title, VlktTheme.FontSmall, UiColors.JadeLight));
        var chain = Flow(4, 6);
        foreach (var (step, i) in b.Steps.Select((s, i) => (s, i)))
        {
            // Mũi tên đi liền với ô phía sau để khi xuống dòng không bị tách rời.
            var pair = Row(4);
            if (i > 0) pair.AddChild(Arrow(step.Upgrade));
            pair.AddChild(Step(step, state, onLink));
            chain.AddChild(pair);
        }
        box.AddChild(chain);
        return box;
    }

    private static Control Arrow(bool upgrade)
    {
        var color = upgrade ? UiColors.Good : UiColors.Warn;
        var box = Column(0);
        box.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        foreach (var (text, size) in new[] { (upgrade ? "nâng" : "thay", VlktTheme.FontTiny), ("→", VlktTheme.FontBody) })
        {
            var l = Plain(text, size, color);
            l.HorizontalAlignment = HorizontalAlignment.Center;
            box.AddChild(l);
        }
        return box;
    }

    private static Control Step(WikiStep s, WikiGearState state, Action<string> onLink)
    {
        bool worn = s.Pieces.Any(state.Worn);
        var card = Panel(worn ? UiColors.Good : UiColors.JadeDark, 7, 5);
        card.CustomMinimumSize = new Vector2(StepWidth, 0);
        card.SizeFlagsVertical = Control.SizeFlags.Fill;
        var box = Column(3);
        card.AddChild(box);

        bool link = s.Link.Length > 0;
        var title = WikiBlockView.Wrapped(s.Title, VlktTheme.FontSmall, link ? UiColors.Link : UiColors.GoldBright);
        title.CustomMinimumSize = new Vector2(StepWidth - 16, 0);
        title.MouseFilter = Control.MouseFilterEnum.Stop;
        // Thẻ chỉ ghi tên và mốc; nguyên liệu nằm trong tooltip của tên để chuỗi dài vẫn gọn.
        string how = s.How.Length > 0 ? s.How : "Không chế tạo được, chỉ rơi hoặc nhận thưởng.";
        TooltipService.Attach(title, $"[b]{s.Title}[/b]\n{how}" + (link ? "\nBấm để mở trang của dòng này." : ""));
        if (link)
        {
            title.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            title.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                title.AcceptEvent();
                Callable.From(() => onLink(s.Link)).CallDeferred();
            };
        }
        box.AddChild(title);
        box.AddChild(Plain(s.ChuyenSinh == 0 ? "Chưa chuyển sinh" : $"Chuyển sinh {s.ChuyenSinh}", VlktTheme.FontTiny, UiColors.TextDim));

        var icons = Flow(3, 3);
        foreach (var p in s.Pieces) icons.AddChild(Slot(p, state, StepSlot));
        box.AddChild(icons);
        return card;
    }

    // ---------------- Ô món ----------------

    private static Control Slot(WikiPiece p, WikiGearState state, float size)
    {
        var holder = new Control { CustomMinimumSize = new Vector2(size, size), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var slot = new ItemSlot(size) { TooltipProvider = () => state.Tooltip(p), Size = new Vector2(size, size) };
        holder.AddChild(slot);
        bool worn = state.Worn(p), bag = !worn && state.InBag(p);
        slot.SetContent(UiAssets.Load(p.Icon), Glyph(p.Slot), worn ? UiColors.Good : UiColors.ForRarity(p.Rarity), 0, state.Enhance(p));
        slot.SetDim(!worn && !bag && !state.Usable(p));
        if (!worn && !bag) return holder;

        var mark = Plain(worn ? "✓" : "túi", VlktTheme.FontTiny, worn ? UiColors.Good : UiColors.GoldBright);
        mark.ThemeTypeVariation = "OutlinedLabel";
        holder.AddChild(mark);
        mark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        mark.GrowHorizontal = Control.GrowDirection.Begin;
        mark.GrowVertical = Control.GrowDirection.Begin;
        return holder;
    }

    /// <summary>Chữ thay cho món chưa có hình. Ghi theo ô để cả bộ không hiện cùng một chữ.</summary>
    private static string Glyph(EquipSlot slot) => slot switch
    {
        EquipSlot.Helm => "N", EquipSlot.Armor => "Á", EquipSlot.Pants => "Q", EquipSlot.Weapon => "V", EquipSlot.Ring1 => "G", _ => "B",
    };

    // ---------------- Khung ----------------

    private static Label Plain(string text, int size, Color color)
    {
        var l = ScreenKit.Text(text, size, color);
        l.MouseFilter = Control.MouseFilterEnum.Ignore;
        return l;
    }

    private static PanelContainer Panel(Color border, int padX, int padY)
    {
        var card = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.JadeDeep, border, 4, 1, padX, padY));
        return card;
    }

    private static VBoxContainer Column(int gap)
    {
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", gap);
        return box;
    }

    private static HBoxContainer Row(int gap)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", gap);
        return row;
    }

    private static HFlowContainer Flow(int gapX, int gapY)
    {
        var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        flow.AddThemeConstantOverride("h_separation", gapX);
        flow.AddThemeConstantOverride("v_separation", gapY);
        return flow;
    }
}
