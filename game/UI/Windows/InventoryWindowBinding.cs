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
        bool blocked = def?.Potion is { } potion ? !PotionSlotRules.CanUse(s.Entity, potion)
            : def != null && (s.Entity.Level < def.RequiredLevelFor(s.Entity) || s.Entity.ChuyenSinh < def.ReqChuyenSinh || !GearWearRules.Allows(def, s.Entity));
        string name = string.IsNullOrEmpty(def?.Name) ? inst.ItemId : def.Name;
        bool match = (int)rarity >= _rarity.Selected && (!_usable.ButtonPressed || !blocked) && ItemSearch.Matches(name, _query);
        slot.SetContent(icon, name.Length > 0 ? name[..1] : "?", UiColors.ForRarity(rarity), inst.Quantity, inst.EnhanceLevel, !match);
        slot.SetDim(!match);
        slot.MarkSeen = () => _fresh.Remove(inst.InstanceId);
        slot.SetBagCues(rarity >= ItemRarity.Purple, blocked, _fresh.Contains(inst.InstanceId));
        slot.TooltipProvider = () =>
        {
            string tip = ItemTooltip.Build(inst, s, _main.Content);
            if (def is { IsConsumable: true } or { IsUsable: true }) tip += "\n[color=#9fb5b0]Chuột phải: dùng[/color]";
            else if (def != null && def.Slot != EquipSlot.None) tip += "\n[color=#9fb5b0]Chuột phải: mặc[/color]";
            return tip + "\n[color=#9fb5b0]Kéo ra ngoài: thả xuống đất cho đồng đội nhặt[/color]";
        };
        slot.RightClicked = () => _main.Net.DoUiAction("use", inst.InstanceId);
        slot.ShiftLeftClicked = () => { if (inst.Quantity > 1) AskQuantity($"Tách {name}", "Tách", inst.Quantity - 1, inst.Quantity / 2, n => _main.Net.DoUiAction("split", inst.InstanceId, "", n)); };
        slot.DragData = new SlotDragData { Source = "bag", Key = inst.InstanceId, Icon = icon };
        slot.DraggedOutside = point =>
        {
            if (GetGlobalRect().HasPoint(point)) return;
            if (inst.Quantity > 1) AskQuantity($"Thả {name} xuống đất", "Thả", inst.Quantity, inst.Quantity, n => _main.Net.DoUiAction("drop", inst.InstanceId, "", n));
            else ConfirmDialog.Ask($"Thả {name} xuống đất? Ai ở gần cũng nhặt được, sau {ThrownItems.LifeSeconds / 60:0} phút sẽ biến mất.",
                () => _main.Net.DoUiAction("drop", inst.InstanceId, "", 1), "Thả");
        };
        return match;
    }

    private void AskQuantity(string title, string okText, int max, int value, System.Action<int> accept)
    {
        var dlg = new ConfirmationDialog { Title = title, OkButtonText = okText, CancelButtonText = "Huỷ" };
        var box = new SpinBox { MinValue = 1, MaxValue = max, Value = Mathf.Max(1, value), Suffix = $"/ {max}" };
        dlg.AddChild(box);
        dlg.Confirmed += () => { accept((int)box.Value); dlg.QueueFree(); };
        dlg.Canceled += dlg.QueueFree;
        AddChild(dlg);
        dlg.PopupCentered(new Vector2I(320, 120));
    }
}
