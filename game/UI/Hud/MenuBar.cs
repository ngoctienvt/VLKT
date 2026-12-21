using System;
using System.Linq;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Cụm góc dưới-phải chuẩn VLKT 2.396:
/// Dòng đếm ngược báo danh hoạt động phía trên + hàng nút menu chính dùng icon PNG gốc của game + nhóm công cụ test.
/// </summary>
public partial class MenuBar : VBoxContainer
{
    public Action<string>? OnMenu;

    private readonly Label _ticker = ScreenKit.Text("", VlktTheme.FontTiny + 1, UiColors.GoldBright, true, HorizontalAlignment.Right);
    private double _tickerTime;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);

        _ticker.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _ticker.MouseFilter = MouseFilterEnum.Stop;
        TooltipService.Attach(_ticker, "[b]Lịch Báo Danh Hoạt Động[/b]\nBấm [color=#ffd166]TAB[/color] để mở bảng Thời Gian Hoạt Động đầy đủ.");
        _ticker.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                OnMenu?.Invoke("activity");
        };
        AddChild(_ticker);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 4);

        // 6 nút cốt lõi theo đúng thứ tự VLKT 2.396 + Kinh Mạch — dùng icon PNG gốc từ data/raw
        AddIconBtn(row, "character", "Nhân Vật", "B", "icons/shop/KX_cuonghoa_ao.png");
        AddIconBtn(row, "inventory", "Hành Trang", "I", "icons/shop/BTNruonghoatbat1.png");
        AddIconBtn(row, "skills", "Kỹ Năng", "K", "icons/shop/BTNButton_kythuat.png");
        AddIconBtn(row, "mattich", "Mật Tịch", "Y", "ui/items/mattich_1_1.png");
        AddIconBtn(row, "lifeskill", "K.N Sống", "O", "icons/shop/BTNButtonIcon_cuonghoa.png");
        AddIconBtn(row, "quests", "Nhiệm Vụ", "J", "icons/shop/BTNButton_baodanh.png");
        AddIconBtn(row, "kinhmach", "Kinh Mạch", "L", "icons/shop/BTNthuongchuyensinh1.png");

        var sep = new ColorRect { Color = new Color(UiColors.Jade, 0.5f), CustomMinimumSize = new Vector2(2, 42), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(sep);

        AddTestBtn(row, "test_sect", "Phái", "Đổi Phái nhanh", "F8");
        AddTestBtn(row, "test_home", "Về", "Về Biện Kinh", "");
        AddTestBtn(row, "test_save", "Lưu", "Lưu nhân vật (-save)", "");
        AddChild(row);
        UpdateTicker();
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        _tickerTime += delta;
        if (_tickerTime >= 1.0)
        {
            _tickerTime = 0;
            UpdateTicker();
        }
    }

    private void UpdateTicker()
    {
        var now = Time.GetTicksMsec() / 1000;
        string Fmt(ulong periodSec, ulong offsetSec)
        {
            ulong rem = periodSec - ((now + offsetSec) % periodSec);
            return $"{rem / 60:D2}m : {rem % 60:D2}s";
        }
        _ticker.Text =
            $"- Thái Hư Huyền Cảnh báo danh: {Fmt(900, 380)}\n" +
            $"- Sát Thủ Đường báo danh: {Fmt(900, 320)}\n" +
            $"- Lương Sơn Bạc báo danh: {Fmt(600, 320)}";
    }

    private void AddIconBtn(HBoxContainer row, string id, string name, string defaultHk, string iconPath)
    {
        var b = new Button
        {
            CustomMinimumSize = new Vector2(64, 54),
            ClipContents = true,
            FocusMode = FocusModeEnum.None,
            ThemeTypeVariation = "SlotButton"
        };
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        v.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        v.AddThemeConstantOverride("separation", 1);

        var tex = UiAssets.Load(iconPath);
        var ic = new TextureRect
        {
            Texture = tex,
            CustomMinimumSize = new Vector2(34, 34),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        // Tên nằm gọn dưới icon (cắt nếu dài), phím tắt là nhãn nhỏ ở góc trên phải: trước đây "Tên(Phím)" rộng hơn nút nên chữ các nút đè lên nhau.
        var lbl = ScreenKit.Text(name, VlktTheme.FontTiny - 1, UiColors.GoldBright, true, HorizontalAlignment.Center);
        lbl.MouseFilter = MouseFilterEnum.Ignore;
        lbl.ClipText = true;
        lbl.CustomMinimumSize = new Vector2(60, 0);
        var hkLbl = ScreenKit.Text("", VlktTheme.FontTiny - 2, Colors.White, true, HorizontalAlignment.Right);
        hkLbl.MouseFilter = MouseFilterEnum.Ignore;
        hkLbl.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        hkLbl.OffsetLeft = -24; hkLbl.OffsetRight = -3; hkLbl.OffsetTop = 1; hkLbl.OffsetBottom = 14;

        void SyncLabel()
        {
            string hk = Keybinds.Defaults.Any(d => d.action == id) ? Keybinds.Label(id) : defaultHk;
            hkLbl.Text = hk;
        }
        SyncLabel();
        if (Keybinds.Defaults.Any(d => d.action == id)) Keybinds.Changed += () => { if (IsInstanceValid(hkLbl)) SyncLabel(); };

        v.AddChild(ic);
        v.AddChild(lbl);
        b.AddChild(v);
        b.AddChild(hkLbl);
        b.Pressed += () => OnMenu?.Invoke(id);
        TooltipService.Attach(b, () =>
        {
            string hk = Keybinds.Defaults.Any(d => d.action == id) ? Keybinds.Label(id) : defaultHk;
            return $"[b]{name}[/b]" + (hk.Length > 0 ? $"  [color=#ffd166]({hk})[/color]" : "");
        });
        row.AddChild(b);
    }

    private void AddTestBtn(HBoxContainer row, string id, string label, string name, string hotkey)
    {
        var b = new Button
        {
            Text = label,
            CustomMinimumSize = new Vector2(38, 52),
            FocusMode = FocusModeEnum.None,
            ThemeTypeVariation = "SlotButton"
        };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
        b.AddThemeColorOverride("font_color", UiColors.Warn);
        b.Pressed += () => OnMenu?.Invoke(id);
        TooltipService.Attach(b, $"[b]{name}[/b]" + (hotkey.Length > 0 ? $"  [color=#ffd166]({hotkey})[/color]" : "") + "\n[color=#ffa633]Công cụ test[/color]");
        row.AddChild(b);
    }
}
