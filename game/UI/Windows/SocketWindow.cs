using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Khảm Đá: chọn một trang bị còn lỗ trống (bên trái, đang mặc hoặc trong túi) và một viên đá khảm trong túi (bên phải),
/// xem trước ở hai ô lớn có mũi tên giữa (bố cục theo khung FrameUI_KhamDa) rồi bấm Khảm. Hành động "socket" đi qua CoopNetworkManager.
/// </summary>
public partial class SocketWindow : GameWindow
{
    private readonly MainController _main;
    private string _equipId = "", _gemId = "";
    private readonly VBoxContainer _equipList = new(), _gemList = new();
    private readonly Label _equipName = ScreenKit.Text("Chọn trang bị", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Center);
    private readonly Label _gemName = ScreenKit.Text("Chọn đá khảm", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Center);
    private readonly Button _go = new() { Text = "Khảm", FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 38) };
    private ItemSlot _equipBox = null!, _gemBox = null!;

    public SocketWindow(MainController main)
    {
        _main = main;
        WindowId = "socket"; WindowTitle = "Khảm Đá";
        HelpText = "Chọn trang bị còn lỗ khảm, chọn một viên đá khảm trong túi, rồi bấm Khảm. Đá đã khảm không gỡ ra được.";
        SetContentSize(new Vector2(520, 560));
    }

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        Body.AddChild(v);
        var top = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        top.AddThemeConstantOverride("separation", 20);
        _equipBox = new ItemSlot(84); _gemBox = new ItemSlot(84);
        top.AddChild(Preview(_equipBox, _equipName));
        top.AddChild(ScreenKit.Text("➜", 36, UiColors.Jade, true));
        top.AddChild(Preview(_gemBox, _gemName));
        v.AddChild(top);
        var cols = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        cols.AddThemeConstantOverride("separation", 10);
        cols.AddChild(Column("Trang bị", _equipList));
        cols.AddChild(Column("Đá khảm trong túi", _gemList));
        v.AddChild(cols);
        _go.Pressed += () => { _main.Net.DoUiAction("socket", _equipId, _gemId); _gemId = ""; };
        v.AddChild(_go);
    }

    private static Control Preview(ItemSlot box, Label name)
    {
        var c = new VBoxContainer();
        c.AddChild(box);
        name.CustomMinimumSize = new Vector2(180, 0);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        c.AddChild(name);
        return c;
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
        if (s == null || _equipList == null) return;
        var items = _main.Content.Items;
        foreach (var l in new[] { _equipList, _gemList }) foreach (var c in l.GetChildren()) { l.RemoveChild(c); c.QueueFree(); }

        var gear = s.Inventory.Equipped.Values.Concat(s.Inventory.Bag)
            .Where(i => items.TryGetValue(i.ItemId, out var d) && d.MaxSockets > 0).ToList();
        if (gear.Count == 0) _equipList.AddChild(ScreenKit.Dim("Không có trang bị nào có lỗ khảm."));
        foreach (var inst in gear)
        {
            var d = items[inst.ItemId];
            bool worn = s.Inventory.Equipped.Values.Contains(inst);
            string text = $"{d.Name}{(worn ? " (đang mặc)" : "")}  [{inst.SocketedGems.Count}/{d.MaxSockets}]";
            _equipList.AddChild(Row(text, UiColors.ForRarity(d.Rarity), inst.InstanceId == _equipId, () => { _equipId = inst.InstanceId; Refresh(); }));
        }

        var gems = s.Inventory.Bag.Where(i => items.TryGetValue(i.ItemId, out var d) && d.IsGem).ToList();
        if (gems.Count == 0) _gemList.AddChild(ScreenKit.Dim("Túi không có đá khảm."));
        foreach (var g in gems)
        {
            var d = items[g.ItemId];
            _gemList.AddChild(Row($"{d.Name} x{g.Quantity}", UiColors.ForRarity(d.Rarity), g.ItemId == _gemId, () => { _gemId = g.ItemId; Refresh(); }));
        }

        Show(_equipBox, _equipName, gear.FirstOrDefault(i => i.InstanceId == _equipId), "Chọn trang bị");
        Show(_gemBox, _gemName, gems.FirstOrDefault(i => i.ItemId == _gemId), "Chọn đá khảm");
        var eq = gear.FirstOrDefault(i => i.InstanceId == _equipId);
        string? why = eq == null ? "Chọn một trang bị." : _gemId.Length == 0 || gems.All(g => g.ItemId != _gemId) ? "Chọn một viên đá khảm."
            : eq.SocketedGems.Count >= items[eq.ItemId].MaxSockets ? "Trang bị đã kín lỗ khảm." : null;
        _go.Disabled = why != null;
        TooltipService.Attach(_go, why ?? "Khảm đá vào trang bị (không gỡ ra được).");
    }

    private void Show(ItemSlot box, Label name, ItemInstance? inst, string empty)
    {
        if (inst == null) { box.SetEmpty(); name.Text = empty; return; }
        var d = _main.Content.Items[inst.ItemId];
        var icon = string.IsNullOrEmpty(d.IconPath) ? null : UiAssets.Load(d.IconPath);
        box.SetContent(icon, d.Name[..1], UiColors.ForRarity(d.Rarity), 0, inst.EnhanceLevel);
        name.Text = d.Name;
    }

    private static Button Row(string text, Color color, bool selected, System.Action onClick)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.None, ToggleMode = true, ButtonPressed = selected, ClipText = true };
        b.AddThemeColorOverride("font_color", color);
        b.Pressed += onClick;
        return b;
    }
}
