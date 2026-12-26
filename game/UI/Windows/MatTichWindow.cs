using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

public partial class MatTichWindow : GameWindow
{
    private readonly MainController _main;
    private readonly ItemSlot _skill = new(54) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly ItemSlot _book = new(56);
    private readonly ItemSlot[] _catalog = new ItemSlot[12];
    private readonly (ItemSlot Icon, Label Name, Label Effect)[] _sockets = new (ItemSlot, Label, Label)[YeuQuyetRules.SlotCountMax];
    private readonly ProgressBar _bar = new() { MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new(0, 10) };
    private readonly Button _train = new();
    private readonly Label _tier = Heading();
    private readonly Label _level = ScreenKit.Dim("");
    private readonly Label _hint = ScreenKit.Dim("");
    private readonly Label _owned = Heading();
    private readonly Label _skillName = Heading();
    private readonly Label _skillInfo = ScreenKit.Dim("");
    private readonly Label _stats = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Good);
    private readonly Label _used = Heading();

    public MatTichWindow(MainController main)
    {
        _main = main;
        WindowId = "mattich"; WindowTitle = "Mật Tịch";
        HelpText = "Mỗi 10 cấp Sơ Cấp tăng một cấp kỹ năng, mỗi 20 cấp mở một ô khảm. Nhận Yếu Quyết từ nhiệm vụ Sư Môn. Bấm trái để khảm hoặc tháo. Tháo trước khi bấm phải để nâng cấp.";
        SetContentSize(new Vector2(744, 500));
    }

    private static Label Heading() => ScreenKit.Text("", VlktTheme.FontBody, UiColors.GoldBright, true);

    private static VBoxContainer Card(Control parent, int width)
    {
        var panel = new PanelContainer { ThemeTypeVariation = "InsetPanel", CustomMinimumSize = new(width, 0) };
        if (width == 0) panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        parent.AddChild(panel);
        // Isolate wrapped labels from GameWindow's grow-only minimum size.
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        panel.AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(column);
        return column;
    }

    private static void Row(Control parent, ItemSlot icon, Label title, Label detail)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.SlotBg, UiColors.JadeDark, 3, 1, 8, 6));
        parent.AddChild(panel);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 10);
        panel.AddChild(line);
        icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(icon);
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        text.AddThemeConstantOverride("separation", 2);
        line.AddChild(text);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.AddChild(title);
        text.AddChild(detail);
    }

    protected override void Build()
    {
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 10);
        Body.AddChild(split);
        var left = Card(split, 292);
        Row(left, _book, _tier, _level);
        VlktTheme.StyleBar(_bar, UiColors.JadeLight);
        left.AddChild(_bar);
        _train.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        _train.Pressed += OnMatTichAction;
        left.AddChild(_train);
        left.AddChild(_hint);
        var jianghu = new Button { Text = "Mật Tịch Giang Hồ" };
        jianghu.Pressed += () => _main.Ui.Windows.Open("jianghu");
        left.AddChild(jianghu);
        left.AddChild(new HSeparator());
        left.AddChild(_owned);
        var grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 6);
        left.AddChild(grid);
        for (int i = 0; i < _catalog.Length; i++)
        {
            int index = i + 1;
            var slot = _catalog[i] = new ItemSlot(52);
            slot.LeftClicked = () => _main.Net.DoUiAction("yeuquyet_toggle", "", "", index);
            slot.RightClicked = () => _main.Net.DoUiAction("yeuquyet_upgrade", "", "", index);
            slot.TooltipProvider = () => YeuQuyetTooltip(index);
            grid.AddChild(slot);
        }
        left.AddChild(ScreenKit.Dim("Trái để khảm hoặc tháo · Phải để nâng cấp", VlktTheme.FontTiny));

        var right = Card(split, 0);
        Row(right, _skill, _skillName, _skillInfo);
        _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        right.AddChild(_stats);
        right.AddChild(new HSeparator());
        right.AddChild(_used);
        for (int i = 0; i < _sockets.Length; i++)
        {
            var icon = new ItemSlot(40);
            var name = ScreenKit.Text("", VlktTheme.FontSmall);
            var effect = ScreenKit.Dim("", VlktTheme.FontTiny);
            Row(right, icon, name, effect);
            _sockets[i] = (icon, name, effect);
        }
    }

    private void OnMatTichAction()
    {
        var s = _main.Net.LocalSession;
        if (s == null) return;
        var p = s.Progression;
        if (p.MatTichTier == 1 && p.MatTichLevel >= MatTichRules.MaxLevel) _main.Net.DoUiAction("mattich_breakthrough");
        else if (TuChan(s) is { } stack) _main.Net.DoUiAction("use", stack.InstanceId);
    }

    private string? RuntimeId(int mapItem) => _main.Content.Sandbox?.Links.FirstOrDefault(l => l.ItemId == mapItem)?.RuntimeId;

    private ItemInstance? TuChan(PlayerSession s) =>
        RuntimeId(MatTichRules.TuChanItem) is { } id ? s.Inventory.Bag.FirstOrDefault(i => i.ItemId == id && i.Quantity > 0) : null;

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || !_book.IsInsideTree()) return;
        var p = s.Progression;
        int level = p.MatTichLevel;
        bool advanced = p.MatTichTier >= 2;
        _tier.Text = advanced ? "Mật Tịch Cao Cấp" : p.MatTichTier == 1 ? "Mật Tịch Sơ Cấp" : "Chưa nhận Mật Tịch";
        _bar.Value = level;
        _level.Text = p.MatTichTier == 0 ? "Mật Tịch môn phái" : $"Cấp {level}/100  ·  Tầng {level / 10}/10";
        _train.Disabled = false;
        int open = YeuQuyetRules.Tier(p);
        _hint.Text = open < _sockets.Length ? $"Cấp {(open + 1) * 20} mở ô khảm thứ {open + 1}." : "Đã mở đủ 5 ô khảm.";
        if (p.MatTichTier == 0)
        {
            _train.Text = "Chưa nhận Mật Tịch";
            _train.Disabled = true;
            _hint.Text = $"Nhận khi lĩnh thưởng mốc quà 50 của Sư Môn ({SuMonRules.QuestsUntil(new(), 50)} nhiệm vụ).";
        }
        else if (level < 100)
        {
            int books = RuntimeId(MatTichRules.TuChanItem) is { } id ? s.Inventory.CountOf(id) : 0;
            _train.Text = $"Dùng Tu Chân Yếu Quyết  ·  có {books}";
            _train.Disabled = books == 0;
            if (books == 0) _hint.Text = "Lên cấp bằng Tu Chân Yếu Quyết hoặc Nhân Sâm Quả.";
        }
        else if (!advanced)
        {
            _train.Text = "Đột phá Cao Cấp  ·  500 vàng";
            string missing = MatTichRules.MissingForBreakthrough(p, s.Inventory, RuntimeId(MatTichRules.BreakthroughItem) ?? "");
            _hint.Text = missing.Length > 0 ? missing : "Tốn 500 vàng và 1 Thiên Tàng Quyển.";
            _train.Disabled = missing.Length > 0;
        }
        else
        {
            _train.Text = "Đã tu luyện tối đa";
            _train.Disabled = true;
        }

        _book.RightClicked = null;
        _book.TooltipProvider = () => "Sách trang bị: trống. Chuột phải vào sách trong Hành Trang để trang bị.";
        _book.SetContent(UiAssets.Load(CharacterWindow.MatTichIcon(s)), "MT", UiColors.Jade, dimmed: p.MatTichTier == 0);
        var bonuses = p.GetProgressionModifiers(s.Entity.SectId, s.Entity.Branch).Where(m => m.Source == "mattich");
        _stats.Text = FormatStats(bonuses);
        if (s.Inventory.Equipped.TryGetValue(EquipSlot.Book, out var book) && _main.Content.Items.TryGetValue(book.ItemId, out var def))
        {
            _book.SetContent(UiAssets.Load(def.IconPath) ?? UiAssets.Load(CharacterWindow.MatTichIcon(s)), "MT", UiColors.ForRarity(def.Rarity), 0, book.EnhanceLevel);
            _book.TooltipProvider = () => ItemTooltip.Build(book, s, _main.Content) + "\nChuột phải để tháo sách";
            _book.RightClicked = () => _main.Net.DoUiAction("unequip", EquipSlot.Book.ToString());
            _stats.Text += $"\n{def.Name}  {FormatStats(def.BaseModifiers)}";
        }
        _stats.Visible = _stats.Text.Length > 0;
        RefreshSkill(s);
        RefreshYeuQuyet(s);
    }

    private static string FormatStats(IEnumerable<StatModifier> stats) => string.Join("   ·   ",
        stats.Select(m => $"{StatLabels.Name(m.Stat)} {StatLabels.Delta(m.Stat, m.Value, m.IsPercent)}"));

    private void RefreshSkill(PlayerSession s)
    {
        SkillDefinition? mtSkill = null;
        if (_main.Content.Sects.TryGetValue(s.Entity.SectId, out var sectDef))
        {
            var br = sectDef.Branches.FirstOrDefault(b => b.Id == s.Entity.Branch) ?? sectDef.Branches.FirstOrDefault();
            var mtId = br?.SkillIds.FirstOrDefault(id => _main.Content.Skills.TryGetValue(id, out var sk) && sk.IsMatTich);
            if (mtId != null) mtSkill = _main.Content.Skills[mtId];
        }

        _skill.DragData = null;
        _skill.TooltipProvider = null;
        _skill.SetLocked(false);
        if (mtSkill == null)
        {
            _skill.SetEmpty();
            _skillName.Text = "Kỹ năng Mật Tịch";
            _skillInfo.Text = "Nhánh hiện tại chưa có kỹ năng Mật Tịch.";
            return;
        }
        int level = s.Entity.SkillLevels.GetValueOrDefault(mtSkill.Id);
        var icon = UiAssets.Load(mtSkill.IconPath);
        _skill.SetContent(icon, "MT", UiColors.GoldBright);
        _skill.SetLocked(level == 0);
        _skillName.Text = $"{mtSkill.Name}  ·  {level}/{mtSkill.MaxLevel}";
        _skillInfo.Text = level == 0 ? "Mật Tịch đạt cấp 10 hoặc trang bị sách thì học được." : "Kỹ năng bị động";
        if (level > 0 && !mtSkill.IsPassive)
        {
            _skill.DragData = new SlotDragData { Source = "skill", Key = mtSkill.Id, Icon = icon };
            _skillInfo.Text = $"Hồi {mtSkill.CooldownFor(s.Entity):0.#} giây  ·  {mtSkill.ManaAtLevel(level):0} nội lực\nKéo biểu tượng vào thanh hành động.";
        }
        _skill.TooltipWidth = SkillTooltip.Width;
        _skill.TooltipProvider = () => SkillTooltip.Build(mtSkill, level, s.Entity, _main.Hud.NewHud?.Actions.HotkeyFor(mtSkill.Id), _skillInfo.Text);
    }

    private static int B2Of(PlayerSession s) => KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch);

    private void RefreshYeuQuyet(PlayerSession s)
    {
        var p = s.Progression;
        int open = YeuQuyetRules.Tier(p), b2 = B2Of(s);
        var slots = YeuQuyetRules.Slots(p);
        _used.Text = $"Đã khảm  {slots.Take(open).Count(x => x != 0)}/{open} ô";
        _owned.Text = $"Yếu Quyết  ·  Sở hữu {p.Repeatable.YeuQuyet.Count}/12";
        for (int i = 0; i < _catalog.Length; i++)
        {
            int idx = i + 1;
            var slot = _catalog[i];
            bool owned = YeuQuyetRules.Owns(p, idx);
            int position = System.Array.IndexOf(slots, idx, 0, open);
            slot.SetContent(Icon(p, idx), idx.ToString(), position >= 0 ? UiColors.GoldBright : UiColors.JadeDark);
            slot.SetLocked(!owned);
            slot.SetSelected(position >= 0);
            slot.SetHotkey(position >= 0 ? (position + 1).ToString() : "");
        }
        for (int i = 0; i < _sockets.Length; i++)
        {
            var (icon, title, detail) = _sockets[i];
            int idx = i < open ? slots[i] : 0;
            icon.SetLocked(i >= open);
            icon.LeftClicked = null;
            icon.TooltipProvider = null;
            if (idx == 0)
            {
                icon.SetContent(null, (i + 1).ToString(), UiColors.JadeDark);
                title.Text = i < open ? "Ô trống" : $"Mở ở cấp {(i + 1) * 20}";
                title.AddThemeColorOverride("font_color", UiColors.TextDim);
                detail.Visible = false;
                continue;
            }
            var row = YeuQuyetRules.Row(b2, idx);
            icon.SetContent(Icon(p, idx), idx.ToString(), UiColors.GoldBright);
            icon.LeftClicked = () => _main.Net.DoUiAction("yeuquyet_toggle", "", "", idx);
            icon.TooltipProvider = () => YeuQuyetTooltip(idx);
            title.Text = $"{i + 1}. {row?.Name ?? $"Yếu Quyết {idx}"}{(YeuQuyetRules.IsCaoCap(p, idx) ? " · Cao Cấp" : "")}";
            title.AddThemeColorOverride("font_color", UiColors.JadeLight);
            detail.Visible = row != null;
            detail.Text = row == null ? "" : row.Effect(open)
                + (YeuQuyetRules.IsCaoCap(p, idx) ? $"\nCao Cấp: {CaoCapText(row, YeuQuyetRules.CaoCapTier(p))}" : "");
        }
    }

    /// <summary>z_L: dưới cấp 20 phần Cao Cấp chưa có trị số.</summary>
    private static string CaoCapText(YeuQuyetRow row, int tier) => tier > 0 || YeuQuyetRules.IsInert(row.B2, row.Index, true) ? row.CaoCapEffect(tier) : "có tác dụng từ Mật Tịch Cao Cấp cấp 20";

    // The last scroll only has the _2 texture in the extracted set.
    private static Texture2D? Icon(ProgressionState p, int idx) =>
        UiAssets.Load($"icons/shop/war3mapImported_BTNyq{idx + 1}{(idx == 12 || YeuQuyetRules.IsCaoCap(p, idx) ? "_2" : "")}.png")
        ?? UiAssets.Load($"icons/shop/war3mapImported_BTNyq{idx + 1}_2.png");

    private string YeuQuyetTooltip(int idx)
    {
        var s = _main.Net.LocalSession;
        if (s == null) return "";
        var p = s.Progression;
        int b2 = B2Of(s);
        var row = YeuQuyetRules.Row(b2, idx);
        if (row == null) return $"[b]Yếu Quyết #{idx}[/b]";
        bool owned = YeuQuyetRules.Owns(p, idx), cc = YeuQuyetRules.IsCaoCap(p, idx), on = YeuQuyetRules.IsEquipped(p, idx);
        int c2 = YeuQuyetRules.Tier(p);
        var sb = new System.Text.StringBuilder();
        sb.Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{row.Name}{(cc ? " - Cao Cấp" : "")}[/color][/b]  [color=#9fb5b0](ô kỹ năng {row.SkillSlot})[/color]\n");
        int max = YeuQuyetRules.SlotCountMax, shown = System.Math.Max(1, c2);   // chưa mở ô nào: xem trước trị số ở 1 ô
        sb.Append($"[color=#9fb5b0]Thông số khi mở {shown}/{max} ô khảm{(c2 == 0 ? " (xem trước)" : "")}[/color]\n");
        int ccTier = YeuQuyetRules.CaoCapTier(p);
        sb.Append($"{row.Effect(shown)}\n");
        sb.Append($"[color=#{UiColors.Hex(cc ? UiColors.Good : UiColors.TextDim)}]Cao Cấp{(cc ? "" : " (chưa nâng)")}: {CaoCapText(row, ccTier)}[/color]\n");
        if (shown < max || ccTier < max)
            sb.Append($"[color=#9fb5b0]Khi mở đủ {max} ô: {row.Effect(max)}\nCao Cấp (cấp 100): {row.CaoCapEffect(max)}[/color]\n");
        if (!owned) sb.Append("[color=#9fb5b0]Chưa sở hữu (nhận từ mốc nhiệm vụ Sư Môn).[/color]");
        else
        {
            sb.Append(on ? "[color=#9fb5b0]Chuột trái: tháo khỏi mật tịch[/color]" : "[color=#9fb5b0]Chuột trái: khảm vào mật tịch[/color]");
            if (!cc && !on)
            {
                var (bac, pieces) = YeuQuyetRules.UpgradeCost(idx);
                sb.Append($"\n[color=#9fb5b0]Chuột phải: nâng Cao Cấp ({bac / RepeatableQuestConst.Fh} vàng, {pieces} Yếu Quyết Tàn Quyển; cần Mật Tịch Cao Cấp)[/color]");
            }
        }
        return sb.ToString();
    }
}
