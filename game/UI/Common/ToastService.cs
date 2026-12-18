using Godot;

namespace VLKT.UI;

public enum ToastKind { Info, Good, Warn, Error }

/// <summary>Thông báo nổi giữa trên màn hình, tự tắt. Tách khỏi khung chat (log chi tiết vẫn ghi ở tab Hệ thống).</summary>
public partial class ToastService : VBoxContainer
{
    public static ToastService? Instance { get; private set; }
    private const int MaxToasts = 4;

    public override void _Ready()
    {
        Instance = this;
        MouseFilter = MouseFilterEnum.Ignore;
        AnchorLeft = 0.3f; AnchorRight = 0.7f; AnchorTop = 0.14f;
        Alignment = AlignmentMode.Begin;
        AddThemeConstantOverride("separation", 6);
    }

    /// <summary>Gắn âm thanh giao diện: được gọi mỗi khi có thông báo (Error/Warn → tiếng lỗi, Good → tiếng gợi ý).</summary>
    public static System.Action<ToastKind>? OnShown;

    public static void Show(string text, ToastKind kind = ToastKind.Info, double seconds = 3.0)
    {
        OnShown?.Invoke(kind);
        Instance?.Push(text, kind, seconds);
    }

    private void Push(string text, ToastKind kind, double seconds)
    {
        while (GetChildCount() >= MaxToasts)
        {
            var old = GetChild(0);
            RemoveChild(old);
            old.QueueFree();
        }
        Color c = kind switch { ToastKind.Good => UiColors.Good, ToastKind.Warn => UiColors.Warn, ToastKind.Error => UiColors.Error, _ => UiColors.Text };
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter, Modulate = new Color(1, 1, 1, 0) };
        panel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.04f, 0.09f, 0.10f, 0.88f), c, 6, 1, 18, 8));
        var lbl = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, ThemeTypeVariation = "OutlinedLabel" };
        lbl.AddThemeColorOverride("font_color", c);
        lbl.AddThemeFontSizeOverride("font_size", VlktTheme.FontHeader);
        panel.AddChild(lbl);
        AddChild(panel);
        var tw = panel.CreateTween();
        tw.TweenProperty(panel, "modulate:a", 1.0f, 0.15);
        tw.TweenInterval(seconds);
        tw.TweenProperty(panel, "modulate:a", 0.0f, 0.4);
        tw.TweenCallback(Callable.From(() => { if (IsInstanceValid(panel)) panel.QueueFree(); }));
    }
}
