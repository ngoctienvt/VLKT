using System;
using Godot;

namespace VLKT.UI;

/// <summary>
/// Menu chính (dưới-phải), liệt kê các bảng của game (riêng Hoạt Động nằm dưới khung nhân vật). Chỉ bốn bảng dùng thường xuyên nằm sẵn trên màn hình;
/// phần còn lại nằm trong bảng bung của nút "Xem thêm", tự đóng khi chọn, bấm ra ngoài hoặc nhấn Esc.
/// </summary>
public partial class MenuBar : VBoxContainer
{
    public Action<string>? OnMenu;
    /// <summary>Phòng có bật nội dung "Mở rộng" không; tắt thì ẩn nút Khám Phá.</summary>
    public Func<bool> HasExploration = () => false;
    private const string ExplorationId = "kham_pha";
    private HudEntryButton? _exploration;

    private static readonly (string id, string name, string icon, string what)[] Main =
    {
        ("character", "Nhân Vật", "icons/shop/BTNvatpham_33.png", "Trang bị đang mặc, thuộc tính, điểm tiềm năng và danh hiệu."),
        ("inventory", "Hành Trang", "icons/shop/BTNvatpham_169.png", "Túi đồ, dùng vật phẩm, khảm đá."),
        ("skills", "Kỹ Năng", "icons/shop/BTNButton_kythuat.png", "Học và nâng chiêu môn phái, kéo chiêu xuống thanh kỹ năng."),
        ("quests", "Nhiệm Vụ", "icons/shop/BTNvatpham_421.png", "Nhiệm vụ đang làm, có thể nhận và đã xong."),
    };
    private static readonly (string id, string name, string icon, string what)[] More =
    {
        ("mattich", "Mật Tịch", "ui/items/mattich_1_1.png", "Mật tịch môn phái, yếu quyết và mật tịch giang hồ."),
        ("kinhmach", "Kinh Mạch", "icons/shop/BTNvatpham_396.png", "Đả thông huyệt đạo và dung nạp chân khí."),
        ("progression", "Tiến Cấp", "icons/shop/chuyensinhan2.png", "Chuyển Sinh, Hoá Cảnh và Kim Xà."),
        ("lifeskill", "Kỹ Năng Sống", "icons/shop/BTNButtonIcon_cuonghoa.png", "Thu thập nguyên liệu, rèn trang bị, luyện đan."),
        ("lichduyet", "Lịch Duyệt", "icons/shop/BTNvatpham_142.png", "Cấp Lịch Duyệt, nhận Phúc Lợi, đổi Ngoại Hình và mua ở Kỳ Trân Các."),
        ("guild", "Bang Hội", "icons/shop/BTNvatpham_84.png", "Thông tin bang, thành viên và phúc lợi bang."),
        ("ride", "Thú Cưỡi", "icons/cosmetics/BTNicon_thucuoi1.png", "Lên hoặc xuống thú cưỡi. Chọn thú trong Lịch Duyệt, mục Ngoại Hình."),
        ("companion", "Đồng Hành", "icons/cosmetics/Pet_icon26.png", "Xuất chiến, thu hồi đồng hành và xem kỹ năng của nó."),
        (ExplorationId, "Khám Phá", "icons/shop/BTNvatpham_44.png", "Tiến độ khám phá từng vùng và đổi trang mật tịch."),
        ("wiki", "Wiki", "ui/items/mattich_2_1.png", "Tra cứu vật phẩm, quái, phụ bản và cách chơi ngay trong game."),
        ("settings", "Cài Đặt", "icons/shop/STIButton_CoQuan.png", "Âm thanh, đồ hoạ, giao diện và đổi phím tắt."),
        ("pause", "Menu", "icons/shop/BTNvatpham_158.png", "Lưu game, về Biện Kinh, xem phím tắt, thoát."),
    };

    private static readonly Vector2 MainSize = new(70, 48);
    private const int MainIcon = 26, MoreColumns = 2;

    private readonly PanelContainer _more = new() { ThemeTypeVariation = "HudPanel", Visible = false };

    /// <summary>Nút chữ, không icon: đây là chỗ mở thêm chứ không phải một bảng như các nút bên cạnh.</summary>
    private readonly Button _moreToggle = new() { Text = ClosedText, CustomMinimumSize = new Vector2(100, MainSize.Y), FocusMode = FocusModeEnum.None, ThemeTypeVariation = "SlotButton" };
    private const string ClosedText = "Xem thêm ▲", OpenText = "Thu gọn ▼";

    public bool MoreOpen
    {
        get => _more.Visible;
        set { if (_exploration != null) _exploration.Visible = HasExploration(); _more.Visible = value; _moreToggle.Text = value ? OpenText : ClosedText; }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);

        var grid = new GridContainer { Columns = MoreColumns };
        grid.AddThemeConstantOverride("h_separation", 2);
        grid.AddThemeConstantOverride("v_separation", 2);
        foreach (var item in More) grid.AddChild(MoreButton(item));
        _more.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        _more.AddChild(grid);
        AddChild(_more);

        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkEnd };
        row.AddThemeConstantOverride("separation", 2);
        foreach (var (id, name, icon, what) in Main)
        {
            var b = MainButton(name, icon, id);
            b.Pressed += () => Choose(id);
            b.Describe(() => name, () => what);
            row.AddChild(b);
        }
        _moreToggle.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
        _moreToggle.AddThemeColorOverride("font_color", UiColors.GoldBright);
        _moreToggle.AddThemeStyleboxOverride("normal", QuietBox());
        _moreToggle.Pressed += () => MoreOpen = !MoreOpen;
        row.AddChild(_moreToggle);
        AddChild(row);
    }

    private static StyleBoxFlat QuietBox() => VlktTheme.Flat(new Color(UiColors.SlotBg, 0.45f), Colors.Transparent, 3, 0, 2, 2);

    /// <summary>Nền mờ, không viền để hàng nút chìm vào cảnh; rê chuột mới sáng lên.</summary>
    private static HudButton MainButton(string name, string icon, string action)
    {
        var b = new HudButton(name, icon, action, MainSize, MainIcon);
        b.AddThemeStyleboxOverride("normal", QuietBox());
        return b;
    }

    private HudEntryButton MoreButton((string id, string name, string icon, string what) item)
    {
        var b = new HudEntryButton(item.id, item.name, item.icon, item.what);
        b.Pressed += () => Choose(item.id);
        if (item.id == ExplorationId) _exploration = b;
        return b;
    }

    private void Choose(string id)
    {
        MoreOpen = false;
        OnMenu?.Invoke(id);
    }

    public override void _Input(InputEvent @event)
    {
        if (!MoreOpen || !IsVisibleInTree()) return;
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            MoreOpen = false;
            GetViewport().SetInputAsHandled();
        }
        // Bấm ra ngoài thì đóng nhưng không nuốt cú bấm, để vẫn đánh hoặc di chuyển được ngay.
        else if (@event is InputEventMouseButton { Pressed: true } && !GetGlobalRect().HasPoint(GetGlobalMousePosition())) MoreOpen = false;
    }
}
