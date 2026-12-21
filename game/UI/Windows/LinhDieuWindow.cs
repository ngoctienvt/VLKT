using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Linh Điêu (Thúy Yên Linh Nữ), theo bảng thông tin của map gốc (zw4): tên theo ngũ hành và bậc, độ đói khát,
/// linh tính, cấp, ngũ hành, phần công kích cộng thêm; bên dưới là Mật Quả và quả ngũ hành trong túi (bấm để dùng).
/// </summary>
public partial class LinhDieuWindow : GameWindow
{
    private readonly MainController _main;
    private Label _title = null!;
    private Label _info = null!;
    private GridContainer _bagGrid = null!;

    public LinhDieuWindow(MainController main)
    {
        _main = main;
        WindowId = "linhdieu"; WindowTitle = "Linh Điêu";
        HelpText = "Linh Điêu cộng thêm công kích nội công và độc sát cho chiêu thức (cấp×30 + linh tính×200) khi độ đói khát còn trên 0. Độ đói khát giảm 1 mỗi 3 phút. Mật Quả cấp 1–5 tăng 20 độ đói khát và tăng 1 cấp khi cấp Linh Điêu nằm trong khoảng của Mật Quả đó (cấp 1: tới 20, cấp 2: 21–40, cấp 3: 41–60, cấp 4: 61–80, cấp 5: 81–99). Quả ngũ hành tăng 20 độ đói khát và đổi ngũ hành sát thương của chiêu Linh Điêu.";
        SetContentSize(new Vector2(380, 380));
    }

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 6);
        _title = ScreenKit.Text("Linh Điêu", VlktTheme.FontSmall, UiColors.GoldBright, true, HorizontalAlignment.Center);
        _info = ScreenKit.Text("", VlktTheme.FontTiny, UiColors.TextDim);
        _info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        v.AddChild(_title); v.AddChild(_info);
        v.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.4f), CustomMinimumSize = new Vector2(0, 1) });
        v.AddChild(ScreenKit.Text("Mật Quả và quả ngũ hành trong túi", VlktTheme.FontTiny, UiColors.Accent, true, HorizontalAlignment.Center));
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _bagGrid = new GridContainer { Columns = 7 };
        _bagGrid.AddThemeConstantOverride("h_separation", 4);
        _bagGrid.AddThemeConstantOverride("v_separation", 4);
        scroll.AddChild(_bagGrid);
        v.AddChild(scroll);
        Body.AddChild(v);
    }

    private bool CanFeed(string itemId) => _main.Net.JassIndexOfItem(itemId) is { } j && LinhDieuRules.CanFeed(j);

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _title == null) return;
        var st = s.Progression.LinhDieu;
        _title.Text = LinhDieuRules.Title(st);
        _info.Text = LinhDieuRules.InfoText(st) + (st.Hunger <= 0 ? "\n\nLinh Điêu đang đói, không cộng thêm công kích!" : "");
        foreach (var c in _bagGrid.GetChildren()) c.QueueFree();
        foreach (var g in s.Inventory.Bag.Where(i => CanFeed(i.ItemId)).GroupBy(i => i.ItemId))
        {
            if (!_main.Content.Items.TryGetValue(g.Key, out var def)) continue;
            var inst = g.First();
            var slot = new ItemSlot(42);
            var icon = string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
            slot.SetContent(icon, def.Name[..1], UiColors.ForRarity(def.Rarity), g.Sum(i => i.Quantity), 0, false);
            string name = def.Name, instanceId = inst.InstanceId;
            slot.TooltipProvider = () => $"[b]{name}[/b]\n[color=#9fb5b0]Bấm để cho Linh Điêu dùng.[/color]";
            slot.LeftClicked = () => _main.Net.DoUiAction("use", instanceId);
            _bagGrid.AddChild(slot);
        }
    }
}
