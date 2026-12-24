#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Chụp đồng hồ phó bản ở ba mức, lúc nghỉ giữa hai ải cùng chỗ, boss có hạn; rồi cây Tứ Linh và bàn Yến Tiệc.
/// Chạy: Godot --path game -- ui-capture dungeon-clock
/// </summary>
public static class DungeonClockCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        PlayerSession Hero() => main.Net.LocalSession!;
        void Give(int mapItem, int count)
        {
            string id = main.Content.Sandbox!.Links.First(l => l.ItemId == mapItem).RuntimeId!;
            Hero().Inventory.AddItem(id, count, true);
        }
        void ClockTo(double seconds) => main.Net.ActiveDungeon!.Tick(main.Net.ActiveDungeon.RemainingSeconds - seconds);

        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-clock-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("clock_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 6));
        steps.Add(("", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            Hero().IsDebugTestMode = true;
            Hero().Entity.BaseStats.MaxHp = Hero().Entity.CurrentHp = 1e12;
            Give(TuLinhRules.Seed, 1);
            Give(TuLinhRules.TienLo, 1);
            string seed = main.Content.Sandbox!.Links.First(l => l.ItemId == TuLinhRules.Seed).RuntimeId!;
            main.Net.DoUiAction("use", Hero().Inventory.Bag.First(i => i.ItemId == seed).InstanceId);
        }, 17));
        steps.Add(("tree", () => { }, 14));
        steps.Add(("tree-later", () => { }, .5));
        steps.Add(("", () =>
        {
            for (int i = 1; i <= 3; i++) Hero().Progression.ToolBag[i] = 1;
            main.Net.DoUiAction("yen_tiec", "setup");
            var (x, y) = YenTiecRules.TablePosition(1);
            var (gx, gz) = WorldLayout.Map(x / 64, -y / 64);
            (Hero().Entity.X, Hero().Entity.Z) = (gx + 3, gz + 3);
            main.Wc3Cam.PanTo((float)gx, (float)gz);
        }, 4));
        steps.Add(("feast", () => { }, .5));
        steps.Add(("", () => main.Net.ActionStartDungeon(1, "thai_hu", 0), 5));
        steps.Add(("clock-normal", () => { }, .5));
        steps.Add(("clock-warning", () => ClockTo(301), 3));
        steps.Add(("clock-critical", () => ClockTo(61), 3));
        steps.Add(("", () => { main.Net.ActionLeaveDungeon(1); main.Net.ActionStartDungeon(1, "tan_lang", 0); }, 5));
        steps.Add(("clock-boss", () => { }, .5));
        steps.Add(("", () => { main.Net.ActionLeaveDungeon(1); main.Net.ActionStartDungeon(1, "sat_thu_duong", 0); }, 4));
        steps.Add(("clock-next-stage", () => main.Net.ActiveDungeon!.MarkStageClearedPendingAdvance(), 2));
        steps.Add(("clock-stage-2", () => { }, 10));
    }
}
#endif
