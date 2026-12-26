using Godot;

namespace VLKT.UI;

/// <summary>Menu ESC: tiếp tục, cài đặt, lưu, về thành, thoát. Không tạm dừng game (co-op vẫn chạy).</summary>
public partial class PauseMenu : GameWindow
{
    private readonly MainController _main;
    private Button _leave = null!;

    public PauseMenu(MainController main)
    {
        _main = main;
        WindowId = "pause"; WindowTitle = "Tạm nghỉ";
        HelpText = "Trò chơi vẫn tiếp tục chạy khi menu mở.";
        SetContentSize(new Vector2(360, 560));
    }

    protected override void Build()
    {
        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        col.AddThemeConstantOverride("separation", 10);
        Body.AddChild(col);
        col.AddChild(ScreenKit.Big("Tiếp tục", () => _main.Ui.Windows.Close("pause"), 300, true));
        col.AddChild(ScreenKit.Big("Cài đặt", () => { _main.Ui.Windows.Close("pause"); _main.Ui.Windows.Open("settings"); }, 300));
        col.AddChild(ScreenKit.Big("Phím tắt", () => { _main.Ui.Windows.Close("pause"); _main.Ui.Windows.Open("keybinds"); }, 300));
        col.AddChild(ScreenKit.Big("Lưu game", () => { _main.Net.SendChatOrCommand("-save"); _main.Ui.Windows.Close("pause"); }, 300));
        _leave = ScreenKit.Big("Rời phụ bản", () => { _main.Ui.Windows.Close("pause"); _main.Net.DoUiAction("leave_dungeon"); }, 300);
        col.AddChild(_leave);
        col.AddChild(ScreenKit.Big("Về Biện Kinh", () => ConfirmDialog.Ask("Dịch chuyển về Biện Kinh?", () => { _main.Ui.Windows.Close("pause"); _main.TeleportLocalPlayerToZone("bien_kinh"); }), 300));
        col.AddChild(ScreenKit.Big("Thoát ra menu chính", () => ConfirmDialog.Ask("Lưu và quay về màn hình chính?",
            () => _main.Net.SaveAndLeave(() => { _main.Net.Disconnect(); GetTree().ReloadCurrentScene(); }), "Thoát ra"), 300));
        col.AddChild(ScreenKit.Big("Thoát game", () => ConfirmDialog.Ask("Lưu và thoát game?",
            () => _main.Net.SaveAndLeave(() => GetTree().Quit()), "Thoát"), 300));
    }

    public override void Refresh() => _leave.Visible = _main.Net.LocalDungeonState is { Completed: false, Failed: false };
}
