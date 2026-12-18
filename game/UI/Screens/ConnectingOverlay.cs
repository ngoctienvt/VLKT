using System;
using Godot;

namespace VLKT.UI;

/// <summary>Lớp phủ khi vào phòng bạn bè: "Đang kết nối…" kèm nút Huỷ, hoặc thông báo lỗi dễ hiểu.</summary>
public partial class ConnectingOverlay : Control
{
    private Label _title = null!, _msg = null!;
    private Button _action = null!;
    private Action? _onAction;
    private double _elapsed;
    private string _baseMsg = "";
    private bool _counting;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Ignore };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(dim);
        var card = ScreenKit.Card(new Vector2(480, 0), 22);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 12);
        _title = ScreenKit.Text("", VlktTheme.FontTitle, UiColors.Accent, true, HorizontalAlignment.Center);
        _msg = ScreenKit.Dim("", VlktTheme.FontBody);
        _msg.HorizontalAlignment = HorizontalAlignment.Center;
        _action = ScreenKit.Big("Huỷ", () => _onAction?.Invoke(), 200);
        _action.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        v.AddChild(_title); v.AddChild(_msg); v.AddChild(_action);
        card.AddChild(v);
        AddChild(ScreenKit.Centered(card));
    }

    public void ShowConnecting(string ip, Action onCancel)
    {
        Visible = true; _counting = true; _elapsed = 0;
        _title.Text = "Đang kết nối…";
        _title.AddThemeColorOverride("font_color", UiColors.Accent);
        _baseMsg = $"Đang tìm phòng ở {ip}";
        _msg.Text = _baseMsg;
        _action.Text = "Huỷ (Esc)";
        _onAction = onCancel;
        _action.GrabFocus();
    }

    public void ShowError(string message, Action onClose)
    {
        Visible = true; _counting = false;
        _title.Text = "Không vào được phòng";
        _title.AddThemeColorOverride("font_color", UiColors.Error);
        _msg.Text = message;
        _action.Text = "Quay lại";
        _onAction = onClose;
        _action.GrabFocus();
    }

    public void Close() { Visible = false; _counting = false; }

    public override void _Process(double delta)
    {
        if (!Visible || !_counting) return;
        _elapsed += delta;
        _msg.Text = $"{_baseMsg} ({(int)_elapsed}s)";
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false } k && (k.Keycode == Key.Escape || k.Keycode is Key.Enter or Key.KpEnter))
        { _onAction?.Invoke(); GetViewport().SetInputAsHandled(); }
    }
}
