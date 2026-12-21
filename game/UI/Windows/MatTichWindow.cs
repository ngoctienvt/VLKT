using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Mật Tịch (Y) chuẩn VLKT 2.396 (đã bổ sung đầy đủ tiêu đề & nhãn phân vùng):
/// Cột trái: 1 ô Mật Tịch chính lớn + thanh tu luyện + lưới 3×4 (12 ô Yếu Quyết/Phụ Lục);
/// Cột phải: 5 dòng Kỹ năng & Thuộc tính Mật Tịch kèm icon và mô tả.
/// </summary>
public partial class MatTichWindow : GameWindow
{
    private readonly MainController _main;
    private ItemSlot _mainBookSlot = null!;
    private Label _bookTitle = null!;
    private ProgressBar _trainBar = null!;
    private Label _trainLabel = null!;
    private Button _trainBtn = null!;
    private ItemSlot[] _yeuQuyetSlots = null!;
    private Label _yqHeader = null!;
    private (ItemSlot icon, Label title, Label desc)[] _skillRows = null!;

    public MatTichWindow(MainController main)
    {
        _main = main;
        WindowId = "mattich"; WindowTitle = "Mật Tịch"; HotkeyHint = "Y";
        HelpText = "Hiển thị Mật Tịch đang trang bị (ô trên cùng bên trái), 12 ô Yếu Quyết/Phụ Lục và 5 dòng thuộc tính/kỹ năng Mật Tịch bên phải. Chuột phải vào Mật Tịch trong Hành Trang để trang bị.";
        SetContentSize(new Vector2(560, 470));
    }

    protected override void Build()
    {
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 10);
        Body.AddChild(split);

        // Cột trái: Ô Mật Tịch chính + thanh tu luyện + lưới 3x4 Yếu Quyết
        var leftCard = new PanelContainer { ThemeTypeVariation = "InsetPanel", CustomMinimumSize = new Vector2(198, 0) };
        var leftV = new VBoxContainer();
        leftV.AddThemeConstantOverride("separation", 6);

        leftV.AddChild(ScreenKit.Text("Mật Tịch Chính", VlktTheme.FontSmall, UiColors.GoldBright, true, HorizontalAlignment.Center));

        var bookCenter = new CenterContainer();
        _mainBookSlot = new ItemSlot(84);
        bookCenter.AddChild(_mainBookSlot);
        leftV.AddChild(bookCenter);

        _bookTitle = ScreenKit.Text("Chưa trang bị Mật Tịch", VlktTheme.FontSmall, UiColors.TextDim, true, HorizontalAlignment.Center);
        _bookTitle.ClipText = true;
        leftV.AddChild(_bookTitle);

        _trainBar = new ProgressBar { CustomMinimumSize = new Vector2(0, 12), ShowPercentage = false, MaxValue = 10, Value = 0 };
        VlktTheme.StyleBar(_trainBar, UiColors.JadeLight);
        leftV.AddChild(_trainBar);
        _trainLabel = ScreenKit.Text("Tu luyện: Tầng 0/10", VlktTheme.FontTiny, UiColors.TextDim, false, HorizontalAlignment.Center);
        leftV.AddChild(_trainLabel);

        _trainBtn = new Button { Text = "Nhận Mật Tịch", CustomMinimumSize = new Vector2(0, 26), FocusMode = Control.FocusModeEnum.None };
        _trainBtn.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
        _trainBtn.Pressed += OnMatTichAction;
        leftV.AddChild(_trainBtn);
        var jh = new Button { Text = "Mật Tịch Giang Hồ", CustomMinimumSize = new Vector2(0, 26), FocusMode = Control.FocusModeEnum.None };
        jh.AddThemeFontSizeOverride("font_size", VlktTheme.FontTiny);
        jh.Pressed += () => _main.Ui.Windows.Open("jianghu");
        leftV.AddChild(jh);

        leftV.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.4f), CustomMinimumSize = new Vector2(0, 1) });
        _yqHeader = ScreenKit.Text("Yếu Quyết (0/0 ô khảm)", VlktTheme.FontTiny, UiColors.Accent, true, HorizontalAlignment.Center);
        leftV.AddChild(_yqHeader);

        var yqGrid = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        yqGrid.AddThemeConstantOverride("h_separation", 6);
        yqGrid.AddThemeConstantOverride("v_separation", 6);
        _yeuQuyetSlots = new ItemSlot[12];
        for (int i = 0; i < 12; i++)
        {
            _yeuQuyetSlots[i] = new ItemSlot(46);
            int idx = i + 1;
            _yeuQuyetSlots[i].LeftClicked = () => _main.Net.DoUiAction("yeuquyet_toggle", "", "", idx);
            _yeuQuyetSlots[i].RightClicked = () => _main.Net.DoUiAction("yeuquyet_upgrade", "", "", idx);
            _yeuQuyetSlots[i].TooltipProvider = () => YeuQuyetTooltip(idx);
            yqGrid.AddChild(_yeuQuyetSlots[i]);
        }
        leftV.AddChild(yqGrid);
        leftCard.AddChild(leftV);
        split.AddChild(leftCard);

        // Cột phải: 5 dòng Kỹ Năng & Thuộc Tính Mật Tịch
        var rightCard = new PanelContainer { ThemeTypeVariation = "InsetPanel", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var rightV = new VBoxContainer();
        rightV.AddThemeConstantOverride("separation", 8);
        rightV.AddChild(ScreenKit.Text("Kỹ Năng & Thuộc Tính Mật Tịch", VlktTheme.FontSmall, UiColors.GoldBright, true, HorizontalAlignment.Center));
        rightV.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.4f), CustomMinimumSize = new Vector2(0, 1) });

        _skillRows = new (ItemSlot, Label, Label)[5];
        for (int i = 0; i < 5; i++)
        {
            var rowPanel = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            rowPanel.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.SlotBg, UiColors.JadeDark, 3, 1, 8, 6));
            var h = new HBoxContainer();
            h.AddThemeConstantOverride("separation", 10);

            var ic = new ItemSlot(46);
            h.AddChild(ic);

            var tv = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            tv.AddThemeConstantOverride("separation", 2);
            var t = ScreenKit.Text($"Ô Thuộc Tính {i + 1}", VlktTheme.FontSmall, UiColors.TextDim, true);
            var d = ScreenKit.Text("Trang bị Mật Tịch để kích hoạt dòng này.", VlktTheme.FontTiny, UiColors.TextDim, false);
            d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tv.AddChild(t);
            tv.AddChild(d);
            h.AddChild(tv);

            rowPanel.AddChild(h);
            rightV.AddChild(rowPanel);
            _skillRows[i] = (ic, t, d);
        }

        rightCard.AddChild(rightV);
        split.AddChild(rightCard);
    }

    private void OnMatTichAction()
    {
        var s = _main.Net.LocalSession;
        if (s == null) return;
        var p = s.Progression;
        if (p.MatTichTier <= 0) _main.Net.DoUiAction("mattich_claim");
        else if (p.MatTichTier == 1 && p.MatTichLevel >= 100) _main.Net.DoUiAction("mattich_breakthrough");
        else _main.Net.DoUiAction("mattich_train", "", "", 10);
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _mainBookSlot == null) return;
        RefreshYeuQuyet(s);

        int mtTier = s.Progression.MatTichTier;
        int mtLv = s.Progression.MatTichLevel;
        int mtRl = s.Progression.MatTichCaoCapLevel;
        int bookLv = s.Progression.TranPhaiBookLevel;
        if (mtTier > 0 || mtLv > 0)
        {
            _trainBar.MaxValue = 100;
            _trainBar.Value = Mathf.Clamp(mtLv, 0, 100);
            string tierName = mtTier >= 2 ? $"Cao Cấp (tầng {mtRl}/10)" : $"Sơ Cấp (ô 14: {s.Progression.MatTichSkillLevel}/10)";
            _trainLabel.Text = $"Mật Tịch {tierName} · {mtLv}/100";
        }
        else
        {
            _trainBar.MaxValue = 10;
            _trainBar.Value = Mathf.Clamp(bookLv, 0, 10);
            _trainLabel.Text = $"Tu luyện Trấn Phái: Tầng {bookLv}/10";
        }
        if (mtTier <= 0) { _trainBtn.Text = "Nhận Mật Tịch Sơ Cấp"; _trainBtn.Disabled = false; }
        else if (mtTier == 1 && mtLv >= 100) { _trainBtn.Text = "Đột phá Cao Cấp (CS3 · 500v)"; _trainBtn.Disabled = false; }
        else if (mtLv < 100) { _trainBtn.Text = "Tu luyện +10 cấp (50v)"; _trainBtn.Disabled = false; }
        else { _trainBtn.Text = "Mật Tịch Cao Cấp Tối Đa"; _trainBtn.Disabled = true; }

        // Tìm kỹ năng Mật Tịch ô 14 của nhánh hiện tại để hiển thị ở dòng 1 cột phải
        SkillDefinition? mtSkill = null;
        if (_main.Content.Sects.TryGetValue(s.Entity.SectId, out var sectDef))
        {
            var br = sectDef.Branches.FirstOrDefault(b => b.Id == s.Entity.Branch) ?? sectDef.Branches.FirstOrDefault();
            var mtId = br?.SkillIds.FirstOrDefault(id => _main.Content.Skills.TryGetValue(id, out var sk) && sk.IsMatTich);
            if (mtId != null) mtSkill = _main.Content.Skills[mtId];
        }

        int startAttrRow = 0;
        if (mtSkill != null)
        {
            startAttrRow = 1;
            var (ic, t, d) = _skillRows[0];
            int skLv = s.Entity.SkillLevels.GetValueOrDefault(mtSkill.Id, 0);
            var skIcon = UiAssets.Load(mtSkill.IconPath);
            ic.SetContent(skIcon, mtSkill.Name[..1], skLv > 0 ? UiColors.GoldBright : UiColors.JadeDark, 0, 0, skLv == 0);
            ic.SetLocked(skLv == 0);
            ic.DragData = skLv > 0 && !mtSkill.IsPassive ? new SlotDragData { Source = "skill", Key = mtSkill.Id, Icon = skIcon } : null;
            string hk = string.IsNullOrEmpty(mtSkill.Hotkey) ? "Bị động" : $"Phím {mtSkill.Hotkey}";
            t.Text = $"{mtSkill.Name} (Cấp {skLv}/{mtSkill.MaxLevel} · {hk})";
            t.AddThemeColorOverride("font_color", skLv > 0 ? UiColors.GoldBright : UiColors.TextDim);
            d.Text = skLv > 0
                ? $"Hồi chiêu {mtSkill.CooldownFor(s.Entity):0.#}s · Nội lực {mtSkill.ManaAtLevel(skLv):0} · Kéo xuống thanh hành động để dùng."
                : "Trang bị Mật Tịch hoặc nâng cấp Mật Tịch Cao Cấp tại NPC để lĩnh ngộ.";
            d.AddThemeColorOverride("font_color", skLv > 0 ? UiColors.Good : UiColors.TextDim);
            ic.TooltipProvider = () => $"[b][color=#{UiColors.Hex(UiColors.Accent)}]{mtSkill.Name}[/color][/b]  [color=#9fb5b0]Mật Tịch (ô 14 · {hk})[/color]\nCấp {skLv}/{mtSkill.MaxLevel}\n{mtSkill.Description}";
        }

        if (s.Inventory.Equipped.TryGetValue(EquipSlot.Book, out var bookInst) &&
            _main.Content.Items.TryGetValue(bookInst.ItemId, out var bookDef))
        {
            var icon = (!string.IsNullOrEmpty(bookDef.IconPath) ? UiAssets.Load(bookDef.IconPath) : null) ?? UiAssets.Load("ui/items/mattich_1_1.png");
            _mainBookSlot.SetContent(icon, "MT", UiColors.ForRarity(bookDef.Rarity), 0, bookInst.EnhanceLevel);
            _mainBookSlot.TooltipProvider = () => ItemTooltip.Build(bookInst, s, _main.Content) + "\n[color=#9fb5b0]Chuột phải: tháo Mật Tịch[/color]";
            _mainBookSlot.RightClicked = () => _main.Net.DoUiAction("unequip", EquipSlot.Book.ToString());
            _bookTitle.Text = bookDef.Name;
            _bookTitle.AddThemeColorOverride("font_color", UiColors.ForRarity(bookDef.Rarity));

            for (int i = startAttrRow; i < 5; i++)
            {
                int modIdx = i - startAttrRow;
                var (ic, t, d) = _skillRows[i];
                if (modIdx < bookDef.BaseModifiers.Count)
                {
                    var m = bookDef.BaseModifiers[modIdx];
                    ic.SetContent(UiAssets.Load($"icons/shop/BTNyq1{modIdx}.png") ?? icon, "✦", UiColors.GoldBright);
                    t.Text = $"Thuộc tính tầng {modIdx + 1}";
                    t.AddThemeColorOverride("font_color", UiColors.GoldBright);
                    d.Text = $"{StatLabels.Name(m.Stat)} {StatLabels.Delta(m.Stat, m.Value, m.IsPercent)}";
                    d.AddThemeColorOverride("font_color", UiColors.Good);
                }
                else
                {
                    ic.SetEmpty();
                    t.Text = $"Ô Chiêu Thức #{i + 1}";
                    t.AddThemeColorOverride("font_color", UiColors.TextDim);
                    d.Text = "Chưa lĩnh ngộ — tiếp tục tu luyện Mật Tịch để khai mở.";
                    d.AddThemeColorOverride("font_color", UiColors.TextDim);
                }
            }
        }
        else
        {
            _mainBookSlot.SetEmpty(UiColors.Jade);
            _mainBookSlot.RightClicked = null;
            _mainBookSlot.TooltipProvider = () => "[b]Ô Mật Tịch Chính[/b]\n[color=#9fb5b0]Trống. Chuột phải vào sách Mật Tịch trong Hành Trang (I) để trang bị.[/color]";
            _bookTitle.Text = mtTier >= 2 ? "Mật Tịch Cao Cấp" : mtTier == 1 ? "Mật Tịch Sơ Cấp" : "Chưa trang bị Mật Tịch";
            _bookTitle.AddThemeColorOverride("font_color", mtTier > 0 ? UiColors.GoldBright : UiColors.TextDim);

            for (int i = startAttrRow; i < 5; i++)
            {
                var (ic, t, d) = _skillRows[i];
                ic.SetEmpty();
                t.Text = $"Ô Thuộc Tính #{i + 1}";
                t.AddThemeColorOverride("font_color", UiColors.TextDim);
                d.Text = "Trang bị Mật Tịch để kích hoạt thuộc tính & chiêu thức ẩn.";
                d.AddThemeColorOverride("font_color", UiColors.TextDim);
            }
        }
    }

    private int B2Of(VLKT.Net.PlayerSession s) => KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch);

    private void RefreshYeuQuyet(VLKT.Net.PlayerSession s)
    {
        var p = s.Progression;
        int open = YeuQuyetRules.Tier(p), b2 = B2Of(s);
        int used = YeuQuyetRules.Slots(p).Take(open).Count(x => x != 0);
        _yqHeader.Text = $"Yếu Quyết (đã khảm {used}/{open} ô)";
        for (int i = 0; i < 12; i++)
        {
            int idx = i + 1;
            var slot = _yeuQuyetSlots[i];
            var row = YeuQuyetRules.Row(b2, idx);
            bool owned = YeuQuyetRules.Owns(p, idx), cc = YeuQuyetRules.IsCaoCap(p, idx), on = YeuQuyetRules.IsEquipped(p, idx);
            var icon = UiAssets.Load($"icons/shop/war3mapImported_BTNyq{idx + 1}{(cc ? "_2" : "")}.png")
                ?? UiAssets.Load($"icons/shop/war3mapImported_BTNyq{idx + 1}_2.png");
            slot.SetContent(icon, row?.Name[..1] ?? "?", on ? UiColors.GoldBright : cc ? UiColors.Accent : UiColors.JadeDark, 0, 0, !owned);
            slot.SetLocked(!owned);
            slot.SetSelected(on);
        }
    }

    private string YeuQuyetTooltip(int idx)
    {
        var s = _main.Net.LocalSession;
        if (s == null) return "";
        var p = s.Progression;
        var row = YeuQuyetRules.Row(B2Of(s), idx);
        if (row == null) return $"[b]Yếu Quyết #{idx}[/b]";
        bool owned = YeuQuyetRules.Owns(p, idx), cc = YeuQuyetRules.IsCaoCap(p, idx), on = YeuQuyetRules.IsEquipped(p, idx);
        int c2 = YeuQuyetRules.Tier(p);
        var sb = new System.Text.StringBuilder();
        sb.Append($"[b][color=#{UiColors.Hex(UiColors.Accent)}]{row.Name}{(cc ? " - Cao Cấp" : "")}[/color][/b]  [color=#9fb5b0](ô kỹ năng {row.SkillSlot})[/color]\n");
        sb.Append($"{row.Desc}: {row.QdBase + c2 * row.QdPer}\n");
        if (cc || p.MatTichTier >= 2) sb.Append($"[color=#{UiColors.Hex(cc ? UiColors.Good : UiColors.TextDim)}]Cao Cấp: {row.CaoCapDesc}: {row.QoBase + c2 * row.QoPer}[/color]\n");
        if (!owned) sb.Append("[color=#9fb5b0]Chưa sở hữu (nhận từ mốc nhiệm vụ Sư Môn).[/color]");
        else
        {
            sb.Append(on ? "[color=#9fb5b0]Chuột trái: tháo khỏi mật tịch[/color]" : "[color=#9fb5b0]Chuột trái: khảm vào mật tịch[/color]");
            if (!cc)
            {
                var (bac, pieces) = YeuQuyetRules.UpgradeCost(idx);
                sb.Append($"\n[color=#9fb5b0]Chuột phải: nâng Cao Cấp ({bac / RepeatableQuestConst.Fh} vàng, {pieces} Yếu Quyết Tàn Quyển; cần Mật Tịch Cao Cấp)[/color]");
            }
        }
        return sb.ToString();
    }
}
