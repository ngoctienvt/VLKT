using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

public partial class InventoryWindow
{
    private ItemCategory Category(ItemInstance item) =>
        _main.Content.Items.GetValueOrDefault(item.ItemId)?.Category ?? ItemCategory.Special;

    private bool Bind(ItemSlot slot, ItemInstance? inst, string target, ItemCategory category, PlayerSession s)
    {
        slot.CanDrop = d => d.Source == "bag" && target.Length > 0 &&
            s.Inventory.Bag.FirstOrDefault(i => i.InstanceId == d.Key) is { } source && Category(source) == category;
        slot.Dropped = d =>
        {
            if (d.Key != target) _main.Net.DoUiAction("move", d.Key, target, inst == null ? 1 : 0);
        };
        if (inst == null)
        {
            slot.MarkSeen = null;
            slot.ShiftLeftClicked = null;
            slot.RightClicked = null;
            slot.DraggedOutside = null;
            slot.DragData = null;
            slot.TooltipProvider = null;
            slot.SetEmpty();
            slot.SetDim(false);
            slot.SetBagCues(false, false, false);
            return false;
        }
        var def = _main.Content.Items.GetValueOrDefault(inst.ItemId);
        var icon = def == null || string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
        var rarity = def?.Rarity ?? ItemRarity.Common;
        bool blocked = def != null && (s.Entity.Level < def.RequiredLevelFor(s.Entity) || s.Entity.ChuyenSinh < def.ReqChuyenSinh);
        string name = string.IsNullOrEmpty(def?.Name) ? inst.ItemId : def.Name;
        bool match = (int)rarity >= _rarity.Selected && (!_usable.ButtonPressed || !blocked) && ItemSearch.Matches(name, _query);
        slot.SetContent(icon, name.Length > 0 ? name[..1] : "?", UiColors.ForRarity(rarity), inst.Quantity, inst.EnhanceLevel, !match);
        slot.SetDim(!match);
        slot.MarkSeen = () => _fresh.Remove(inst.InstanceId);
        slot.SetBagCues(rarity >= ItemRarity.Purple, blocked, _fresh.Contains(inst.InstanceId));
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
        slot.DraggedOutside = point =>
        {
            if (GetGlobalRect().HasPoint(point)) return;
            ConfirmDialog.Ask($"Vứt {def?.Name ?? "vật phẩm"} (x{inst.Quantity})? Không thể lấy lại.", () => _main.Net.DoUiAction("drop", inst.InstanceId), "Vứt");
        };
        return match;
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
