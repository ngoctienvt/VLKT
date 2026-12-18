using Godot;

namespace VLKT.UI;

/// <summary>
/// Cài đặt đồ hoạ và giao diện, lưu ở <c>user://settings.cfg</c>. Âm lượng do AudioManager tự lưu riêng.
/// Gọi <see cref="Load"/> + <see cref="Apply"/> khi khởi động; mỗi lần đổi giá trị gọi <see cref="Apply"/> rồi <see cref="Save"/>.
/// </summary>
public static class UiSettings
{
    private const string Path = "user://settings.cfg";
    public static bool Fullscreen { get; set; }
    public static bool VSync { get; set; } = true;
    public static float UiScale { get; set; } = 1f;
    public static bool ShowDamageNumbers { get; set; } = true;
    public static bool ShowTutorial { get; set; } = true;   // tắt được trong Cài đặt
    public static bool TutorialDone { get; set; }
    public static int MaxFps { get; set; }          // 0 = không giới hạn

    public static void Load()
    {
        Keybinds.Load();
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        Fullscreen = (bool)cfg.GetValue("graphics", "fullscreen", false);
        VSync = (bool)cfg.GetValue("graphics", "vsync", true);
        MaxFps = (int)cfg.GetValue("graphics", "max_fps", 0);
        UiScale = Mathf.Clamp((float)(double)cfg.GetValue("ui", "scale", 1.0), 0.75f, 2f);
        ShowDamageNumbers = (bool)cfg.GetValue("ui", "damage_numbers", true);
        ShowTutorial = (bool)cfg.GetValue("ui", "show_tutorial", true);
        TutorialDone = (bool)cfg.GetValue("ui", "tutorial_done", false);
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.Load(Path);   // giữ mục [keys]
        cfg.SetValue("graphics", "fullscreen", Fullscreen);
        cfg.SetValue("graphics", "vsync", VSync);
        cfg.SetValue("graphics", "max_fps", MaxFps);
        cfg.SetValue("ui", "scale", (double)UiScale);
        cfg.SetValue("ui", "damage_numbers", ShowDamageNumbers);
        cfg.SetValue("ui", "show_tutorial", ShowTutorial);
        cfg.SetValue("ui", "tutorial_done", TutorialDone);
        cfg.Save(Path);
    }

    /// <summary>Áp dụng các giá trị hiện tại lên cửa sổ game (bỏ qua khi chạy chụp màn hình để ảnh ổn định).</summary>
    public static void Apply(Window window)
    {
        DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = MaxFps;
        window.ContentScaleFactor = UiScale;
        GD.Print($"[UI_SETTINGS] fullscreen={Fullscreen} vsync={VSync} fps={MaxFps} scale={UiScale} dmg={ShowDamageNumbers}");
        DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }
}
