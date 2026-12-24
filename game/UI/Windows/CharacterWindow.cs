using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Core.Wiki;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Nhân Vật (B): ô trang bị hai bên, model 3D ở giữa, tab Thuộc tính (chia nhóm, có tooltip) và tab Tiềm năng
/// (cộng vào điểm chờ, xem trước rồi mới Xác nhận hoặc Huỷ).
/// </summary>
public partial class CharacterWindow : GameWindow
{
    private static readonly EquipSlot[] LeftSlots = { EquipSlot.Helm, EquipSlot.Armor, EquipSlot.Pants, EquipSlot.Weapon, EquipSlot.Ring1, EquipSlot.Ring2 };
    private static readonly EquipSlot[] RightSlots = { EquipSlot.Book, EquipSlot.Mount, EquipSlot.KimXaCloak, EquipSlot.KimXaBoots, EquipSlot.KimXaBadge };
    private static readonly (string code, string name, string desc)[] Potentials =
    {
        ("-sm", "Sức mạnh", "Mỗi điểm: +2 ngoại công, +1 hồi sinh lực / 5 giây (một số phái khác)."),
        ("-nc", "Nội công", "Mỗi điểm: +2 nội công, +10 nội lực, +0,3 hồi nội lực / 5 giây (một số phái khác)."),
        ("-tp", "Thân pháp", "Mỗi điểm: +1 chính xác, +1 né tránh; tốc đánh tăng dần tới 400 (một số phái khác)."),
        ("-gc", "Gân cốt", "Mỗi điểm: +30 sinh lực; mỗi 24 điểm giảm 1% sát thương phải chịu (một số phái khác)."),
    };

    private readonly MainController _main;
    private readonly Dictionary<EquipSlot, ItemSlot> _equip = new();
    private readonly ItemSlot _seal = new(54) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
    private readonly Dictionary<string, int> _pending = new();
    private readonly Label _name = ScreenKit.Text("", VlktTheme.FontHeader, UiColors.Accent, true, HorizontalAlignment.Center);
    private readonly Label _sub = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.TextDim, false, HorizontalAlignment.Center);
    private readonly Label _power = ScreenKit.Text("", VlktTheme.FontBody, UiColors.Text, true, HorizontalAlignment.Center);
    private readonly VBoxContainer _statsBox = new();
    private readonly VBoxContainer _potBox = new();
    private readonly Button _enhance = new() { Text = "Cường hoá ô đã chọn", FocusMode = Control.FocusModeEnum.None };
    private SectModelPreview _preview = null!;
    private string _previewSect = "";
    private EquipSlot _selected = EquipSlot.None;
    private KimXaUpgradeGuide? _kimXaGuide;

    public CharacterWindow(MainController main)
    {
        _main = main;
        WindowId = "character"; WindowTitle = "Nhân Vật";
        HelpText = "Chuột phải vào trang bị để tháo. Bấm chọn một ô rồi bấm Cường hoá. Tab Tiềm năng: cộng điểm vào điểm chờ rồi bấm Xác nhận.";
        SetContentSize(new Vector2(560, 820));
    }

    protected override void Build()
    {
        var root = new VBoxContainer();
        root.AddThemeConstantOverride("separation", 8);
        Body.AddChild(root);

        var top = new HBoxContainer { CustomMinimumSize = new Vector2(0, 330) };
        top.AddThemeConstantOverride("separation", 8);
        top.AddChild(SlotColumn(LeftSlots));
        var mid = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        mid.AddChild(_name); mid.AddChild(_sub);
        _preview = new SectModelPreview(_main.World.RawDataDir) { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(200, 200) };
        mid.AddChild(_preview);
        mid.AddChild(_power);
        top.AddChild(mid);
        var right = SlotColumn(RightSlots);
        right.AddChild(Labeled(_seal, "Chuyển Sinh Ấn"));
        top.AddChild(right);
        root.AddChild(top);

        _enhance.Pressed += () => { if (_selected != EquipSlot.None) _main.Net.DoUiAction("enhance", _selected.ToString()); };
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        _enhance.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(_enhance);
        var titles = new Button { Text = "Danh Hiệu", FocusMode = Control.FocusModeEnum.None };
        titles.Pressed += () => _main.Ui.Windows.Open("titles");
        row.AddChild(titles);
        root.AddChild(row);

        var tabs = new TabContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        var statScroll = new ScrollContainer { Name = "Thuộc tính" };
        _statsBox.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        statScroll.AddChild(_statsBox);
        tabs.AddChild(statScroll);
        _potBox.Name = "Tiềm năng";
        tabs.AddChild(_potBox);
        root.AddChild(tabs);
    }

    private VBoxContainer SlotColumn(EquipSlot[] slots)
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 4);
        foreach (var es in slots)
        {
            var slot = new ItemSlot(54) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            if (KimXaSlots.PartFor(es) >= 0) slot.TooltipWidth = 380;   // chữ nơi kiếm nguyên liệu dài
            _equip[es] = slot;
            v.AddChild(Labeled(slot, UiTextFormatter.Slot(es)));
        }
        return v;
    }

    private static VBoxContainer Labeled(ItemSlot slot, string label)
    {
        var box = new VBoxContainer();
        box.AddChild(slot);
        box.AddChild(ScreenKit.Text(label, VlktTheme.FontTiny, UiColors.TextDim, false, HorizontalAlignment.Center));
        return box;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _statsBox == null) return;
        var e = s.Entity;
        var st = e.GetEffectiveStats();
        _name.Text = e.Name;
        _sub.Text = $"{UiTextFormatter.Sect(_main.Content, e.SectId)} · {UiTextFormatter.Branch(_main.Content, e.SectId, e.Branch)}\nCấp {e.Level} · Chuyển Sinh {s.Progression.ChuyenSinh}";
        _power.Text = $"Lực chiến {_main.Net.PowerOf(s).Total}";
        string sectKey = $"{e.SectId}:{e.Branch}";
        if (_previewSect != sectKey) { _previewSect = sectKey; _preview.ShowSect(sectKey); }
        RefreshEquipment(s);
        RefreshStats(e, st);
        RefreshPotentials(e);
    }

    private void RefreshEquipment(PlayerSession s)
    {
        foreach (var (es, slot) in _equip)
        {
            slot.LeftClicked = () => { _selected = es; Refresh(); };
            var trained = TrainedAt(es, s);
            if (!s.Inventory.Equipped.TryGetValue(es, out var inst))
            {
                if (trained != null)
                {
                    slot.SetContent(UiAssets.Load(trained.Icon), UiTextFormatter.Slot(es)[..1], es == _selected ? UiColors.Accent : trained.Frame, 0, trained.Enhance);
                    slot.RightClicked = null; slot.DragData = null;
                    slot.TooltipProvider = () => trained.Tooltip + KimXaNextText(es, s);
                    continue;
                }
                slot.SetEmpty(es == _selected ? UiColors.Accent : null);
                slot.RightClicked = null; slot.DragData = null;
                slot.TooltipProvider = () => $"[b]{UiTextFormatter.Slot(es)}[/b]\n[color=#9fb5b0]{(KimXaRule.PartOf(es) >= 0 ? "Chưa có. Chế tạo ở Mạc Tam tại Đại Lý, làm xong là mặc luôn." : "Trống. Chuột phải vật phẩm trong Hành Trang để mặc.")}[/color]" + KimXaNextText(es, s);
                continue;
            }
            var def = _main.Content.Items.GetValueOrDefault(inst.ItemId);
            var icon = def == null || string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
            slot.SetContent(icon, (def?.Name ?? "?")[..1], es == _selected ? UiColors.Accent : UiColors.ForRarity(def?.Rarity ?? ItemRarity.Common), 0, inst.EnhanceLevel);
            slot.TooltipProvider = () => ItemTooltip.Build(inst, s, _main.Content) + (trained == null ? "" : "\n\n" + trained.Tooltip + KimXaNextText(es, s)) + "\n[color=#9fb5b0]Chuột phải: tháo[/color]";
            slot.RightClicked = () => _main.Net.DoUiAction("unequip", es.ToString());
        }
        bool has = _selected != EquipSlot.None && s.Inventory.Equipped.ContainsKey(_selected);
        int plus = has ? s.Inventory.Equipped[_selected].EnhanceLevel : 0;
        int max = has && _main.Content.Items.TryGetValue(s.Inventory.Equipped[_selected].ItemId, out var worn) ? EquipmentEnhanceLogic.MaxLevelOf(worn) : 0;
        _enhance.Disabled = !has || plus >= max;
        string? trainedHint = has ? null : TrainedAt(_selected, s)?.EnhanceHint;
        _enhance.Text = trainedHint ?? (!has ? "Chọn một trang bị để cường hoá" : plus >= max ? max == 0 ? "Món này không cường hoá được" : $"Đã đạt tối đa (+{max})"
            : $"Cường hoá {UiTextFormatter.Slot(_selected)} (+{plus} → +{plus + 1})");
        RefreshRebirthSeal(s.Progression);
    }

    /// <summary>Món có nhờ tiến trình (Kim Xà ở Mạc Tam, mật tịch sư môn, thú ở Trại Ngựa): không nằm trong túi nên không tháo được, map gốc vẫn bày ở ô trang bị.</summary>
    private sealed record TrainedGear(string Icon, Color Frame, int Enhance, string Tooltip, string EnhanceHint);

    private TrainedGear? TrainedAt(EquipSlot es, PlayerSession s)
    {
        var p = s.Progression;
        if (KimXaSlots.PieceAt(p, es) is { } piece)
        {
            var rarity = _main.Content.Items.GetValueOrDefault(KimXaSlots.ItemId(es, piece.Tier))?.Rarity ?? ItemRarity.Gold;
            return new(KimXaSlots.IconPath(es, piece), UiColors.ForRarity(rarity), piece.Enhance, KimXaTooltip(es, piece, p), "Cường hoá Kim Xà tại Mạc Tam (Đại Lý)");
        }
        if (es == EquipSlot.Book && p.MatTichTier > 0)
            return new(MatTichIcon(s), UiColors.Jade, 0,
                $"[b]Mật Tịch {(p.MatTichTier >= 2 ? "Cao Cấp" : "Sơ Cấp")}[/b]\nCấp {p.MatTichLevel}/100{StatLines(p.GetProgressionModifiers(s.Entity.SectId, s.Entity.Branch).Where(m => m.Source == "mattich"))}" +
                $"\n[color=#9fb5b0]Lên cấp bằng Tu Chân Yếu Quyết, xem bảng Mật Tịch (phím {Keybinds.Label("mattich")}).[/color]", "Lên cấp bằng Tu Chân Yếu Quyết");
        if (es == EquipSlot.Mount && NgoaiHinhRules.Mount(p.NgoaiHinh.Mount) is { } mount)
            return new($"icons/items/thucuoi_{mount.Id}.png", UiColors.Jade, 0,
                $"[b]{mount.Name}[/b]\nTốc chạy +{NgoaiHinhRules.RideSpeed(s.Entity, mount):0}" +
                (p.NgoaiHinh.Dismounted ? "\n[color=#ffa633]Đang xuống thú.[/color]" : "") + $"\n[color=#9fb5b0]Phím {Keybinds.Label("ride")}: lên hoặc xuống thú. Đổi thú ở bảng Ngoại Hình.[/color]", "Thú cưỡi không cường hoá được");
        return null;
    }

    /// <summary>Hình mật tịch theo cấp sách và nhánh võ học.</summary>
    public static string MatTichIcon(PlayerSession s)
        => $"icons/items/mattich_{System.Math.Clamp(s.Progression.MatTichTier, 1, 2)}_{KinhMachCatalog.ResolveWc3SectIndex(s.Entity.SectId, s.Entity.Branch)}.png";

    private static string StatLines(IEnumerable<StatModifier> mods) => string.Concat(mods.Select(m => "\n" + StatLabels.Line(m)));

    private string KimXaTooltip(EquipSlot es, KimXaPiece piece, ProgressionState p)
    {
        string name = _main.Content.Items.GetValueOrDefault(KimXaSlots.ItemId(es, piece.Tier))?.Name ?? UiTextFormatter.Slot(es);
        string set = p.KimXaTier > 0 ? $"\n[color=#7fff00]Bộ Kim Xà cấp {p.KimXaTier}/9[/color]" : "\n[color=#9fb5b0]Cần đủ ba món cùng hệ để kích hoạt bộ.[/color]";
        return $"[b]{name}[/b]\nHệ {piece.Label} · Cấp {piece.Tier}/9 · +{piece.Enhance}/15{StatLines(KimXaSlots.PieceModifiers(p, es))}{set}" +
            "\n[color=#9fb5b0]Nâng cấp, cường hoá, đổi hệ tại Mạc Tam ở Đại Lý.[/color]";
    }

    /// <summary>Nguyên liệu lên cấp Kim Xà kế tiếp và nơi kiếm. Tính lúc rê chuột để số đang có luôn khớp với túi.</summary>
    private string KimXaNextText(EquipSlot es, PlayerSession s)
    {
        if (KimXaSlots.PartFor(es) < 0) return "";
        _kimXaGuide ??= new KimXaUpgradeGuide(WikiWindow.ContextFor(_main));
        if (_kimXaGuide.Next(s.Progression, s.Inventory, es) is not { } next) return "\n\n[color=#ffd24a]Đã đạt cấp cao nhất.[/color]";
        string dim = UiColors.Hex(UiColors.TextDim);
        string gold = UiColors.Hex(s.Inventory.Gold >= next.Gold ? UiColors.Good : UiColors.Error);
        return $"\n\n[color=#ffd24a]Lên cấp {next.Tier} cần:[/color]\n[color=#{gold}]• {UiTextFormatter.Number(next.Gold)} vàng[/color]" + string.Concat(next.Materials.Select(m =>
            $"\n[color=#{UiColors.Hex(m.Have >= m.Need ? UiColors.Good : UiColors.Error)}]• {m.Name} ({m.Have}/{m.Need})[/color]\n[color=#{dim}]{m.Sources}[/color]"));
    }

    /// <summary>Chuyển Sinh Ấn: map gốc bày ấn của hướng đã chọn cạnh trang bị.</summary>
    private void RefreshRebirthSeal(ProgressionState p)
    {
        if (p.ChuyenSinh <= 0 || p.CsPath == ChuyenSinhPath.None)
        {
            _seal.SetEmpty();
            _seal.TooltipProvider = () => "[b]Chuyển Sinh Ấn[/b]\n[color=#9fb5b0]Nhận khi chuyển sinh lần đầu.[/color]";
            return;
        }
        _seal.SetContent(UiAssets.Load($"icons/shop/chuyensinhan{(int)p.CsPath}.png"), "CS", UiColors.Jade);
        _seal.TooltipProvider = () => $"[b]Chuyển Sinh Ấn · {ProgressionWindow.PathName(p.CsPath)}[/b]\nChuyển sinh {p.ChuyenSinh}/12" +
            StatLines(p.GetProgressionModifiers().Where(m => m.Source == "chuyensinh"));
    }

    private void RefreshStats(CombatEntity e, CombatStats st)
    {
        foreach (var c in _statsBox.GetChildren()) { _statsBox.RemoveChild(c); c.QueueFree(); }
        Group("Cơ bản", new (string, string, string)[]
        {
            ("Sinh lực", $"{UiTextFormatter.Number((long)e.CurrentHp)} / {UiTextFormatter.Number((long)st.MaxHp)}", "Về 0 là bị hạ gục."),
            ("Nội lực", $"{UiTextFormatter.Number((long)e.CurrentMp)} / {UiTextFormatter.Number((long)st.MaxMp)}", "Tiêu hao khi dùng chiêu."),
            ("Hệ", UiTextFormatter.Element(st.Element), "Hệ ngũ hành của nhân vật, ảnh hưởng khắc chế."),
            ("Tốc chạy", $"{st.EffectiveMoveSpeed:F0}", "Tốc độ di chuyển."),
        });
        Group("Tấn công", new (string, string, string)[]
        {
            ("Ngoại công", UiTextFormatter.Number((long)st.NgoaiCong), "Sức mạnh đòn đánh vật lý."),
            ("Nội công", UiTextFormatter.Number((long)st.NoiKich), "Sức mạnh chiêu thức nội lực."),
            ("Phá địch", UiTextFormatter.Percent(st.PhaDichPct, 0), "Bỏ qua phần trăm phòng thủ của đối phương."),
            ("Chính xác", RawStat(st.ChinhXac, st.ChinhXacPct), "Trừ vào né tránh của mục tiêu."),
            ("Bạo kích", $"{RawStat(st.BaoKich, st.BaoKichPct)} ({JassCombatCurves.SelfCritPct(st):0}%)", "Tỉ lệ bạo kích khi mục tiêu không có phòng thủ bạo kích (5–40%)."),
            ("Sát thương bạo kích", UiTextFormatter.Percent(st.StBaoKichPct, 0), "Hệ số sát thương khi bạo kích (1,3–4 lần sau khi trừ giảm của mục tiêu)."),
            ("Tốc đánh", $"{st.TocDanh:F0} ({st.AttackCooldownSeconds:0.00} giây/đòn)", "Hồi chiêu đánh = (500 − tốc đánh) × 0,005 giây, tối đa 400."),
        });
        Group("Phòng thủ", new (string, string, string)[]
        {
            ("Ngoại phòng", UiTextFormatter.Number((long)st.NgoaiPhong), "Giảm sát thương vật lý nhận vào."),
            ("Nội phòng", UiTextFormatter.Number((long)st.NoiPhong), "Giảm sát thương nội lực nhận vào."),
            ("Vô cụ", UiTextFormatter.Percent(st.VoCuPct, 0), "Giảm sát thương phải chịu từ quái."),
            ("Né tránh", $"{RawStat(st.NeTranh, st.NeTranhPct)} ({JassCombatCurves.SelfDodgePct(st):0}%)", "Tỉ lệ né khi đối phương không có chính xác (5–40%)."),
            ("Phòng thủ bạo kích", RawStat(st.PhongThuBaoKich, st.PhongThuBaoKichPct), "Trừ vào bạo kích của đối phương."),
        });
    }

    /// <summary>Số thô như bảng gốc; kèm phần % nhân thêm nếu có.</summary>
    private static string RawStat(double raw, double pct)
        => pct > 0 ? $"{raw:0} (+{pct * 100:0}%)" : $"{raw:0}";

    private void Group(string title, (string name, string value, string tip)[] rows)
    {
        var h = ScreenKit.Text(title, VlktTheme.FontBody, UiColors.Accent, false);
        _statsBox.AddChild(h);
        var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 24);
        foreach (var (n, v, tip) in rows)
        {
            var l = ScreenKit.Text(n, VlktTheme.FontSmall, UiColors.TextDim, false);
            l.MouseFilter = Control.MouseFilterEnum.Stop;
            TooltipService.Attach(l, $"[b]{n}[/b]\n{tip}");
            l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grid.AddChild(l);
            grid.AddChild(ScreenKit.Text(v, VlktTheme.FontSmall, UiColors.Text, false, HorizontalAlignment.Right));
        }
        _statsBox.AddChild(grid);
    }

    private int PendingTotal => _pending.Values.Sum();

    private void RefreshPotentials(CombatEntity e)
    {
        foreach (var c in _potBox.GetChildren()) { _potBox.RemoveChild(c); c.QueueFree(); }
        int unspent = e.Potentials.UnspentPoints;
        int left = unspent - PendingTotal;
        _potBox.AddChild(ScreenKit.Text($"Điểm tiềm năng còn lại: {left}", VlktTheme.FontBody, left > 0 ? UiColors.Good : UiColors.TextDim, true));
        int cap = e.Potentials.PerStatCap;
        _potBox.AddChild(ScreenKit.Text($"Giới hạn cộng mỗi thuộc tính: {cap} (một nửa tổng điểm, mỗi cấp +2)", VlktTheme.FontTiny, UiColors.TextDim, false));
        foreach (var (code, name, desc) in Potentials)
        {
            int cur = (e.IsPlayer ? JassCombatCurves.StartingPotential : 0) + code switch { "-sm" => e.Potentials.SucManh, "-nc" => e.Potentials.NoiCong, "-tp" => e.Potentials.ThanPhap, _ => e.Potentials.GanCot };
            int add = _pending.GetValueOrDefault(code, 0);
            int room = e.Potentials.RoomFor(code) - add;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            var lbl = ScreenKit.Text(name, VlktTheme.FontBody, UiColors.Text, false);
            lbl.CustomMinimumSize = new Vector2(100, 0); lbl.MouseFilter = Control.MouseFilterEnum.Stop;
            TooltipService.Attach(lbl, $"[b]{name}[/b]\n{desc}");
            row.AddChild(lbl);
            row.AddChild(ScreenKit.Text(add > 0 ? $"{cur} → {cur + add}" : $"{cur}", VlktTheme.FontBody, add > 0 ? UiColors.Good : UiColors.Text, false));
            var sp = new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; row.AddChild(sp);
            foreach (int n in new[] { 1, 5, 10 })
            {
                var b = new Button { Text = $"+{n}", Disabled = left < n || room < n, FocusMode = Control.FocusModeEnum.None };
                string c = code; int amount = n;
                b.Pressed += () => { _pending[c] = _pending.GetValueOrDefault(c, 0) + amount; Refresh(); };
                row.AddChild(b);
            }
            _potBox.AddChild(row);
        }
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 8);
        var ok = new Button { Text = "Xác nhận", Disabled = PendingTotal == 0, FocusMode = Control.FocusModeEnum.None };
        ok.Pressed += () =>
        {
            foreach (var (c, n) in _pending.ToList()) if (n > 0) _main.Net.DoUiAction("potential", c, "", n);
            _pending.Clear();
        };
        var cancel = new Button { Text = "Huỷ", Disabled = PendingTotal == 0, FocusMode = Control.FocusModeEnum.None };
        cancel.Pressed += () => { _pending.Clear(); Refresh(); };
        actions.AddChild(ok); actions.AddChild(cancel);
        _potBox.AddChild(actions);
        _potBox.AddChild(ScreenKit.Text("Mẹo: có thể gõ -sm, -nc, -tp, -gc kèm số vào khung chat để cộng nhanh.", VlktTheme.FontTiny, UiColors.TextDim, false));
    }
}
