using Godot;

namespace VLKT.UI;

/// <summary>
/// Nắp phím: nền sáng, chữ đậm màu, nhìn như phím thật để luôn đọc được trên icon nhiều màu.
/// Gắn <see cref="Action"/> thì chữ tự đổi theo bảng phím người chơi đặt; <see cref="SetKey"/> dùng cho phím cố định.
/// </summary>
public partial class KeyCap : Label
{
    private string _action = "";

    /// <summary>Mã hành động trong <see cref="Keybinds"/>.</summary>
    public string Action { get => _action; set { _action = value; Sync(); } }

    public KeyCap()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        CustomMinimumSize = new Vector2(18, 0);
        Visible = false;
        var box = VlktTheme.Flat(new Color(0.97f, 0.93f, 0.80f), new Color(0.30f, 0.20f, 0.08f), 3, 1, 4, 0);
        box.BorderWidthBottom = 2;
        AddThemeStyleboxOverride("normal", box);
        AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny - 1);
        AddThemeColorOverride("font_color", UiColors.InkText);
    }

    public void SetKey(string key)
    {
        Text = key;
        Visible = key.Length > 0;
    }

    private void Sync() { if (_action.Length > 0) SetKey(Keybinds.Label(_action)); }

    public override void _EnterTree() { Keybinds.Changed += Sync; Sync(); }
    public override void _ExitTree() => Keybinds.Changed -= Sync;
}
