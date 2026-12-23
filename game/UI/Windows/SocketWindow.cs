using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Khảm Đá: chọn trang bị (đang mặc hoặc trong túi) bên trái, chọn viên đá trong kho đá quý bên phải.
/// Mỗi món nhận hai viên khác loại; bấm vào viên đã khảm để tháo, có thể chuyển cả hai viên sang món chưa khảm và ghép 4 viên lên cấp.
/// Mọi thao tác đi qua CoopNetworkManager (GemRules ở host).
/// </summary>
public partial class SocketWindow : GameWindow
{
    private readonly MainController _main;
    private string _equipId = "", _gemId = "";
    private bool _choosingTarget;
    private readonly VBoxContainer _equipList = new(), _gemList = new();
    private readonly Label _equipName = ScreenKit.Text("Chọn trang bị", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Center);
    private readonly Label _status = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Center);
    private readonly Button _socket = MakeButton("Khảm"), _combine = MakeButton("Ghép 4 viên"), _transfer = MakeButton("Chuyển đá");
    private readonly ItemSlot[] _gemBoxes = new ItemSlot[GemRules.SocketsPerGear];
    private ItemSlot _equipBox = null!;

    public SocketWindow(MainController main)
    {
        _main = main;
        WindowId = "socket"; WindowTitle = "Khảm Đá";
        HelpText = "Mỗi trang bị khảm được hai viên đá khác loại. Bấm vào viên đã khảm để tháo về kho, không mất gì. " +
            "4 viên cùng loại cùng cấp ghép thành 1 viên cấp kế.";
        SetContentSize(new Vector2(560, 580));
    }

    private static Button MakeButton(string text) => new()
    {
        Text = text, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 38), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
    };

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        Body.AddChild(v);
        var top = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        top.AddThemeConstantOverride("separation", 14);
        top.AddChild(_equipBox = new ItemSlot(84));
        for (int i = 0; i < _gemBoxes.Length; i++) top.AddChild(_gemBoxes[i] = new ItemSlot(64));
        v.AddChild(top);
        v.AddChild(_equipName);
        var cols = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", 10);
        cols.AddChild(Column("Trang bị", _equipList));
        cols.AddChild(Column("Kho đá quý", _gemList));
        v.AddChild(cols);
        v.AddChild(_status);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        _socket.Pressed += () => _main.Net.DoUiAction("socket", _equipId, _gemId);
        _combine.Pressed += () => _main.Net.DoUiAction("gem_combine", _gemId);
        _transfer.Pressed += () => { _choosingTarget = !_choosingTarget; Refresh(); };
        row.AddChild(_socket); row.AddChild(_combine); row.AddChild(_transfer);
        v.AddChild(row);
    }

    private static Control Column(string title, VBoxContainer list)
    {
        var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        col.AddChild(ScreenKit.Text(title, VlktTheme.FontBody, UiColors.Accent, true));
        var sc = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 200) };
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        list.AddThemeConstantOverride("separation", 4);
        sc.AddChild(list);
        col.AddChild(sc);
        return col;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _equipBox == null) return;
        var items = _main.Content.Items;
        foreach (var l in new[] { _equipList, _gemList }) foreach (var c in l.GetChildren()) { l.RemoveChild(c); c.QueueFree(); }

        var gear = s.Inventory.Equipped.Values.Concat(s.Inventory.Bag)
            .Where(i => i.Quantity == 1 && items.TryGetValue(i.ItemId, out var d) && GemRules.Accepts(d.Slot)).ToList();
        var current = gear.FirstOrDefault(i => i.InstanceId == _equipId);
        if (current is not { SocketedGems.Count: > 0 }) _choosingTarget = false;
        FillGear(s, gear, current);
        FillGems(s, current);
        ShowCurrent(current);

        bool hasGem = GemRules.TryParse(_gemId, out int type, out int grade) && GemRules.Stock(s.Progression, type, grade) > 0;
        string? why = current == null ? "Chọn một trang bị." : !hasGem ? "Chọn một viên đá trong kho."
            : current.SocketedGems.Count >= GemRules.SocketsPerGear ? "Trang bị đã kín lỗ khảm."
            : current.SocketedGems.Any(g => GemRules.TryParse(g, out int t, out _) && t == type) ? "Hai viên đá phải khác loại." : null;
        _socket.Disabled = why != null;
        _combine.Disabled = !hasGem || grade >= GemRules.MaxGrade || GemRules.Stock(s.Progression, type, grade) < GemRules.CombineCount;
        _transfer.Disabled = current is not { SocketedGems.Count: > 0 };
        _transfer.Text = _choosingTarget ? "Hủy chuyển" : "Chuyển đá";
        _status.Text = _choosingTarget ? "Bấm vào trang bị chưa khảm để nhận đá." : why ?? "";
    }

    private void FillGear(PlayerSession s, List<ItemInstance> gear, ItemInstance? current)
    {
        var shown = _choosingTarget ? gear.Where(i => i.SocketedGems.Count == 0).ToList() : gear;
        if (shown.Count == 0) _equipList.AddChild(ScreenKit.Dim(_choosingTarget ? "Không có trang bị nào chưa khảm." : "Không có trang bị nào khảm được."));
        foreach (var inst in shown)
        {
            var d = _main.Content.Items[inst.ItemId];
            bool worn = s.Inventory.Equipped.Values.Contains(inst);
            string note = $"{inst.SocketedGems.Count}/{GemRules.SocketsPerGear} viên{(worn ? " · đang mặc" : "")}";
            string id = inst.InstanceId;
            _equipList.AddChild(Row(d.Name, note, UiColors.ForRarity(d.Rarity), inst == current, () =>
            {
                if (_choosingTarget)
                {
                    _choosingTarget = false;
                    _main.Net.DoUiAction("gem_transfer", _equipId, id);
                }
                _equipId = id;
                Refresh();
            }));
        }
    }

    private void FillGems(PlayerSession s, ItemInstance? current)
    {
        EquipSlot? slot = current == null ? null : _main.Content.Items[current.ItemId].Slot;
        bool any = false;
        for (int type = 1; type <= GemRules.Types; type++)
            for (int grade = GemRules.MaxGrade; grade >= 1; grade--)
            {
                int count = GemRules.Stock(s.Progression, type, grade);
                if (count <= 0) continue;
                any = true;
                string id = GemRules.Id(type, grade);
                string stats = slot is { } es ? "\n" + string.Join(", ", GemRules.Modifiers(es, type, grade).Select(StatLabels.Line)) : "";
                _gemList.AddChild(Row(GemRules.NameOf(type, grade) + stats, $"x{UiTextFormatter.Number(count)}",
                    UiColors.ForRarity(_main.Content.Items[id].Rarity), id == _gemId, () => { _gemId = id; Refresh(); }));
            }
        if (!any) _gemList.AddChild(ScreenKit.Dim("Kho chưa có đá quý."));
    }

    private void ShowCurrent(ItemInstance? current)
    {
        if (current == null)
        {
            _equipBox.SetEmpty();
            _equipName.Text = "Chọn trang bị";
        }
        else
        {
            var d = _main.Content.Items[current.ItemId];
            _equipBox.SetContent(Icon(d), d.Name[..1], UiColors.ForRarity(d.Rarity), 0, current.EnhanceLevel);
            _equipName.Text = d.Name;
        }
        for (int i = 0; i < _gemBoxes.Length; i++)
        {
            var box = _gemBoxes[i];
            string? id = current?.SocketedGems.ElementAtOrDefault(i);
            if (id == null || !_main.Content.Items.TryGetValue(id, out var gem))
            {
                box.SetEmpty();
                box.LeftClicked = null;
                box.TooltipProvider = () => "Lỗ khảm trống";
                continue;
            }
            string gearId = current!.InstanceId;
            box.SetContent(Icon(gem), gem.Name[..1], UiColors.ForRarity(gem.Rarity));
            box.TooltipProvider = () => $"{gem.Name}\nBấm để tháo về kho.";
            box.LeftClicked = () => _main.Net.DoUiAction("unsocket", gearId, id);
        }
    }

    private static Texture2D? Icon(ItemDefinition d) => string.IsNullOrEmpty(d.IconPath) ? null : UiAssets.Load(d.IconPath);

    private const float RowTextWidth = 216, RowPad = 8;

    /// <summary>Một dòng chọn: tên đồ xuống dòng cho đủ chữ, bên dưới là số lỗ hoặc số lượng.</summary>
    private static Button Row(string name, string note, Color color, bool selected, Action onClick)
    {
        var title = ScreenKit.Wrapped(name, RowTextWidth, VlktTheme.FontSmall, color);
        var sub = ScreenKit.Text(note, VlktTheme.FontTiny, UiColors.TextDim);
        title.MouseFilter = sub.MouseFilter = Control.MouseFilterEnum.Ignore;
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(RowPad, RowPad / 2) };
        box.AddThemeConstantOverride("separation", 0);
        box.AddChild(title);
        box.AddChild(sub);

        var font = UiAssets.Font ?? ThemeDB.FallbackFont;
        float height = font.GetMultilineStringSize(name, HorizontalAlignment.Left, RowTextWidth, VlktTheme.FontSmall).Y + font.GetHeight(VlktTheme.FontTiny);
        var b = new Button { FocusMode = Control.FocusModeEnum.None, ToggleMode = true, ButtonPressed = selected, CustomMinimumSize = new Vector2(RowTextWidth + 2 * RowPad, Mathf.Ceil(height) + RowPad + 2) };
        b.AddChild(box);
        b.Pressed += onClick;
        return b;
    }
}
