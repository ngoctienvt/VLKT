using System;
using Godot;

namespace VLKT.UI;

/// <summary>Hộp xác nhận modal: Enter = đồng ý, Esc = huỷ. Dùng cho thao tác đắt/không hoàn tác.</summary>
public partial class ConfirmDialog : Control
{
    public static ConfirmDialog? Instance { get; private set; }
    private Label _msg = null!;
    private Button _yes = null!, _no = null!;
    private Action? _onYes;
    private Action? _onNo;

    public static bool IsOpen => Instance != null && Instance.Visible;

    public override void _Ready()
    {
        Instance = this;
        Visible = false;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ZIndex = 90;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        var center = new CenterContainer { AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore };
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(440, 0) };
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 16);
        _msg = new Label { AutowrapMode = TextServer.AutowrapMode.Word, HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(400, 0) };
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 16);
        _yes = new Button { Text = "Đồng ý", CustomMinimumSize = new Vector2(130, 40) };
        _no = new Button { Text = "Huỷ", CustomMinimumSize = new Vector2(130, 40) };
        _yes.Pressed += () => Close(true);
        _no.Pressed += () => Close(false);
        row.AddChild(_yes); row.AddChild(_no);
        v.AddChild(_msg); v.AddChild(row);
        panel.AddChild(v);
        center.AddChild(panel);
        AddChild(center);
    }

    public static void Ask(string message, Action onYes, string yesText = "Đồng ý", Action? onNo = null, string noText = "Huỷ", bool closeOnYes = true, bool clickOnly = false)
        => Instance?.Open(message, onYes, yesText, onNo, noText, closeOnYes, clickOnly);

    public static void UpdatePrompt(string message, bool? yesDisabled = null, string? yesText = null)
        => Instance?.ApplyUpdate(message, yesDisabled, yesText);

    public static void CloseIfOpen()
    {
        if (Instance == null || !Instance.Visible) return;
        Instance.Visible = false;
        Instance._onYes = null;
        Instance._onNo = null;
        Instance._yes.Disabled = false;
    }

    private bool _closeOnYes = true;
    /// <summary>Hộp thoại tự bật lên giữa trận: Enter và phím cách không được tính là đồng ý.</summary>
    private bool _clickOnly;

    private void Open(string message, Action onYes, string yesText, Action? onNo, string noText, bool closeOnYes, bool clickOnly)
    {
        _msg.Text = message;
        _yes.Text = yesText;
        _yes.Disabled = false;
        _no.Text = noText;
        _closeOnYes = closeOnYes;
        _clickOnly = clickOnly;
        _onYes = onYes;
        _onNo = onNo;
        Visible = true;
        if (!clickOnly) _yes.GrabFocus();
    }

    private void ApplyUpdate(string message, bool? yesDisabled, string? yesText)
    {
        if (!Visible) return;
        _msg.Text = message;
        if (yesDisabled.HasValue) _yes.Disabled = yesDisabled.Value;
        if (yesText != null) _yes.Text = yesText;
    }

    private void Close(bool yes)
    {
        if (yes && !_closeOnYes)
        {
            if (_yes.Disabled) return;
            _onYes?.Invoke();
            return;
        }
        Visible = false;
        _yes.Disabled = false;
        var cb = yes ? _onYes : _onNo;
        _onYes = null; _onNo = null;
        cb?.Invoke();
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || e is not InputEventKey { Pressed: true, Echo: false } k) return;
        var vp = GetViewport();   // lấy trước: hành động xác nhận có thể nạp lại cả cảnh (thoát ra menu chính)
        if (k.Keycode == Key.Escape) { Close(false); vp.SetInputAsHandled(); }
        else if (!_clickOnly && k.Keycode is (Key.Enter or Key.KpEnter)) { Close(true); vp.SetInputAsHandled(); }
    }
}
