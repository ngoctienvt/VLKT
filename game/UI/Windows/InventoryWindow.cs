using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Hành Trang (I) chuẩn VLKT 2.396:
/// bộ lọc loại vật phẩm, tách hàng 8 ô đặc biệt phía trên + lưới chính 8×5 (40 ô) có họa tiết hoa sen chìm,
/// hiển thị Bạc/Vàng + sức chứa và 4 nút tiện ích ở đáy.
/// </summary>
public partial class InventoryWindow : GameWindow
{
    private const int Columns = 8;
    private const int TopRowSlots = 8;
    private const int TotalSlots = 48;

    private enum BagFilter { All, Equipment, Consumable, Other }

    private readonly MainController _main;
    private GridContainer _topRow = null!;
    private GridContainer _mainGrid = null!;
    private Label _silver = null!, _gold = null!, _count = null!;
    private ItemSlot[] _slots = null!;
    private Button _coMauBtn = null!;
    private Button _linhDieuBtn = null!;
    private BagFilter _filter = BagFilter.All;
    private readonly Dictionary<BagFilter, Button> _filterButtons = new();

    public InventoryWindow(MainController main)
    {
        _main = main;
        WindowId = "inventory"; WindowTitle = "Hành Trang"; HotkeyHint = "I";
        HelpText = "Chuột phải: dùng hoặc mặc. Kéo sang ô khác: đổi chỗ. Shift + chuột trái: tách chồng. Kéo ra ngoài cửa sổ: vứt bỏ.";
        SetContentSize(new Vector2(8 * 54 + 34, 6 * 54 + 178));
    }

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        Body.AddChild(v);

        // Thanh lọc nhanh theo loại vật phẩm
        var filterRow = new HBoxContainer();
        filterRow.AddThemeConstantOverride("separation", 4);
        AddFilter(filterRow, BagFilter.All, "Tất cả");
        AddFilter(filterRow, BagFilter.Equipment, "Trang bị");
        AddFilter(filterRow, BagFilter.Consumable, "Tiêu hao");
        AddFilter(filterRow, BagFilter.Other, "Đá / Khác");
        v.AddChild(filterRow);

        // Hàng 8 ô trên (ô nhanh / đặc biệt) tách biệt với lưới 8×5 bên dưới như VLKT 2.396
        var gridCard = new PanelContainer { ThemeTypeVariation = "InsetPanel" };
        var gridBox = new VBoxContainer();
        gridBox.AddThemeConstantOverride("separation", 6);

        _topRow = new GridContainer { Columns = Columns };
        _topRow.AddThemeConstantOverride("h_separation", 4);
        _topRow.AddThemeConstantOverride("v_separation", 4);

        var divider = new ColorRect { Color = new Color(UiColors.Jade, 0.55f), CustomMinimumSize = new Vector2(0, 2) };

        _mainGrid = new GridContainer { Columns = Columns };
        _mainGrid.AddThemeConstantOverride("h_separation", 4);
        _mainGrid.AddThemeConstantOverride("v_separation", 4);

        _slots = new ItemSlot[TotalSlots];
        for (int i = 0; i < TotalSlots; i++)
        {
            _slots[i] = new ItemSlot(50);
            if (i < TopRowSlots) _topRow.AddChild(_slots[i]);
            else _mainGrid.AddChild(_slots[i]);
        }

        gridBox.AddChild(_topRow);
        gridBox.AddChild(divider);
        gridBox.AddChild(_mainGrid);
        gridCard.AddChild(gridBox);
        v.AddChild(gridCard);

        // Thanh tiền tệ & sức chứa dùng icon PNG gốc
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 8);
        var silverIcon = new TextureRect { Texture = UiAssets.Load("icons/shop/BTNvatpham_100.png"), CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _silver = ScreenKit.Text("", VlktTheme.FontBody, new Color(0.88f, 0.91f, 0.95f), true);
        var goldIcon = new TextureRect { Texture = UiAssets.Load("icons/shop/BTNruonghoatbat1.png"), CustomMinimumSize = new Vector2(20, 20), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        _gold = ScreenKit.Text("", VlktTheme.FontBody, UiColors.GoldBright, true);
        _count = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Right);
        _count.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foot.AddChild(silverIcon); foot.AddChild(_silver);
        foot.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
        foot.AddChild(goldIcon); foot.AddChild(_gold);
        foot.AddChild(_count);
        v.AddChild(foot);

        // 4 nút tiện ích ở đáy hành trang
        var tools = new HBoxContainer();
        tools.AddThemeConstantOverride("separation", 6);
        var sort = ScreenKit.Small("Sắp xếp", () => _main.Net.DoUiAction("sort"), 102);
        TooltipService.Attach(sort, "Sắp xếp túi: trang bị trước, độ hiếm cao trước.");
        var gem = ScreenKit.Small("Khảm Đá", () => _main.Ui.Windows.Open("socket"), 102);
        TooltipService.Attach(gem, "Mở cửa sổ khảm đá vào trang bị.");
        var mt = ScreenKit.Small("Mật Tịch", () => _main.Ui.Windows.Open("mattich"), 102);
        TooltipService.Attach(mt, "Mở cửa sổ Mật Tịch & Yếu Quyết (Y).");
        var ch = ScreenKit.Small("Nhân Vật", () => _main.Ui.Windows.Open("character"), 102);
        TooltipService.Attach(ch, "Mở cửa sổ trang bị Nhân Vật (B).");
        tools.AddChild(sort); tools.AddChild(gem); tools.AddChild(mt); tools.AddChild(ch);
        _coMauBtn = ScreenKit.Small("Cổ Mẫu", () => _main.Ui.Windows.Open("comau"), 102);
        TooltipService.Attach(_coMauBtn, "Xem Cổ Mẫu và cho Cổ Mẫu ăn (Ngũ Độc Cổ Sư).");
        _coMauBtn.Visible = false;
        tools.AddChild(_coMauBtn);
        _linhDieuBtn = ScreenKit.Small("Linh Điêu", () => _main.Ui.Windows.Open("linhdieu"), 102);
        TooltipService.Attach(_linhDieuBtn, "Xem Linh Điêu và cho Linh Điêu dùng Mật Quả (Thúy Yên Linh Nữ).");
        _linhDieuBtn.Visible = false;
        tools.AddChild(_linhDieuBtn);
        v.AddChild(tools);
        UpdateFilterButtons();
    }

    private void AddFilter(HBoxContainer row, BagFilter filter, string label)
    {
        var b = new Button { Text = label, CustomMinimumSize = new Vector2(96, 28), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.Pressed += () => { _filter = filter; UpdateFilterButtons(); Refresh(); };
        _filterButtons[filter] = b;
        row.AddChild(b);
    }

    private void UpdateFilterButtons()
    {
        foreach (var (f, b) in _filterButtons)
            b.AddThemeColorOverride("font_color", f == _filter ? UiColors.GoldBright : UiColors.TextDim);
    }

    private bool MatchesFilter(ItemDefinition? def) => _filter switch
    {
        BagFilter.Equipment => def != null && def.Slot != EquipSlot.None,
        BagFilter.Consumable => def != null && def.IsConsumable,
        BagFilter.Other => def == null || (!def.IsConsumable && def.Slot == EquipSlot.None),
        _ => true,
    };

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _slots == null) return;
        var inv = s.Inventory;
        _coMauBtn.Visible = CoMauRules.HasCoMau(s.Entity, _main.Content.Skills);
        _linhDieuBtn.Visible = LinhDieuRules.HasLinhDieu(s.Entity, _main.Content.Skills);
        _silver.Text = $"Bạc {UiTextFormatter.Number(inv.Silver)}";
        _gold.Text = $"Vàng {UiTextFormatter.Number(inv.Gold)}";
        _count.Text = $"{inv.Bag.Count}/{inv.MaxBagSlots} ô";
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            slot.LeftClicked = null; slot.ShiftLeftClicked = null; slot.CanDrop = null; slot.Dropped = null; slot.RightClicked = null; slot.DraggedOutside = null; slot.DragData = null; slot.TooltipProvider = null;
            if (i >= inv.MaxBagSlots)
            {
                slot.SetEmpty(); slot.SetLocked(true);
                slot.TooltipProvider = () => "[color=#9fb5b0]Ô khoá — chưa mở rộng túi.[/color]";
                continue;
            }
            slot.SetLocked(false);
            int index = i;
            slot.CanDrop = d => d.Source == "bag";
            slot.Dropped = d => { if (d.Key != (index < inv.Bag.Count ? inv.Bag[index].InstanceId : "")) _main.Net.DoUiAction("move", d.Key, "", index); };
            if (i >= inv.Bag.Count) { slot.SetEmpty(); slot.SetDim(false); continue; }
            Bind(slot, inv.Bag[i], s);
        }
    }

    private void Bind(ItemSlot slot, ItemInstance inst, PlayerSession s)
    {
        var def = _main.Content.Items.GetValueOrDefault(inst.ItemId);
        var icon = def == null || string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
        bool match = MatchesFilter(def);
        slot.SetContent(icon, (def?.Name ?? "?")[..1], UiColors.ForRarity(def?.Rarity ?? ItemRarity.Common), inst.Quantity, inst.EnhanceLevel, !match);
        slot.SetDim(!match);
        slot.TooltipProvider = () =>
        {
            string tip = ItemTooltip.Build(inst, s, _main.Content);
            if (def?.IsConsumable == true) tip += "\n[color=#9fb5b0]Chuột phải: dùng[/color]";
            else if (def != null && def.Slot != EquipSlot.None) tip += "\n[color=#9fb5b0]Chuột phải: mặc[/color]";
            return tip;
        };
        slot.RightClicked = () => _main.Net.DoUiAction("use", inst.InstanceId);
        slot.ShiftLeftClicked = () => { if (inst.Quantity > 1) AskSplit(inst, def?.Name ?? "vật phẩm"); };
        slot.DragData = new SlotDragData { Source = "bag", Key = inst.InstanceId, Icon = icon };
        slot.DraggedOutside = _ => ConfirmDialog.Ask($"Vứt {def?.Name ?? "vật phẩm"} (x{inst.Quantity})? Không thể lấy lại.", () => _main.Net.DoUiAction("drop", inst.InstanceId), "Vứt");
    }

    private void AskSplit(ItemInstance inst, string name)
    {
        var dlg = new ConfirmationDialog { Title = $"Tách {name}", OkButtonText = "Tách", CancelButtonText = "Huỷ" };
        var box = new SpinBox { MinValue = 1, MaxValue = inst.Quantity - 1, Value = Mathf.Max(1, inst.Quantity / 2), Suffix = $"/ {inst.Quantity}" };
        dlg.AddChild(box);
        dlg.Confirmed += () => { _main.Net.DoUiAction("split", inst.InstanceId, "", (int)box.Value); dlg.QueueFree(); };
        dlg.Canceled += dlg.QueueFree;
        AddChild(dlg);
        dlg.PopupCentered(new Vector2I(320, 120));
    }
}
