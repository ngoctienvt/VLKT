using System;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Nhập IP chủ phòng (Radmin). Kiểm tra định dạng ngay khi gõ; chỉ sang bước chọn nhân vật khi IP hợp lệ.</summary>
public partial class JoinRoomScreen : UiScreen
{
    public Action<string>? OnNext;
    private LineEdit _ip = null!;
    private Label _err = null!;
    private Button _next = null!;
    public string LastIp { get; set; } = "26.";

    protected override void Build()
    {
        var card = ScreenKit.Card(new Vector2(520, 0), 22);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 10);
        v.AddChild(ScreenKit.Text("VÀO PHÒNG BẠN BÈ", VlktTheme.FontTitle, UiColors.Accent, true));
        v.AddChild(ScreenKit.Dim("Nhập IP Radmin VPN của chủ phòng (dạng 26.x.x.x). Chủ phòng thấy IP này ở màn tạo phòng."));
        _ip = new LineEdit { Text = LastIp, PlaceholderText = "26.12.34.56", CustomMinimumSize = new Vector2(0, 42) };
        _ip.TextChanged += _ => Validate(false);
        _ip.TextSubmitted += _ => OnConfirm();
        v.AddChild(_ip);
        _err = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Error);
        v.AddChild(_err);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(ScreenKit.Small("Quay lại (Esc)", () => OnBack?.Invoke(), 140));
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _next = ScreenKit.Big("Tiếp tục: chọn nhân vật", OnConfirm, 280, true);
        row.AddChild(_next);
        v.AddChild(row);
        card.AddChild(v);
        AddChild(ScreenKit.Centered(card));
        Validate(false);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && Visible && _ip != null) _ip.GrabFocus();
    }

    private bool Validate(bool showEmpty)
    {
        string? e = HostAddressValidator.Validate(_ip.Text);
        bool empty = string.IsNullOrWhiteSpace(_ip.Text) || _ip.Text.Trim() == "26.";
        _err.Text = (e != null && (showEmpty || !empty)) ? e : "";
        _next.Disabled = e != null;
        return e == null;
    }

    protected override void OnConfirm()
    {
        if (!Validate(true)) return;
        LastIp = _ip.Text.Trim();
        OnNext?.Invoke(LastIp);
    }
}
