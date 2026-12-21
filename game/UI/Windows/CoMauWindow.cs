using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Cổ Mẫu (Ngũ Độc Cổ Sư), theo bảng của map gốc (zFP/z_r/zNJ/zF4): trái là tên Cổ Mẫu, 4 hệ, độ đói khát,
/// chu kỳ sinh sản và số Cổ; phải là 8 ô cho ăn và các vật phẩm trong túi Cổ Mẫu ăn được.
/// </summary>
public partial class CoMauWindow : GameWindow
{
    private readonly MainController _main;
    private Label _title = null!;
    private Label _hunger = null!;
    private Label _info = null!;
    private ItemSlot[] _tray = null!;
    private GridContainer _bagGrid = null!;
    private Button _feedBtn = null!;
    private TextureRect _portrait = null!;
    private readonly List<string> _trayItems = new();

    public CoMauWindow(MainController main)
    {
        _main = main;
        WindowId = "comau"; WindowTitle = "Cổ Mẫu";
        HelpText = "Cổ Mẫu sinh sản các loại Cổ dùng để thi triển kỹ năng Cổ Sư. Bấm vật phẩm trong túi để bỏ vào 8 ô cho ăn, rồi bấm Cho ăn. Mỗi vật phẩm tăng 1 độ đói khát (Trẩm Huyết Liên 12, Tiểu Nhân Sâm Quả 3, Đại Nhân Sâm Quả 5) và đổi các hệ của Cổ Mẫu.";
        SetContentSize(new Vector2(600, 440));
    }

    protected override void Build()
    {
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 10);
        Body.AddChild(split);

        var left = new PanelContainer { ThemeTypeVariation = "InsetPanel", CustomMinimumSize = new Vector2(250, 0) };
        var lv = new VBoxContainer();
        lv.AddThemeConstantOverride("separation", 6);
        _title = ScreenKit.Text("Cổ Mẫu", VlktTheme.FontSmall, UiColors.GoldBright, true, HorizontalAlignment.Center);
        _hunger = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.JadeLight, true, HorizontalAlignment.Center);
        _info = ScreenKit.Text("", VlktTheme.FontTiny, UiColors.TextDim);
        _info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        // zFP: chân dung Cổ Mẫu (VLKT_Data\\CoMau_*.blp, trích bằng tools/extract/src/extract-comau-portraits.mjs).
        _portrait = new TextureRect
        {
            CustomMinimumSize = new Vector2(96, 96), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        };
        lv.AddChild(_portrait);
        lv.AddChild(_title); lv.AddChild(_hunger); lv.AddChild(_info);
        left.AddChild(lv);
        split.AddChild(left);

        var right = new PanelContainer { ThemeTypeVariation = "InsetPanel", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var rv = new VBoxContainer();
        rv.AddThemeConstantOverride("separation", 6);
        rv.AddChild(ScreenKit.Text("Cho Cổ Mẫu ăn", VlktTheme.FontSmall, UiColors.GoldBright, true, HorizontalAlignment.Center));
        var trayGrid = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        trayGrid.AddThemeConstantOverride("h_separation", 6);
        trayGrid.AddThemeConstantOverride("v_separation", 6);
        _tray = new ItemSlot[CoMauRules.FeedSlots];
        for (int i = 0; i < _tray.Length; i++)
        {
            int idx = i;
            _tray[i] = new ItemSlot(46);
            _tray[i].LeftClicked = () => { if (idx < _trayItems.Count) { _trayItems.RemoveAt(idx); Refresh(); } };
            _tray[i].RightClicked = _tray[i].LeftClicked;
            _tray[i].CanDrop = d => d.Source == "bag";
            _tray[i].Dropped = d => AddFromInstance(d.Key);
            trayGrid.AddChild(_tray[i]);
        }
        rv.AddChild(trayGrid);
        _feedBtn = new Button { Text = "Cho ăn", CustomMinimumSize = new Vector2(0, 28), FocusMode = Control.FocusModeEnum.None };
        _feedBtn.Pressed += Feed;
        rv.AddChild(_feedBtn);
        rv.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.4f), CustomMinimumSize = new Vector2(0, 1) });
        rv.AddChild(ScreenKit.Text("Vật phẩm ăn được trong túi", VlktTheme.FontTiny, UiColors.Accent, true, HorizontalAlignment.Center));
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _bagGrid = new GridContainer { Columns = 6 };
        _bagGrid.AddThemeConstantOverride("h_separation", 4);
        _bagGrid.AddThemeConstantOverride("v_separation", 4);
        scroll.AddChild(_bagGrid);
        rv.AddChild(scroll);
        right.AddChild(rv);
        split.AddChild(right);
    }

    private bool CanFeed(string itemId) => _main.Net.JassIndexOfItem(itemId) is { } j && CoMauRules.CanFeed(j);

    private void AddFromInstance(string instanceId)
    {
        var inst = _main.Net.LocalSession?.Inventory.Bag.FirstOrDefault(i => i.InstanceId == instanceId);
        if (inst != null) AddItem(inst.ItemId);
    }

    private void AddItem(string itemId)
    {
        var s = _main.Net.LocalSession;
        if (s == null || _trayItems.Count >= CoMauRules.FeedSlots || !CanFeed(itemId)) return;
        if (_trayItems.Count(x => x == itemId) >= s.Inventory.CountOf(itemId)) return;
        _trayItems.Add(itemId);
        Refresh();
    }

    private void Feed()
    {
        if (_trayItems.Count == 0) return;
        _main.Net.DoUiAction("comau_feed", string.Join(",", _trayItems));
        _trayItems.Clear();
        Refresh();
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _title == null) return;
        var st = s.Progression.CoMau;
        bool uo2 = s.Entity.MatTich.UO(2);
        var (title, portrait) = CoMauRules.Look(st, uo2);
        _title.Text = title;
        _portrait.Texture = UiAssets.Ui($"comau/{portrait}.png");
        _portrait.Visible = _portrait.Texture != null;
        _hunger.Text = $"Độ đói khát: {st.Hunger}/100";
        string breed = CoMauRules.IntervalFor(s.Entity, _main.Content.Skills) is { } interval
            ? CoMauRules.BreedLine(st, interval, uo2)
            : "Học Dưỡng Cổ Bí Thuật để Cổ Mẫu sinh sản.";
        if (st.Hunger < CoMauRules.MinHungerToBreed) breed += "\nĐộ đói khát thấp hơn 30, Cổ Mẫu không sinh sản!";
        _info.Text = $"{CoMauRules.LineageText(st)}\n\n{breed}\n\n{CoMauRules.CountsText(st)}";

        // Bỏ các ô cho ăn đã vượt số còn trong túi (đã dùng/bán ở chỗ khác).
        foreach (var id in _trayItems.Distinct().ToList())
            while (_trayItems.Count(x => x == id) > s.Inventory.CountOf(id)) _trayItems.RemoveAt(_trayItems.LastIndexOf(id));
        for (int i = 0; i < _tray.Length; i++)
        {
            if (i < _trayItems.Count && _main.Content.Items.TryGetValue(_trayItems[i], out var def))
            {
                var icon = string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
                _tray[i].SetContent(icon, def.Name[..1], UiColors.ForRarity(def.Rarity));
                string name = def.Name;
                _tray[i].TooltipProvider = () => $"[b]{name}[/b]\n[color=#9fb5b0]Bấm để bỏ ra.[/color]";
            }
            else
            {
                _tray[i].SetEmpty();
                _tray[i].TooltipProvider = () => "[color=#9fb5b0]Ô cho ăn trống. Bấm vật phẩm bên dưới hoặc kéo từ túi vào.[/color]";
            }
        }
        _feedBtn.Disabled = _trayItems.Count == 0;

        foreach (var c in _bagGrid.GetChildren()) c.QueueFree();
        foreach (var g in s.Inventory.Bag.Where(i => CanFeed(i.ItemId)).GroupBy(i => i.ItemId))
        {
            if (!_main.Content.Items.TryGetValue(g.Key, out var def)) continue;
            int have = g.Sum(i => i.Quantity) - _trayItems.Count(x => x == g.Key);
            var slot = new ItemSlot(42);
            var icon = string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
            slot.SetContent(icon, def.Name[..1], UiColors.ForRarity(def.Rarity), have, 0, have <= 0);
            string id = g.Key, tip = FeedTip(def);
            slot.TooltipProvider = () => tip;
            slot.LeftClicked = () => AddItem(id);
            _bagGrid.AddChild(slot);
        }
    }

    private string FeedTip(ItemDefinition def)
    {
        if (_main.Net.JassIndexOfItem(def.Id) is not { } j || !CoMauData.Feed.TryGetValue(j, out var d)) return def.Name;
        var parts = new List<string>();
        void P(string n, int v) { if (v != 0) parts.Add($"{n} {(v > 0 ? "+" : "")}{v}"); }
        P("Độc hệ", d.Doc); P("Huyết hệ", d.Huyet); P("Linh hệ", d.Linh); P("Sa hệ", d.Sa);
        parts.Add($"Độ đói khát +{CoMauRules.HungerGain(j)}");
        return $"[b]{def.Name}[/b]\n[color=#9fb5b0]{string.Join(", ", parts)}\nBấm để bỏ vào ô cho ăn.[/color]";
    }
}
