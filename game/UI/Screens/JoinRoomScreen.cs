using System;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Tự dò phòng Radmin và hỗ trợ nhập IPv4 kèm cổng.</summary>
public partial class JoinRoomScreen : UiScreen
{
    public Action<string, int>? OnNext;
    private readonly RoomDiscovery _browser = new(true, msg => GD.Print(msg));
    private Label _status = null!;
    private VBoxContainer _list = null!;
    private double _nextScan;
    private string _last = "";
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
        _status = ScreenKit.Dim("Đang tìm phòng qua Radmin VPN…");
        v.AddChild(_status);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 144) };
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(_list);
        v.AddChild(scroll);
        v.AddChild(ScreenKit.Dim("Hoặc nhập IP chủ phòng (có thể thêm :cổng)"));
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
        if (what != NotificationVisibilityChanged || _ip == null) return;
        if (!IsVisibleInTree()) { _browser.Dispose(); _nextScan = 0; }
        else _ip.GrabFocus();
    }

    public override void _ExitTree() => _browser.Dispose();

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || _list == null) return;
        double now = Time.GetTicksMsec() / 1000d;
        if (now < _nextScan) return;
        _nextScan = now + 0.5;
        bool active = _browser.Tick(now);
        string current = string.Join(";", _browser.Rooms);
        _status.Text = !active ? "Chưa dò được phòng. Kiểm tra Radmin VPN."
            : current == "" ? "Đang tìm phòng qua Radmin VPN…" : "Chọn phòng để vào";
        if (_last == current) return;
        _last = current;
        foreach (var node in _list.GetChildren()) { _list.RemoveChild(node); node.QueueFree(); }
        foreach (var room in _browser.Rooms)
        {
            var button = ScreenKit.Small($"{room.Name}   ·   {room.Players}/4   ·   {room.Address}:{room.Port}",
                () => OnNext?.Invoke(room.Address, room.Port), 420);
            button.Disabled = room.Players >= 4;
            button.ClipText = true;
            _list.AddChild(button);
        }
    }

    private bool Validate(bool showEmpty)
    {
        var parts = _ip.Text.Trim().Split(':');
        string? e = HostAddressValidator.Validate(parts[0]);
        if (parts.Length > 2 || parts.Length == 2 && (!ushort.TryParse(parts[1], out var port) || port == 0))
            e = "Cổng phải từ 1 đến 65535.";
        bool empty = string.IsNullOrWhiteSpace(_ip.Text) || _ip.Text.Trim() == "26.";
        _err.Text = (e != null && (showEmpty || !empty)) ? e : "";
        _next.Disabled = e != null;
        return e == null;
    }

    protected override void OnConfirm()
    {
        if (!Validate(true)) return;
        LastIp = _ip.Text.Trim();
        var parts = LastIp.Split(':');
        OnNext?.Invoke(parts[0], parts.Length == 2 ? int.Parse(parts[1]) : Net.CoopNetworkManager.DefaultPort);
    }
}
