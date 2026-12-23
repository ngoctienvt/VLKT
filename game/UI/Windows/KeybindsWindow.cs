using System.Collections.Generic;
using System.Linq;
using Godot;

namespace VLKT.UI;

/// <summary>Bảng phím tắt chia nhóm: bấm vào một phím rồi nhấn phím mới (Esc để huỷ). Báo khi trùng với hành động khác.</summary>
public partial class KeybindsWindow : GameWindow
{
    private const float KeyWidth = 120;
    private readonly Dictionary<string, Button> _buttons = new();
    private string _capturing = "";

    public KeybindsWindow()
    {
        WindowId = "keybinds"; WindowTitle = "Phím tắt";
        HelpText = "Bấm vào ô phím rồi nhấn phím mới. Phím trùng sẽ bị từ chối.";
        SetContentSize(new Vector2(920, 640));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        Body.AddChild(root);
        root.AddChild(ScreenKit.Text("Bấm vào ô phím bên phải mỗi dòng rồi nhấn phím mới. Esc để huỷ.", VlktTheme.FontSmall, UiColors.TextDim));
        var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        var columns = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 28);
        sc.AddChild(columns);
        root.AddChild(sc);

        var groups = Keybinds.Defaults.GroupBy(d => d.group).ToList();
        var left = Column(columns);
        var right = Column(columns);
        for (int i = 0; i < groups.Count; i++)
        {
            // Hai nhóm dài nhất chia hai cột, các nhóm ngắn nối tiếp cho cân.
            var column = i % 2 == 0 ? left : right;
            AddHeader(column, groups[i].Key);
            foreach (var (action, label, _, _) in groups[i]) AddRow(column, label, RebindButton(action));
        }
        AddHeader(left, "Phím cố định");
        foreach (var (keys, label) in Keybinds.Fixed)
        {
            var cap = new KeyCap { CustomMinimumSize = new Vector2(KeyWidth, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            cap.SetKey(keys);
            AddRow(left, label, cap);
        }
        root.AddChild(ScreenKit.Small("Khôi phục mặc định", () => { Keybinds.ResetAll(); _capturing = ""; RefreshButtons(); }, 200));
        RefreshButtons();
    }

    private static VBoxContainer Column(HBoxContainer parent)
    {
        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", 4);
        parent.AddChild(v);
        return v;
    }

    private static void AddHeader(VBoxContainer column, string text)
    {
        if (column.GetChildCount() > 0) column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        column.AddChild(ScreenKit.Text(text, VlktTheme.FontBody, UiColors.Accent, true));
    }

    private static void AddRow(VBoxContainer column, string label, Control key)
    {
        var row = new HBoxContainer();
        var l = ScreenKit.Text(label, VlktTheme.FontSmall);
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(l);
        row.AddChild(key);
        column.AddChild(row);
    }

    private Button RebindButton(string action)
    {
        var b = new Button { CustomMinimumSize = new Vector2(KeyWidth, 28), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.Pressed += () => { _capturing = action; RefreshButtons(); };
        _buttons[action] = b;
        return b;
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
            if (clash != null) ToastService.Show($"Phím {Keybinds.NameOf(k.Keycode)} đã dùng cho \"{clash}\".", ToastKind.Warn);
        }
        _capturing = "";
        RefreshButtons();
    }
}
