using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Hộp chọn độ khó khi vào phụ bản qua NPC: mỗi bậc chuyển sinh chọn được là một nút, bấm là đăng ký ngay. Esc = thôi.
/// Phụ bản chỉ có một bậc thì đăng ký luôn, không hỏi.
/// </summary>
public partial class DungeonDifficultyDialog : Control
{
    private const int Columns = 3;
    private static DungeonDifficultyDialog? _instance;
    private readonly Label _title = ScreenKit.Text("", VlktTheme.FontTitle, UiColors.GoldBright, true, HorizontalAlignment.Center);
    private readonly GridContainer _choices = new() { Columns = Columns, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private MainController? _main;
    private string _dungeonId = "";

    public static bool IsOpen => _instance is { Visible: true };

    /// <summary>
    /// Đăng ký vào phụ bản, hỏi độ khó trước nếu có từ hai bậc để chọn.
    /// <paramref name="alwaysAsk"/>: hỏi cả khi chỉ có một bậc, cho lối vào chạm chân là mở.
    /// </summary>
    public static void Enter(MainController main, string dungeonId, bool alwaysAsk = false)
    {
        if (_instance != null && main.Net.LocalSession is { } s && main.Content.Dungeons.TryGetValue(dungeonId, out var def))
        {
            var choices = DungeonDifficulty.Choices(def, s.Progression.ChuyenSinh, s.IsDebugTestMode).ToList();
            if (choices.Count > (alwaysAsk ? 0 : 1))
            {
                _instance.Open(main, def, choices);
                return;
            }
        }
        main.Net.DoUiAction("dungeon", dungeonId);
    }

    public override void _Ready()
    {
        _instance = this;
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ZIndex = 90;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(520, 0) };
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 14);
        _choices.AddThemeConstantOverride("h_separation", 10);
        _choices.AddThemeConstantOverride("v_separation", 10);
        v.AddChild(_title);
        v.AddChild(ScreenKit.Text("Chọn độ khó. Cả đội đi cùng sẽ đánh ở độ khó này.", VlktTheme.FontBody, UiColors.TextDim, false, HorizontalAlignment.Center));
        v.AddChild(_choices);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 16);
        var auto = Choice("Tự động", DungeonDifficulty.Auto);
        auto.TooltipText = "Theo người có Chuyển Sinh thấp nhất trong đội, có tính lệnh giảm cấp độ ở NPC.";
        var cancel = new Button { Text = "Huỷ", CustomMinimumSize = new Vector2(150, 40), FocusMode = FocusModeEnum.None };
        cancel.Pressed += () => Visible = false;
        row.AddChild(auto);
        row.AddChild(cancel);
        v.AddChild(row);
        panel.AddChild(v);
        center.AddChild(panel);
        AddChild(center);
    }

    public override void _ExitTree() { if (_instance == this) _instance = null; }

    private void Open(MainController main, DungeonDefinition def, System.Collections.Generic.List<int> choices)
    {
        (_main, _dungeonId, _title.Text) = (main, def.Id, def.Name);
        foreach (var c in _choices.GetChildren()) { _choices.RemoveChild(c); c.QueueFree(); }
        foreach (int cs in choices) _choices.AddChild(Choice($"Chuyển Sinh {cs}", cs));
        Visible = true;
    }

    private Button Choice(string text, int cs)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(150, 40), FocusMode = FocusModeEnum.None };
        b.Pressed += () =>
        {
            Visible = false;
            _main?.Net.DoUiAction("dungeon", _dungeonId, cs == DungeonDifficulty.Auto ? "" : cs.ToString());
        };
        return b;
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape }) return;
        Visible = false;
        GetViewport().SetInputAsHandled();
    }
}
