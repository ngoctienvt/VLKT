using System.Linq;
using Godot;

namespace VLKT.UI;

public enum ToastKind { Info, Good, Warn, Error }

/// <summary>Thông báo nổi giữa trên màn hình, tự tắt. Tách khỏi khung chat (log chi tiết vẫn ghi ở tab Hệ thống).</summary>
public partial class ToastService : VBoxContainer
{
    public static ToastService? Instance { get; private set; }
    private const string TextMeta = "toast_text";
    private const int MaxToasts = 2;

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

    private void Drop(Node toast)
    {
        RemoveChild(toast);
        toast.QueueFree();
    }

    private void Push(string text, ToastKind kind, double seconds)
    {
        // Bấm liên tục cùng một nút: thay dòng cũ, không xếp chồng nhiều dòng giống nhau.
        foreach (var same in GetChildren().Where(c => c.GetMeta(TextMeta, "").AsString() == text)) Drop(same);
        while (GetChildCount() >= MaxToasts) Drop(GetChild(0));
        Color c = kind switch { ToastKind.Good => UiColors.Good, ToastKind.Warn => UiColors.Warn, ToastKind.Error => UiColors.Error, _ => UiColors.Text };
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter, Modulate = new Color(1, 1, 1, 0) };
        panel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.04f, 0.09f, 0.10f, 0.88f), c, 6, 1, 18, 8));
        var lbl = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, ThemeTypeVariation = "OutlinedLabel" };
        lbl.AddThemeColorOverride("font_color", c);
        lbl.AddThemeFontSizeOverride("font_size", VlktTheme.FontBody);
        float maxWidth = GetViewportRect().Size.X * (AnchorRight - AnchorLeft) - 36;
        if (lbl.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, VlktTheme.FontBody).X > maxWidth)
        {
            // Câu dài: xuống dòng, không kéo thành một dải ngang màn hình.
            lbl.CustomMinimumSize = new Vector2(maxWidth, 0);
            lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        panel.SetMeta(TextMeta, text);
        panel.AddChild(lbl);
        AddChild(panel);
        var tw = panel.CreateTween();
        tw.TweenProperty(panel, "modulate:a", 1.0f, 0.15);
        tw.TweenInterval(seconds);
        tw.TweenProperty(panel, "modulate:a", 0.0f, 0.4);
        tw.TweenCallback(Callable.From(() => { if (IsInstanceValid(panel)) panel.QueueFree(); }));
    }
}
