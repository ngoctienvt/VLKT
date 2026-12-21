using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

internal static class InventoryCaptureSteps
{
    public static void Append(List<(string, Action, double)> steps, MainController main)
    {
        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-bag-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("bag_ui", "HiepKhach", "thieu_lam", "tuc_gia"), 4));
        InventoryWindow window = null!;
        Inventory bag = null!;
        steps.Add(("empty", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            main.Net.LocalSession!.Entity.Level = 1;
            main.Net.LocalSession.Entity.ChuyenSinh = 0;
            bag = main.Net.LocalSession.Inventory;
            bag.Bag.Clear();
            UiSettings.InventoryTab = UiSettings.InventoryCollapsed = 0;
            window = (InventoryWindow)main.Ui.Windows.Open("inventory")!;
            var sample = new CharacterSaveData();
            foreach (var item in main.Content.Items.Values.Take(1000))
                sample.Inventory.AddItem(item.Id, stackable: false);
            var dto = new PlayerStateDto { SaveJson = JsonSerializer.Serialize(sample) };
            string json = JsonSerializer.Serialize(dto);
            var bytes = NetCodec.Pack(json);
            GD.Print($"[Inventory] sample={sample.Inventory.Bag.Count} raw={System.Text.Encoding.UTF8.GetByteCount(json)} packed={bytes.Length} roundtrip={NetCodec.Unpack(bytes) == json}");
            foreach (var group in main.Content.Items.Values.GroupBy(ItemCategoryRules.Infer))
                GD.Print($"[Inventory] inferred {group.Key}={group.Count()}");
            foreach (var group in main.Content.Items.Values.GroupBy(i => i.Category))
                GD.Print($"[Inventory] {group.Key}={group.Count()}");
        }, 0.6));
        foreach (int count in new[] { 7, 8, 9 })
        {
            steps.Add(($"rows-{count}", () =>
            {
                foreach (var category in Enum.GetValues<ItemCategory>())
                {
                    var items = main.Content.Items.Values.Where(i => i.Category == category)
                        .OrderByDescending(i => i.Name.Contains("Huyết Sát Lệnh"))
                        .ThenByDescending(i => i.ReqLevel).Take(count).ToArray();
                    for (int i = count == 7 ? 0 : count - 1; i < count; i++)
                    {
                        bag.AddItem(items[i].Id, category == ItemCategory.Consumable ? 12 : 1, false);
                        if (category == ItemCategory.Equipment) bag.Bag.Last().EnhanceLevel = 5;
                    }
                }
                window.Refresh();
                var grids = window.FindChildren("*", "GridContainer", true, false).OfType<GridContainer>().ToArray();
                bool valid = grids.Length == 4 && grids.All(g => g.GetChildren().OfType<ItemSlot>().Count(s => s.Visible) == count + 1);
                GD.Print($"[Inventory] count={count} grids={grids.Length} slotsValid={valid}");
            }, 0.5));
        }
        steps.Add(("", () =>
        {
            var grids = window.FindChildren("*", "GridContainer", true, false).OfType<GridContainer>().ToArray();
            var first = grids[0].GetChild<ItemSlot>(0);
            var drag = first.DragData!;
            var end = grids[0].GetChild<ItemSlot>(9);
            if (grids[1].GetChild<ItemSlot>(0).CanDrop!(drag) || !end.CanDrop!(drag))
                throw new InvalidOperationException("Invalid inventory drop target");
            end.Dropped!(drag);
            window.Refresh();
            if (grids[0].GetChild<ItemSlot>(8).DragData?.Key != drag.Key)
                throw new InvalidOperationException("Inventory append failed");
            GD.Print("[Inventory] drop checks passed");
        }, 0.15));
        steps.Add(("collapsed", () => { UiSettings.InventoryCollapsed = 5; window.Refresh(); }, 0.5));
        steps.Add(("search", () =>
        {
            UiSettings.InventoryCollapsed = 0;
            var search = (LineEdit)window.FindChild("BagSearch", true, false);
            search.Text = "huyet sat";
            search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        }, 0.65));
    }
}
