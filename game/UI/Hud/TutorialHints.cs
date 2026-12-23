using Godot;

namespace VLKT.UI;

/// <summary>
/// Hướng dẫn lần đầu vào game: 5 gợi ý ngắn, mỗi gợi ý đặt gần vùng giao diện liên quan, có "Tiếp" và "Bỏ qua".
/// Chỉ hiện một lần (đánh dấu trong settings.cfg) và có thể tắt hẳn trong Cài đặt.
/// </summary>
public partial class TutorialHints : PanelContainer
{
    // (nội dung, neo ngang 0..1, neo dọc 0..1, mũi tên chỉ vào vùng nào)
    private static (string text, float ax, float ay, string where)[] Steps => new (string, float, float, string)[]
    {
        ("Chuột phải lên mặt đất để di chuyển nhân vật.", 0.5f, 0.55f, ""),
        ($"Chuột phải lên quái để tấn công. Nhấn {Keybinds.Label("attack_move")} rồi bấm vào quái để tấn công theo hướng chỉ định.", 0.5f, 0.55f, ""),
        ($"Phím in trên góc mỗi ô là phím dùng chiêu đó. Mở bảng Kỹ Năng ({Keybinds.Label("skills")}) và kéo chiêu vào thanh này để đổi ô.", 0.5f, 0.80f, "▼ Thanh kỹ năng"),
        ("Bấm vào NPC có dấu ! vàng để nhận nhiệm vụ, dấu ? xanh để trả nhiệm vụ.", 0.5f, 0.45f, ""),
        ("Các bảng mở từ menu này, bấm Xem thêm để xem đủ. Phím tắt in ngay trên nút, đổi phím trong Cài Đặt.", 0.82f, 0.80f, "Menu ở góc dưới phải ▶"),
    };

    private int _step;
    private readonly Label _text = ScreenKit.Text("", VlktTheme.FontBody, UiColors.Text, false);
    private readonly Label _where = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Accent, true);
    private readonly Label _counter = ScreenKit.Dim("");
    private Button _next = null!;

    /// <summary>Hiện hướng dẫn nếu chưa xem và chưa bị tắt.</summary>
    public static bool ShouldShow => UiSettings.ShowTutorial && !UiSettings.TutorialDone;

    public override void _Ready()
    {
        Visible = false;
        ThemeTypeVariation = "HudPanel";
        MouseFilter = MouseFilterEnum.Stop;
        CustomMinimumSize = new Vector2(460, 0);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(440, 0);
        v.AddChild(ScreenKit.Text("Hướng dẫn", VlktTheme.FontHeader, UiColors.Accent, true));
        v.AddChild(_text);
        v.AddChild(_where);
        var row = new HBoxContainer();
        _counter.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(_counter);
        row.AddChild(ScreenKit.Small("Bỏ qua", Finish, 90));
        _next = ScreenKit.Small("Tiếp", Next, 90);
        row.AddChild(_next);
        v.AddChild(row);
        AddChild(v);
    }

    public void Begin()
    {
        if (!ShouldShow) return;
        _step = 0;
        Visible = true;
        Show(_step);
    }

    private void Next()
    {
        _step++;
        if (_step >= Steps.Length) Finish(); else Show(_step);
    }

    private void Finish()
    {
        Visible = false;
        UiSettings.TutorialDone = true;
        UiSettings.Save();
    }

    private void Show(int i)
    {
        var s = Steps[i];
        _text.Text = s.text;
        _where.Text = s.where;
        _where.Visible = s.where.Length > 0;
        _counter.Text = $"{i + 1}/{Steps.Length}";
        _next.Text = i == Steps.Length - 1 ? "Xong" : "Tiếp";
        SetAnchorsPreset(LayoutPreset.TopLeft);
        ResetSize();
        var vp = GetViewportRect().Size;
        Position = new Vector2(Mathf.Clamp(vp.X * s.ax - 230, 10, vp.X - 480), Mathf.Clamp(vp.Y * s.ay - 120, 10, vp.Y - 220));
    }
}
