#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Chụp quảng trường Biện Kinh, bản đồ nhỏ phóng to và hội thoại của vài NPC thật.
/// Chạy: Godot --path game -- ui-capture npcs
/// </summary>
public static class NpcCaptureSteps
{
    public static void Append(List<(string name, Action setup, double wait)> steps, MainController main)
    {
        void Talk(string unitId) => main.Hud.OpenNpcDialog("npc", null, unitId);

        main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-npcs-" + Guid.NewGuid().ToString("N"));
        steps.Add(("", () => main.StartHostGame("npcs_ui", "HiepKhach", "thieu_lam", "tuc_gia", false), 6));
        steps.Add(("plaza", () =>
        {
            main.Hud.NewHud?.HideTutorial();
            var (x, z) = WorldLayout.Map(-316, 330);
            (main.Net.LocalSession!.Entity.X, main.Net.LocalSession!.Entity.Z) = (x, z);
            main.Wc3Cam.PanTo((float)x, (float)z);
            for (int i = 0; i < 3; i++) main.Hud.NewHud?.Map.ZoomIn();
        }, 8));
        foreach (string unit in new[] { "n05L", "n0EN", "n02P", "n022", "n02X" })
        {
            steps.Add(("talk-" + unit, () => Talk(unit), 1.2));
            steps.Add(("", () => main.Ui!.Windows.Close("npc"), .3));
        }

        // Chuyển Sinh 1 vào Thái Hư qua NPC: phải hỏi độ khó, chọn 0 thì vào đúng bậc 0.
        steps.Add(("", () =>
        {
            var s = main.Net.LocalSession!;
            (s.Progression.ChuyenSinh, s.Entity.ChuyenSinh, s.Entity.Level) = (1, 1, 100);
            Talk("n067");
        }, 1));
        steps.Add(("dungeon-difficulty", () => main.Ui!.Root.FindChildren("*", "", true, false).OfType<NpcDialogWindow>().First()
            .ClickShopSlot(main.Content.NpcCatalog.GetShopSlot(74)!, 1), .8));
        steps.Add(("dungeon-cs0", () =>
        {
            main.Ui!.Root.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.IsVisibleInTree() && b.Text == "Chuyển Sinh 0").EmitSignal(BaseButton.SignalName.Pressed);
            GD.Print($"[DungeonDifficulty] {main.Net.ActiveDungeon?.Def.Id} CS{main.Net.ActiveDungeon?.EffectiveChuyenSinh}");
        }, 5));

        // Menu trong phụ bản có nút rời; Tần Lăng: tới bằng Xa Phu rồi đi bộ vào vòng ở lối vào tầng 2.
        steps.Add(("menu-in-dungeon", () => { main.Ui!.Windows.Open("pause"); }, 1));
        steps.Add(("", () =>
        {
            main.Ui!.Windows.Close("pause");
            main.Net.DoUiAction("leave_dungeon");
            var s = main.Net.LocalSession!;
            (s.Progression.ChuyenSinh, s.Entity.ChuyenSinh) = (3, 3);
        }, 3));
        steps.Add(("menu-more", () => { main.Net.DoUiAction("xa_phu_area", "tan_lang"); main.Hud.NewHud!.Menu.MoreOpen = true; }, 4));
        steps.Add(("tomb-gate", () =>
        {
            main.Hud.NewHud!.Menu.MoreOpen = false;
            var (x, z) = WorldLayout.Map(-94.25, -93.75);
            // Lệnh đi chỉ dò đường gần, nên đặt nhân vật ở cuối đường bộ thật từ cổng rồi cho đi nốt.
            var e = main.Net.LocalSession!.Entity;
            var route = Pathfinder.FindPath(main.Net.Pathing!, e.X, e.Z, x, z, 400_000);
            (e.X, e.Z) = route.Last(p => double.Hypot(p.x - x, p.z - z) > 9);
            main.Net.Mobs.Clear();   // nhân vật thử yếu, quái CS5 hạ gục trước khi tới
            main.Net.SendMoveOrder((float)x, (float)z);
        }, 1.2));
        steps.Add(("", () => { }, 4));
        steps.Add(("tomb-entered", () =>
        {
            GD.Print($"[TombGate] dialog={DungeonDifficultyDialog.IsOpen} at {main.Net.LocalSession!.Entity.X:0.0},{main.Net.LocalSession.Entity.Z:0.0}");
            main.Ui!.Root.FindChildren("*", "Button", true, false).OfType<Button>().First(b => b.IsVisibleInTree() && b.Text == "Chuyển Sinh 2").EmitSignal(BaseButton.SignalName.Pressed);
            GD.Print($"[TombGate] {main.Net.ActiveDungeon?.Def.Id} CS{main.Net.ActiveDungeon?.EffectiveChuyenSinh}");
        }, 5));
    }
}
#endif
