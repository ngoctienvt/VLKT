using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Ô tài nguyên riêng của nhánh phái, nằm ngay trên thanh hành động (bản gốc: nút Ad[3]/Ad[4] cạnh bảng lệnh, số đè lên icon,
/// JASS punx/Vfl(…, DM0, …)). Nộ Khí / Tụ Khí có thêm thanh chia ô theo tối đa (10 + yếu quyết).
/// Thiếu Lâm Võ Tông: Tụ Khí (Sne, chữ xanh ngọc) · Minh Giáo Thánh Chiến: Nộ Khí (DyD, chữ đỏ) ·
/// Thiếu Lâm Thiền Tông: Thiên Phật Châu + Phá Ma Chú · Dương Môn Cung Kỵ: Bao Tên · Nga My Phật Gia: Xá Lợi Kim Đơn ·
/// Đường Môn Ám Khí: Cơ Quan + Ám Khí · Ngũ Độc Tà Hiệp: Trị Tà Linh · Ngũ Độc Cổ Sư: Cổ Mẫu (chân dung, tên theo hệ, số là độ đói khát như zFP: xanh &gt; 50, vàng &gt; 30, đỏ ≤ 30).
/// </summary>
public partial class SectResourceBar : HBoxContainer
{
    private enum Kind { NoKhi, Item, TaLinh, Co }

    private sealed record Spec(Kind Kind, string Name, string Icon, Color Color, string Desc, string ItemId = "");

    private static readonly Color TuKhiColor = new(0.25f, 0.85f, 0.82f);
    private static readonly Color NoKhiColor = new(1.00f, 0.30f, 0.18f);

    private static readonly Dictionary<string, Spec[]> Specs = new()
    {
        ["thieu_lam:vo_tong"] = new[] { new Spec(Kind.NoKhi, "Tụ Khí", "icons/shop/STIButton_TuKhi.png", TuKhiColor,
            "[Thất Bảo Thần Chiếu Tâm Pháp] Tụ khí phát động các kỹ năng của Thiếu Lâm Võ Tông (La Hán Quyền, Ca Diệp Thối, Vô Ảnh Cước...).") },
        ["minh_giao:thanh_chien"] = new[] { new Spec(Kind.NoKhi, "Nộ Khí", "icons/shop/STIButton_NoKhi.png", NoKhiColor,
            "[Thánh Hỏa Đao Pháp] Nộ khí phát động các kỹ năng của Minh Giáo Thánh Chiến. Mỗi đòn đánh thường +1.") },
        ["thieu_lam:thien_tong"] = new[]
        {
            new Spec(Kind.Item, "Thiên Phật Châu", "icons/shop/STIButton_ThienPhatChau.png", UiColors.GoldBright, "Vật phẩm của phật môn, Thiếu Lâm Thiền Tông chuyên dùng.", "orig_10_thien_phat_chau"),
            new Spec(Kind.Item, "Phá Ma Chú", "icons/shop/STIButton_PhaMaChu.png", UiColors.GoldBright, "Vật phẩm của phật môn, chuyên dùng trừ yêu diệt ma.", "orig_11_pha_ma_chu"),
        },
        ["duong_gia:cung_ky"] = new[] { new Spec(Kind.Item, "Bao Tên", "icons/shop/STIButton_BaoTen.png", UiColors.GoldBright, "Bao tên chứa mũi tên, Dương Môn Cung Kỵ chuyên dùng.", "orig_12_bao_ten") },
        ["nga_my:phat_gia"] = new[] { new Spec(Kind.Item, "Xá Lợi Kim Đơn", "icons/shop/STIButton_XaLoi.png", UiColors.GoldBright, "Cao tăng viên tịch hóa thành xá lợi, Nga My Phật Gia chuyên dùng.", "orig_391_xa_loi_kim_don") },
        ["duong_mon:am_khi"] = new[]
        {
            new Spec(Kind.Item, "Cơ Quan", "icons/shop/STIButton_CoQuan.png", UiColors.GoldBright, "Cơ quan sử dụng để tạo ra cạm bẫy, Đường Môn Ám Khí chuyên dùng.", "orig_13_co_quan"),
            new Spec(Kind.Item, "Ám Khí", "icons/shop/STIButton_AmKhi.png", UiColors.GoldBright, "Vật phẩm cần thiết để phát động kỹ năng Đường Môn.", "orig_14_am_khi"),
        },
        ["ngu_doc:ta_hiep"] = new[] { new Spec(Kind.TaLinh, "Trị Tà Linh", "icons/shop/STIButton_TaLinh.png", new Color(0.70f, 0.55f, 1.0f),
            "Điểm yêu cầu để triệu hồi Cương Thi, tăng lên theo chỉ số thân pháp và cấp kỹ năng Tà Linh Tâm Pháp.") },
        ["ngu_doc:co_su"] = new[] { new Spec(Kind.Co, "Cổ Mẫu", "ui/comau/CoMau_0.png", UiColors.Good, "Cổ Mẫu sinh sản các loại cổ sử dụng thi triển kỹ năng Cổ Sư. Độ đói khát dưới 30 thì không sinh sản.") },
    };

    private string _key = "\0";
    private readonly List<Chip> _chips = new();

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddThemeConstantOverride("separation", 8);
        Visible = false;
    }

    /// <summary>Danh sách nhánh có ô tài nguyên (cho test/ảnh chụp).</summary>
    public static IEnumerable<string> SupportedBranches => Specs.Keys;

    public void Refresh(PlayerSession s)
    {
        var e = s.Entity;
        string key = $"{e.SectId}:{e.Branch}";
        if (key != _key)
        {
            _key = key;
            foreach (var c in _chips) c.QueueFree();
            _chips.Clear();
            if (Specs.TryGetValue(key, out var specs))
                foreach (var sp in specs) { var c = new Chip(sp); AddChild(c); _chips.Add(c); }
            Visible = _chips.Count > 0;
        }
        foreach (var c in _chips) c.Update(s);
    }

    private partial class Chip : PanelContainer
    {
        private readonly Spec _spec;
        private readonly TextureRect _icon = new() { CustomMinimumSize = new Vector2(30, 30), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        private readonly Label _num = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, ThemeTypeVariation = "OutlinedLabel" };
        private readonly Label _name = new() { MouseFilter = MouseFilterEnum.Ignore, ThemeTypeVariation = "OutlinedLabel" };
        private readonly PipBar? _pips;
        private string _tip = "";
        private string _portraitKey = "";

        public Chip(Spec spec)
        {
            _spec = spec;
            MouseFilter = MouseFilterEnum.Stop;
            AddThemeStyleboxOverride("panel", VlktTheme.Flat(new Color(0.03f, 0.08f, 0.09f, 0.82f), new Color(spec.Color, 0.55f), 4, 1, 4, 2));
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 5);
            var iconBox = new Control { CustomMinimumSize = new Vector2(30, 30), MouseFilter = MouseFilterEnum.Ignore };
            _icon.Texture = UiAssets.Load(spec.Icon);
            _icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _num.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            _num.AddThemeFontSizeOverride("font_size", VlktTheme.FontHeader - 2);
            _num.AddThemeColorOverride("font_color", spec.Color);
            iconBox.AddChild(_icon); iconBox.AddChild(_num);
            row.AddChild(iconBox);
            var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
            col.AddThemeConstantOverride("separation", 1);
            _name.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
            _name.AddThemeColorOverride("font_color", UiColors.Text);
            col.AddChild(_name);
            if (spec.Kind == Kind.NoKhi)
            {
                _pips = new PipBar(spec.Color);
                col.AddChild(_pips);
            }
            row.AddChild(col);
            AddChild(row);
            TooltipService.Attach(this, () => _tip);
        }

        public void Update(PlayerSession s)
        {
            var e = s.Entity;
            switch (_spec.Kind)
            {
                case Kind.NoKhi:
                {
                    int max = Math.Max(1, e.MaxNoKhi);
                    _num.Text = e.NoKhi.ToString();
                    _name.Text = $"{_spec.Name}  {e.NoKhi}/{max}";
                    _pips!.Set(e.NoKhi, max);
                    _icon.Modulate = e.NoKhi > 0 ? Colors.White : new Color(1, 1, 1, 0.55f);
                    _tip = $"[b]{_spec.Name}[/b]  [color=#{_spec.Color.ToHtml(false)}]{e.NoKhi}/{max}[/color]\n{_spec.Desc}";
                    break;
                }
                case Kind.Item:
                {
                    int n = s.Inventory.Bag.Where(i => i.ItemId == _spec.ItemId).Sum(i => i.Quantity);
                    SetCount(n, n == 0 ? "\n[color=#ffa633]Hết! Kỹ năng cần vật phẩm này sẽ không thi triển được.[/color]" : "");
                    break;
                }
                case Kind.TaLinh:
                {
                    int n = (int)CuongThiRules.TaLinh(e);
                    SetCount(n, "");
                    break;
                }
                case Kind.Co:
                {
                    // Ad[3] của map gốc (zFP/oSp6e): icon = chân dung Cổ Mẫu, số = độ đói khát "N/30", tooltip = hệ + số cổ.
                    var st = e.CoMau ?? s.Progression.CoMau;
                    if (st == null) { SetCount(0, ""); break; }
                    var (title, portrait) = CoMauRules.Look(st, e.MatTich.UO(2));
                    if (portrait != _portraitKey)
                    {
                        _portraitKey = portrait;
                        _icon.Texture = UiAssets.Ui($"comau/{portrait}.png") ?? UiAssets.Load(_spec.Icon);
                    }
                    int h = st.Hunger;
                    var hc = h > 50 ? new Color(0.5f, 1f, 0f) : h > CoMauRules.MinHungerToBreed ? new Color(1f, 1f, 0f) : new Color(1f, 0f, 0f);
                    _num.Text = h.ToString();
                    _num.AddThemeColorOverride("font_color", hc);
                    _name.Text = title;
                    _icon.Modulate = Colors.White;
                    _tip = $"[b]{title}[/b]  Độ đói khát: [color=#{hc.ToHtml(false)}]{h}/{CoMauRules.MinHungerToBreed}[/color]\n{_spec.Desc}\n\n"
                        + $"{CoMauRules.LineageText(st)}\n\n{CoMauRules.CountsText(st)}";
                    break;
                }
            }
        }

        private void SetCount(int n, string extra)
        {
            _num.Text = n.ToString();
            _name.Text = _spec.Name;
            _icon.Modulate = n > 0 ? Colors.White : new Color(1, 1, 1, 0.45f);
            _num.AddThemeColorOverride("font_color", n > 0 ? _spec.Color : UiColors.Error);
            _tip = $"[b]{_spec.Name}[/b]: {n}\n{_spec.Desc}{extra}";
        }
    }

    /// <summary>Thanh chia ô Nộ Khí: ô đầy sáng màu phái, ô vừa có thêm lóe sáng, đầy hết thì viền nhấp nháy.</summary>
    private partial class PipBar : Control
    {
        private readonly Color _color;
        private int _value, _max = 10;
        private readonly double[] _flash = new double[64];
        private double _time;

        public PipBar(Color color)
        {
            _color = color;
            CustomMinimumSize = new Vector2(150, 10);
            MouseFilter = MouseFilterEnum.Ignore;
        }

        public void Set(int value, int max)
        {
            max = Math.Clamp(max, 1, _flash.Length);
            value = Math.Clamp(value, 0, max);
            for (int i = _value; i < value; i++) _flash[i] = 0.35;
            if (value != _value || max != _max) QueueRedraw();
            _value = value; _max = max;
        }

        public override void _Process(double delta)
        {
            _time += delta;
            bool any = false;
            for (int i = 0; i < _max; i++) if (_flash[i] > 0) { _flash[i] -= delta; any = true; }
            if (any || _value >= _max) QueueRedraw();
        }

        public override void _Draw()
        {
            const float gap = 2f;
            float w = (Size.X - gap * (_max - 1)) / _max;
            for (int i = 0; i < _max; i++)
            {
                var r = new Rect2(i * (w + gap), 0, w, Size.Y);
                DrawRect(r, UiColors.BarBg);
                if (i < _value)
                {
                    var c = _color;
                    if (_flash[i] > 0) c = c.Lerp(Colors.White, (float)(_flash[i] / 0.35) * 0.8f);
                    DrawRect(r, c);
                    DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, r.Size.Y * 0.4f)), new Color(1, 1, 1, 0.22f));
                }
                DrawRect(r, new Color(_color, 0.35f), false, 1f);
            }
            if (_value >= _max)
            {
                float a = 0.45f + 0.35f * Mathf.Sin((float)_time * 6f);
                DrawRect(new Rect2(-1, -1, Size.X + 2, Size.Y + 2), new Color(_color.Lerp(Colors.White, 0.4f), a), false, 1.5f);
            }
        }
    }
}
