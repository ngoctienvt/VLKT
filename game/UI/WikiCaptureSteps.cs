using System;
using System.IO;
using System.Linq;
using Godot;

namespace VLKT.UI;

/// <summary>Các bước "ui-capture after wiki": mở bằng phím F5 thật, xem các loại trang, tìm không dấu và quay lại.</summary>
public partial class UiCapture
{
    private void BuildWikiSteps()
    {
        _main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-wiki-" + Guid.NewGuid().ToString("N"));
        _steps.Add(("", () => _main.StartHostGame("wiki_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 5));
        _steps.Add(("hud", () => { _main.Hud.NewHud?.HideTutorial(); }, 1));
        _steps.Add(("home", () =>
        {
            PressWikiKey();
            GD.Print($"[WIKI] hud={UiSettings.RequiredHudWidth} F5 opened={_main.Ui.Windows.IsOpen("wiki")}");
        }, 1));
        WikiWindow Win() => (WikiWindow)_main.Ui.Windows.Open("wiki")!;
        foreach (string id in new[] { "sect", "sect/thieu_lam/tuc_gia", "mech/element", "mech/exp", "grow/rebirth", "grow/kinhmach", "boss/schedule", "boss/n08B", "boss/n0C7",
                     "dungeon", "dungeon/tang_kiem", "act/datau", "quest/1", "npc/shop", "area/leveling", "start/keys", "gear", "gear/tu-quang", "build" })
            _steps.Add((id.Replace('/', '-'), () => { Win().Go(id); }, 0.7));
        // Cho nhân vật vài món thật để thấy dấu đang mặc, trong túi và chưa mặc được.
        _steps.Add(("", () =>
        {
            var hero = _main.Net.LocalSession!;
            hero.Entity.Level = 100;
            hero.Progression.ChuyenSinh = hero.Entity.ChuyenSinh = 4;
            foreach (int code in new[] { 5501, 5502 }.Select(c => c + 5 * 13)) hero.Inventory.Equipped[_main.Content.Items[$"map_equip_{code}"].Slot] = new() { ItemId = $"map_equip_{code}", EnhanceLevel = 5 };
            hero.Inventory.Bag.Add(new() { ItemId = $"map_equip_{5503 + 5 * 13}" });
        }, 0.3));
        foreach (int i in Enumerable.Range(0, 5))
            _steps.Add(($"build-{i}", () => { Win().Go("build/thieu_lam/tuc_gia"); Win().ScrollPage(new[] { 0, 420, 2600, 5200, 7600 }[i]); }, 0.7));
        _steps.Add(("search-item", () => Win().Search("linh uan phu"), 1.6));
        _steps.Add(("search-boss", () => Win().Search("hoa ky lan"), 1.6));
        _steps.Add(("search-none", () => Win().Search("khongcogi"), 0.7));
        _steps.Add(("closed", () =>
        {
            PressWikiKey();
            GD.Print($"[WIKI] F5 again opened={_main.Ui.Windows.IsOpen("wiki")}");
        }, 0.7));
    }

    private void PressWikiKey()
    {
        foreach (bool down in new[] { true, false })
            GetViewport().PushInput(new InputEventKey { Keycode = Godot.Key.F5, PhysicalKeycode = Godot.Key.F5, Pressed = down });
    }
}
