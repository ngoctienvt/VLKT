using System.Collections.Generic;
using Godot;

namespace VLKT.UI;

/// <summary>Đổi phím tắt: bấm vào một phím rồi nhấn phím mới (Esc để huỷ). Báo khi trùng với hành động khác.</summary>
public partial class KeybindsWindow : GameWindow
{
    private readonly Dictionary<string, Button> _buttons = new();
    private string _capturing = "";

    public KeybindsWindow()
    {
        WindowId = "keybinds"; WindowTitle = "Phím tắt";
        HelpText = "Bấm vào ô phím rồi nhấn phím mới. Phím trùng sẽ bị từ chối.";
        SetContentSize(new Vector2(520, 640));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        Body.AddChild(root);
        var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 4);
        sc.AddChild(list);
        root.AddChild(sc);
        foreach (var (action, label, _) in Keybinds.Defaults)
        {
            var row = new HBoxContainer();
            var l = ScreenKit.Text(label, VlktTheme.FontBody); l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(l);
            var b = new Button { CustomMinimumSize = new Vector2(120, 32), FocusMode = FocusModeEnum.None };
            string a = action;
            b.Pressed += () => { _capturing = a; RefreshButtons(); };
            _buttons[action] = b;
            row.AddChild(b);
            list.AddChild(row);
        }
        root.AddChild(ScreenKit.Small("Khôi phục mặc định", () => { Keybinds.ResetAll(); _capturing = ""; RefreshButtons(); }, 200));
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        foreach (var (a, b) in _buttons) b.Text = _capturing == a ? "Nhấn phím..." : Keybinds.Label(a);
    }

    public override void _Input(InputEvent e)
    {
        if (_capturing.Length == 0 || !Visible || e is not InputEventKey { Pressed: true, Echo: false } k) return;
        GetViewport().SetInputAsHandled();
        if (k.Keycode != Key.Escape)
        {
            var clash = Keybinds.TryRebind(_capturing, k.Keycode);
            if (clash != null) ToastService.Show($"Phím {OS.GetKeycodeString(k.Keycode)} đã dùng cho \"{clash}\".", ToastKind.Warn);
        }
        _capturing = "";
        RefreshButtons();
    }
}
