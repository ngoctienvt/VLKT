using System.Collections.Generic;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Tiến Cấp: Chuyển Sinh, Hoá Cảnh và Kim Xà, mỗi mục một tab có điều kiện và nút hành động rõ ràng.</summary>
public partial class ProgressionWindow : GameWindow
{
    private static readonly (ChuyenSinhPath path, string name)[] Paths =
    {
        (ChuyenSinhPath.Long, "Long Tử"),
        (ChuyenSinhPath.Phung, "Phụng Tử"),
        (ChuyenSinhPath.Ho, "Hổ Tử"),
        (ChuyenSinhPath.Quy, "Ưng Tử"),
    };

    private readonly MainController _main;
    private readonly TabContainer _tabs = new();
    private readonly VBoxContainer _cs = new(), _hc = new(), _kx = new();

    public ProgressionWindow(MainController main)
    {
        _main = main;
        WindowId = "progression"; WindowTitle = "Tiến Cấp";
        HelpText = "Chuyển Sinh: về cấp 40 nhưng mạnh hơn vĩnh viễn. Hoá Cảnh: ở cấp 100, mỗi 100 kinh nghiệm nhận được thành 1 kinh nghiệm Hoá Cảnh. Mỗi lần Chuyển Sinh nhận điểm Kinh Mạch, dùng ở bảng Kinh Mạch.";
        SetContentSize(new Vector2(600, 560));
    }

    protected override void Build()
    {
        foreach (var (box, name) in new[] { (_cs, "Chuyển Sinh"), (_hc, "Hoá Cảnh"), (_kx, "Kim Xà") })
        {
            var sc = new ScrollContainer { Name = name, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            box.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            box.AddThemeConstantOverride("separation", 8);
            sc.AddChild(box);
            _tabs.AddChild(sc);
        }
        Body.AddChild(_tabs);
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _cs == null) return;
        foreach (var b in new[] { _cs, _hc, _kx })
            foreach (var c in b.GetChildren()) { b.RemoveChild(c); c.QueueFree(); }
        var p = s.Progression;
        BuildChuyenSinh(s, p); BuildHoaCanh(s, p); BuildKimXa(p);
    }

    private static Label Line(string t, Color? c = null) => ScreenKit.Text(t, VlktTheme.FontBody, c ?? UiColors.Text, false);

    private void BuildChuyenSinh(PlayerSession s, ProgressionState p)
    {
        _cs.AddChild(Line($"Chuyển Sinh hiện tại: {p.ChuyenSinh}/12", UiColors.Accent));
        _cs.AddChild(Line(p.CsPath == ChuyenSinhPath.None ? "Chưa chọn nhánh." : $"Nhánh: {PathName(p.CsPath)}"));
        bool can = s.Entity.Level >= 100 && p.ChuyenSinh < 12;
        _cs.AddChild(Line(s.Entity.Level >= 100 ? "Bạn đủ điều kiện (cấp 100)." : $"Cần đạt cấp 100 (hiện {s.Entity.Level}).", s.Entity.Level >= 100 ? UiColors.Good : UiColors.Error));
        if (p.CsPath == ChuyenSinhPath.None)
        {
            _cs.AddChild(Line("Chọn nhánh Chuyển Sinh (chỉ chọn một lần, ghi nhớ cho các lần sau):"));
            foreach (var (path, name) in Paths) _cs.AddChild(PathButton(path.ToString(), name, Core.Wiki.WikiBuilder.RebirthBonus(path, p.ChuyenSinh + 1), can));
        }
        else _cs.AddChild(PathButton(p.CsPath.ToString(), $"Chuyển Sinh lên {p.ChuyenSinh + 1}", "Về cấp 40, nhận thêm 8 điểm Kinh Mạch và chỉ số vĩnh viễn.", can));
    }

    private Control PathButton(string code, string name, string desc, bool can)
    {
        var b = new Button { Text = $"{name} — {desc}", Disabled = !can, FocusMode = Control.FocusModeEnum.None, Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        b.Pressed += () => ConfirmDialog.Ask("Chuyển Sinh sẽ đưa bạn về cấp 40 (giữ lại sức mạnh vĩnh viễn). Tiếp tục?", () => CallDeferred(nameof(DoChuyenSinhDeferred), code), "Chuyển Sinh");
        return b;
    }

    private void DoChuyenSinhDeferred(string code) => _main.Net.DoUiAction("chuyensinh", code);

    public static string PathName(ChuyenSinhPath p) => System.Array.Find(Paths, x => x.path == p).name ?? "Chưa chọn";

    private void BuildHoaCanh(PlayerSession s, ProgressionState p)
    {
        _hc.AddChild(Line($"Hoá Cảnh cấp {p.HoaCanhLevel}/6 — mạch {p.HoaCanhMeridian}/10", UiColors.Accent));
        long need = 5000L * (p.HoaCanhLevel + 1);
        var bar = new HudBar(20) { Fill = UiColors.Exp, Animate = false };
        bar.Set(System.Math.Min(p.HoaCanhExp, need), need, $"{UiTextFormatter.Number(p.HoaCanhExp)} / {UiTextFormatter.Number(need)}");
        _hc.AddChild(bar);
        _hc.AddChild(Line("Kinh nghiệm vượt cấp 100 được cộng vào đây.", UiColors.TextDim));
        bool maxed = p.HoaCanhLevel >= 6;
        bool needsPill = p.HoaCanhMeridian >= 10;
        var b = new Button { Text = maxed ? "Đã đạt tối đa" : needsPill ? "Dùng Hồi Tiên Đơn trong túi" : "Đột phá", Disabled = maxed || needsPill || p.HoaCanhExp < need || s.Entity.Level < 100, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += () => _main.Net.DoUiAction("hoacanh");
        _hc.AddChild(b);
    }

    private void BuildKimXa(ProgressionState p)
    {
        _kx.AddChild(Line($"Kim Xà cấp {p.KimXaTier}/9", UiColors.Accent));
        string[] labels = { "Áo choàng", "Huy chương", "Giày" };
        for (int i = 0; i < 3; i++)
        {
            var piece = p.KimXa[i];
            _kx.AddChild(Line($"{labels[i]}: {piece.Label} · Cấp {piece.Tier}/9 · +{piece.Enhance}/15", UiColors.Text));
        }
        _kx.AddChild(Line("Gặp Mạc Tam ở Đại Lý. Ba món cùng hệ kích hoạt thưởng theo cấp thấp nhất.", UiColors.TextDim));
    }
}
