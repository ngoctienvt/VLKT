using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Chạy với tham số người dùng "ui-capture &lt;baseline|after&gt;": tự mở lần lượt các màn, chụp PNG vào thư mục plan, rồi thoát.
/// Ví dụ: Godot --path game --resolution 1920x1080 -- ui-capture after
/// </summary>
public partial class UiCapture : Node
{
    public static bool LegacyLook { get; set; }

    private MainController _main = null!;
    private string _mode = "after";
    private string _outDir = "";
    private readonly List<(string name, Action setup, double wait)> _steps = new();

    public void Begin(MainController main, string mode)
    {
        _main = main;
        _mode = mode;
        var args = OS.GetCmdlineUserArgs();
        foreach (var a in args)
        {
            // Ví dụ: size=3840x2160 — thử ép cửa sổ vượt màn hình thật để chụp độ phân giải cao
            if (!a.StartsWith("size=")) continue;
            var wh = a[5..].Split('x');
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, true);
            DisplayServer.WindowSetPosition(new Vector2I(0, 0));
            DisplayServer.WindowSetSize(new Vector2I(int.Parse(wh[0]), int.Parse(wh[1])));
        }
        var size = DisplayServer.WindowGetSize();
        string root = ProjectSettings.GlobalizePath("res://").Replace('\\', '/');
        _outDir = OS.GetCmdlineUserArgs().Contains("sandbox-shop")
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "reports", "sandbox-ui"))
            : mode == "atmosphere"
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "261218-1706-thieu-lam-atmosphere", "captures"))
            : mode == "terrain"
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "261218-2013-semi-realistic-terrain", "captures"))
            : mode == "weapons"
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "261218-2128-hero-weapons", "captures"))
            : mode == "hpbars"
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "261218-1647-hp-bar-polish", "captures"))
            : mode == "lighting"
            ? Path.GetFullPath(Path.Combine(root, "..", "plans", "261218-2145-graphics-lighting-materials", "captures"))
            : Path.GetFullPath(Path.Combine(root, "..", "plans", "261217-1550-ui-ux-overhaul", mode));
        Directory.CreateDirectory(_outDir);
        GD.Print($"[UI_CAPTURE] mode={mode} window={size.X}x{size.Y} out={_outDir}");
        BuildSteps();
        _ = RunAsync();
    }

    private void Key(Key k)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false });
    }

    private void BuildSteps()
    {
        if (OS.GetCmdlineUserArgs().Contains("song"))
        {
            _main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-song-" + Guid.NewGuid().ToString("N"));
            _steps.Add(("", () => _main.StartHostGame("song", "Tester", "nga_my", "tuc_gia"), 2));
            _steps.Add(("", () =>
            {
                _main.Hud.NewHud?.HideTutorial();
                var hero = _main.Net.LocalSession!.Entity;
                _main.Net.SendMoveOrder((float)hero.X + 8, (float)hero.Z);
            }, 0.3));
            _steps.Add(("song-start", () =>
            {
                _main.CastHotkeySkill("W");
                var actor = _main.LocalActor!;
                var cam = new Camera3D { Fov = 40 };
                AddChild(cam);
                cam.GlobalPosition = actor.GlobalPosition + new Vector3(3, 2, 4);
                cam.LookAt(actor.GlobalPosition + Vector3.Up * 0.6f);
                cam.MakeCurrent();
            }, 0.5));
            _steps.Add(("song-playing", () => { }, 0.9));
            _steps.Add(("song-repeat", () =>
            {
                var actor = _main.LocalActor!;
                var ap = Presentation.ActorAnimator.FindAnimationPlayer(actor);
                GD.Print($"[SONG] clip={ap?.AssignedAnimation} speed={ap?.SpeedScale} state={_main.Net.LocalSession!.Entity.AnimState}");
            }, 1.1));
            _steps.Add(("song-interrupted", () =>
            {
                var hero = _main.Net.LocalSession!.Entity;
                var channel = _main.Net.Combat!.ChannelOf(hero);
                bool playing = channel?.Skill.Id == "nga_my_tg_04" && !channel.MovedDuringSong &&
                    _main.Hud.NewHud!.Cast.IsVisibleInTree();
                _main.Net.SendMoveOrder((float)hero.X - 5, (float)hero.Z);
                bool stopped = !hero.IsChanneling && !_main.Hud.NewHud!.Cast.Visible;
                GD.Print($"[SONG] playing={playing} duration={channel?.Hold} stopped={stopped}");
                if (!playing || !stopped) GetTree().Quit(1);
            }, 0.5));
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("sandbox-shop"))
        {
            _main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-ui-"+Guid.NewGuid().ToString("N"));
            _steps.Add(("", () => _main.StartHostGame("sandbox_ui", "HiepKhach", "thieu_lam", "tuc_gia"), 7));
            int beforeBrew = 0;
            _steps.Add(("brewing", () => {
                var session = _main.Net.LocalSession!;
                var state = session.Progression;
                var rng = new Random(53);
                for (int i=0; i<100 && (state.MilitarySupplies.GetValueOrDefault(3)<8 || state.CraftResources.GetValueOrDefault("Eitn:1")<3 || state.CraftResources.GetValueOrDefault("KW7k:1")<3); i++)
                    VLKT.Core.ResourceChests.TryReward(state,rng,out _);
                for (int i=0; i<8; i++)
                    if (!_main.Net.DoUiAction("shop_slot", (684+i%2).ToString(), "", 1).Ok)
                    { GD.PushError("Cannot exchange herbs"); GetTree().Quit(4); return; }
                beforeBrew = session.Inventory.Bag.Where(x=>x.ItemId=="pot_hp_1").Sum(x=>x.Quantity);
                _main.Hud.NewHud?.HideTutorial();
                var window=_main.Ui.Windows.Open("progression")!;
                window.FindChildren("*","TabContainer",true,false).OfType<TabContainer>().First().CurrentTab=4;
            }, 1.0));
            _steps.Add(("brewed", () => {
                var window = _main.Ui.Windows.Open("progression")!;
                var button = window.FindChildren("*","Button",true,false).OfType<Button>()
                    .FirstOrDefault(x=>x.Text=="Kim Sáng Tán" && x.IsVisibleInTree() && !x.Disabled);
                if (button==null) { GD.PushError("Missing active brew button"); GetTree().Quit(5); return; }
                var session = _main.Net.LocalSession!;
                var stock = session.Progression.CraftResources;
                int a = stock["KjFc:1"], b = stock["KjFc:2"];
                button.EmitSignal(Button.SignalName.Pressed);
                int delta = session.Inventory.Bag.Where(x=>x.ItemId=="pot_hp_1").Sum(x=>x.Quantity)-beforeBrew;
                GD.Print($"[BrewSmoke] hp={delta} herbs={a-stock["KjFc:1"]},{b-stock["KjFc:2"]}");
                if (delta!=20 || a-stock["KjFc:1"]!=4 || b-stock["KjFc:2"]!=4) GetTree().Quit(6);
            }, 0.8));
            _steps.Add(("forge", () => {
                var window=_main.Ui.Windows.Open("progression")!;
                window.FindChildren("*","TabContainer",true,false).OfType<TabContainer>().First().CurrentTab=5;
            },0.8));
            _steps.Add(("forged", () => {
                var window=_main.Ui.Windows.Open("progression")!;
                var session=_main.Net.LocalSession!;
                var stock=session.Progression.CraftResources;
                int ore=stock.GetValueOrDefault("Eitn:1"), wood=stock.GetValueOrDefault("KW7k:1");
                var button=window.FindChildren("*","Button",true,false).OfType<Button>().FirstOrDefault(x=>x.Text=="Vũ khí" && x.IsVisibleInTree());
                if (button==null || button.Disabled) { GD.PushError("Weapon crafting unavailable"); GetTree().Quit(7); return; }
                button.EmitSignal(Button.SignalName.Pressed);
                string id=session.Inventory.Bag.Last().ItemId;
                GD.Print($"[GearSmoke] {id} ore={ore-stock["Eitn:1"]} wood={wood-stock["KW7k:1"]}");
                if (id is not ("map_equip_3010" or "map_equip_3011" or "map_equip_3012") || ore-stock["Eitn:1"]!=3 || wood-stock["KW7k:1"]!=3) GetTree().Quit(8);
            },0.8));
            _steps.Add(("", () => _main.Ui.Windows.Close("progression"), 0.3));
            foreach (var (unit,option,label) in new[]{("n03M",139,"herbs"),("n0CU",91,"pills")})
            {
                _steps.Add(("", () => {
                    _main.Hud.NewHud?.HideTutorial();
                    var binding=_main.Content.NpcCatalog.FindNpc(unit,"")!;
                    _main.Hud.OpenNpcDialog("npc_giang_ho",binding.Name,unit);
                }, 0.6));
                _steps.Add((label+"-menu", () => { }, 0.2));
                _steps.Add(("", () => {
                    var win=_main.Ui.Windows.Open("npc")!;
                    string title=_main.Content.NpcCatalog.GetMenuOption(option)!.Title;
                    var button=win.FindChildren("*","RichTextLabel",true,false).OfType<RichTextLabel>()
                        .FirstOrDefault(text=>text.Text.Contains(title) && text.GetParent() is Button)?.GetParent() as Button;
                    if (button==null) { GD.PushError("Missing shop option: "+title); GetTree().Quit(2); return; }
                    button.EmitSignal(Button.SignalName.Pressed);
                }, 0.5));
                _steps.Add((label, () => {
                    var slot=_main.Ui.Windows.Open("npc")!.FindChildren("*","Control",true,false).OfType<ItemSlot>()
                        .FirstOrDefault(x=>x.TooltipProvider!=null);
                    if (slot==null) { GD.PushError("Missing shop slots: "+label); GetTree().Quit(3); return; }
                    GD.Print("[Shop] "+slot.TooltipProvider!());
                    slot.EmitSignal(Control.SignalName.MouseEntered);
                }, 1.0));
                _steps.Add(("", () => _main.Ui.Windows.Close("npc"), 0.3));
            }
            return;
        }
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "frontend") >= 0)
        {
            if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "flow") >= 0)
            {
                _steps.Add(("", () => Key(Godot.Key.Enter), 1.0));      // Tiêu đề → chọn nhân vật (Chơi đơn)
                _steps.Add(("flow-select", () => { }, 0.5));
                _steps.Add(("", () => Key(Godot.Key.Enter), 1.0));      // Vào game
                _steps.Add(("flow-loading", () => { }, 0.0));
                _steps.Add(("flow-game", () => { }, 8.0));
                return;
            }
            if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "joinfail") >= 0)
            {
                _steps.Add(("", () => _main.Ui.FrontEnd!.DebugShow("connecting"), 2.0));
                _steps.Add(("fe-connecting", () => { }, 10.5));
                _steps.Add(("fe-connect-timeout", () => { }, 0.2));
                return;
            }
            foreach (var n in new[] { "title", "join", "select", "create", "lobby", "error", "loading" })
            {
                string name = n;
                _steps.Add(($"fe-{name}", () => _main.Ui.FrontEnd!.DebugShow(name), name == "create" ? 3.0 : name == "loading" ? 0.3 : 1.0));
            }
            return;
        }
        if (_mode == "hpbars")
        {
            HpBarCaptureSteps.Append(_steps, _main);
            return;
        }
        if (_mode == "atmosphere")
        {
            AtmosphereCaptureSteps.Append(_steps, _main);
            return;
        }
        if (_mode == "weapons")
        {
            WeaponCaptureSteps.Append(_steps, _main);
            return;
        }
        if (_mode == "lighting")
        {
            LightingMaterialsCaptureSteps.Append(_steps, _main);
            return;
        }
        if (_mode == "terrain")
        {
            TerrainCaptureSteps.Append(_steps, _main);
            return;
        }
        if (_mode == "render-check")
        {
            _steps.Add(("render-plaza", () => _main.StartHostGame("capture", "HiepKhach", "con_lon", "thien_su"), 6.0));
            _steps.Add(("render-taphoa", () =>
            {
                _main.World.UpdateStreamingAround(-324f, 370f);
                _main.Wc3Cam.PanTo(-324f, 370f);
            }, 2.0));
            _steps.Add(("render-southgate", () =>
            {
                _main.World.UpdateStreamingAround(-334f, 396f);
                _main.Wc3Cam.PanTo(-334f, 396f);
            }, 2.0));
            return;
        }
        _steps.Add(("02-hud", () => _main.StartHostGame("capture", "HiepKhach", "thieu_lam", "tuc_gia"), 7));
        if (_mode == "baseline")
        {
            foreach (var (n, k) in new[] { ("03-char-B", Godot.Key.B), ("04-skills-K", Godot.Key.K), ("05-inventory-I", Godot.Key.I), ("06-progression-U", Godot.Key.U), ("07-map-M", Godot.Key.M) })
            {
                var key = k;
                _steps.Add((n, () => Key(key), 0.6));
                _steps.Add(("", () => Key(Godot.Key.Escape), 0.3));
            }
            _steps.Add(("08-npc", () => _main.Hud.OpenNpcDialog("npc_tiem_duoc"), 0.6));
        }
        else
        {
            CaptureSteps.AppendAfter(_steps, _main, Key);
        }
    }

    private async System.Threading.Tasks.Task RunAsync()
    {
        foreach (var (name, setup, wait) in _steps)
        {
            setup();
            await ToSignal(GetTree().CreateTimer(wait), SceneTreeTimer.SignalName.Timeout);
            if (string.IsNullOrEmpty(name)) continue;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage();
            string res = $"{img.GetWidth()}x{img.GetHeight()}";
            string file = Path.Combine(_outDir, $"{res}_{name}.png");
            img.SavePng(file);
            GD.Print($"[UI_CAPTURE] {file}");
        }
        GD.Print("[UI_CAPTURE_DONE]");
        GetTree().Quit(0);
    }
}

/// <summary>Các bước chụp sau khi làm lại UI (mở bằng WindowManager mới). Bổ sung dần theo từng phase.</summary>
public static class CaptureSteps
{
    public static void AppendAfter(List<(string name, Action setup, double wait)> steps, MainController main, Action<Key> press)
    {
        steps.Add(("03-hud-clean", () => { }, 0.5));
        foreach (var (n, k) in new[] { ("04-inventory-I", Key.I), ("05-character-B", Key.B), ("06-skills-K", Key.K), ("09-map-M", Key.M), ("10-progression-U", Key.U), ("12-test-sect-F8", Key.F8) })
        {
            var key = k;
            steps.Add((n, () => press(key), 1.2));
            steps.Add(("", () => press(Key.Escape), 0.4));
        }
        steps.Add(("13-pause-esc", () => press(Key.Escape), 0.8));
        steps.Add(("", () => { main.Ui.Windows.Close("pause"); main.Ui.Windows.Open("settings"); }, 0.8));
        steps.Add(("14-settings", () => { }, 0.3));
        steps.Add(("", () => press(Key.Escape), 0.4));
        steps.Add(("", () => main.Ui.Windows.Open("keybinds"), 0.6));
        steps.Add(("15-keybinds", () => { }, 0.3));
        steps.Add(("", () => main.Ui.Windows.Close("keybinds"), 0.3));
        steps.Add(("", () => { if (main.Ui.Windows.Open("dungeon_result") is DungeonResultWindow w) w.SetResult("Tàng Kiếm Sơn Trang", true, 912, 3, 50, 500); }, 0.6));
        steps.Add(("16-dungeon-result", () => { }, 0.3));
        steps.Add(("", () => main.Ui.Windows.Close("dungeon_result"), 0.3));
        steps.Add(("", () => main.Hud.NewHud?.ShowTutorial(), 0.6));
        steps.Add(("17-tutorial", () => { }, 0.3));
        steps.Add(("", () => { UiSettings.TutorialDone = true; main.Hud.NewHud?.HideTutorial(); }, 0.1));
        steps.Add(("", () => { var q = main.Content.Quests.Keys.First(); main.Net.DoUiAction("accept", q); }, 0.6));
        steps.Add(("11-quests-J", () => press(Key.J), 1.0));
        steps.Add(("", () => press(Key.Escape), 0.3));
        steps.Add(("07-npc-shop", () => main.Hud.OpenNpcDialog("npc_tiem_duoc"), 1.0));
        steps.Add(("", () => press(Key.Escape), 0.3));
        steps.Add(("08-npc-quest", () => main.Hud.OpenNpcDialog(main.Content.Npcs.Values.First(n => n.QuestIds.Count > 0).Id), 1.0));
    }
}
