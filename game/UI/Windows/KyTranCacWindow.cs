using System;
using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Kỳ Trân Các: mua vật phẩm hỗ trợ bằng Huân Chương Anh Hùng, không dùng tiền thật.</summary>
public partial class KyTranCacWindow : GameWindow
{
    private readonly MainController _main;
    private readonly List<(KyTranItem Item, Label State, Button Buy)> _rows = new();
    private Label _summary = null!, _active = null!;
    private Button _claim = null!;
    private double _tick;

    public KyTranCacWindow(MainController main)
    {
        _main = main;
        WindowId = "kytrancac"; WindowTitle = "Kỳ Trân Các";
        HelpText = "Mỗi 100 Hoạt Bát được 1 Huân Chương Anh Hùng. Nhận ngay tại đây hoặc ở Hoàn Nhan Y Y (Phượng Tường). Từ Lịch Duyệt cấp 5, một số mốc Hoạt Bát còn thưởng thêm huân chương. " + HoatBatRules.MedalSources;
        SetContentSize(new Vector2(600, 560));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        Body.AddChild(root);
        _summary = ScreenKit.Text("", VlktTheme.FontHeader, UiColors.GoldBright, true);
        var header = new HBoxContainer();
        _summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        header.AddChild(_summary);
        _claim = ScreenKit.Small("Nhận huân chương", () => _main.Net.DoUiAction("direct_upgrade", "", "", 134), 165);
        header.AddChild(_claim);
        root.AddChild(header);
        root.AddChild(Wrapped(HoatBatRules.MedalSources, UiColors.TextDim));
        _active = Wrapped("", UiColors.Good);
        root.AddChild(_active);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 5);
        scroll.AddChild(list);
        root.AddChild(scroll);
        foreach (var item in KyTranCacRules.Items) BuildRow(list, item);
    }

    private static Label Wrapped(string text, Color color)
    {
        var l = ScreenKit.Text(text, VlktTheme.FontSmall, color);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return l;
    }

    private void BuildRow(VBoxContainer list, KyTranItem item)
    {
        var card = ScreenKit.Card(null, 6);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new TextureRect
        {
            Texture = UiAssets.Load($"icons/cosmetics/kytrancac_vatpham{item.Id}.png"), CustomMinimumSize = new Vector2(44, 44),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        });
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        text.AddThemeConstantOverride("separation", 1);
        text.AddChild(ScreenKit.Text(item.Name, VlktTheme.FontSmall, UiColors.GoldBright));
        text.AddChild(Wrapped(item.Effect + (item.MaxBuys > 0 ? $". Mỗi nhân vật mua tối đa {item.MaxBuys} lần." : "."), UiColors.Text));
        var state = Wrapped("", UiColors.TextDim);
        text.AddChild(state);
        row.AddChild(text);
        var buy = ScreenKit.Small($"{item.Medals} huân chương", () => Ask(item), 130);
        buy.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(buy);
        card.AddChild(row);
        list.AddChild(card);
        _rows.Add((item, state, buy));
    }

    private void Ask(KyTranItem item) => ConfirmDialog.Ask($"Đổi {item.Name} với {item.Medals} Huân Chương Anh Hùng?",
        () => _main.Net.DoUiAction("ky_tran_cac", "", "", item.Id), "Đổi");

    public override void Refresh()
    {
        var p = _main.Net.LocalSession?.Progression;
        if (p == null || _summary == null) return;
        _summary.Text = $"{UiTextFormatter.Number(p.HeroMedals)} Huân Chương Anh Hùng";
        _claim.Disabled = p.HeroMedalsPending == 0;
        _claim.Text = p.HeroMedalsPending > 0
            ? $"Nhận {UiTextFormatter.Number(p.HeroMedalsPending)} huân chương"
            : $"Cần thêm {100 - p.HoatBat % 100} Hoạt Bát";
        _active.Text = $"Tiến độ nhiệm vụ {p.Repeatable.HeroMedalQuestProgress}/{HoatBatRules.QuestsPerMedal}  ·  Hoạt Bát {p.HoatBat % 100}/100" + ActiveText(p);

        foreach (var (item, state, buy) in _rows)
        {
            string why = KyTranCacRules.Blocker(p, item.Id, DateTimeOffset.UtcNow);
            state.Text = why;
            state.Visible = why.Length > 0;
            buy.Disabled = why.Length > 0;
        }
    }

    private static string ActiveText(ProgressionState p)
    {
        var l = new List<string>();
        if (p.KyTran.TuLuyenSeconds > 0) l.Add($"Tu Luyện Đơn còn {Math.Ceiling(p.KyTran.TuLuyenSeconds / 60.0):0} phút");
        if (KyTranCacRules.GatherBonus(p) is > 0 and var gather) l.Add($"thu thập {gather}% thêm 1 nguyên liệu");
        if (p.KyTran.LenhKy) l.Add("Lệnh Kỳ Bang Hội");
        return l.Count == 0 ? "" : "\nĐang có hiệu lực: " + string.Join(", ", l) + ".";
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!Visible || (_tick += delta) < .5) return;
        _tick = 0;
        Refresh();
    }
}
