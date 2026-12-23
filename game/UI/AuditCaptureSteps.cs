using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// "ui-capture audit": mở lần lượt mọi cửa sổ, từng tab, với nhân vật có nhiều dữ liệu; chụp ảnh và in lỗi bố cục
/// do <see cref="UiLayoutAudit"/> tìm được. Thêm "only=npc,quests" để chỉ chạy vài cửa sổ.
/// </summary>
public partial class UiCapture
{
    private static readonly string[] AuditWindows =
    {
        "inventory", "character", "skills", "mattich", "comau", "jianghu", "titles", "lichduyet", "hoatbat", "ngoaihinh", "kytrancac",
        "linhdieu", "lifeskill", "activity", "guild", "quests", "map", "kinhmach", "progression", "pause", "dungeon_result", "socket",
        "keybinds", "settings", "autoplay", "test_sect"
    };
    private static readonly string[] AuditNpcs = { "npc_tiem_duoc" };

    private void BuildAuditSteps()
    {
        string only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("only=")) is { } o ? o[5..] : "";
        var wanted = only.Split(',', StringSplitOptions.RemoveEmptyEntries);
        bool Wants(string id) => wanted.Length == 0 || wanted.Contains(id);

        _main.Net.SaveRootDir = Path.Combine(Path.GetTempPath(), "vlkt-audit-" + Guid.NewGuid().ToString("N"));
        _steps.Add(("", () => _main.StartHostGame("audit_ui", "Độc Cô Cầu Bại Kiếm Khách", "thieu_lam", "vo_tong", false), 5));
        _steps.Add(("", FillAuditCharacter, 1.5));
        if (Wants("hud")) _steps.Add(("hud", () => ReportAudit("hud", _main.Hud.NewHud!), 0.2));
        if (Wants("menu")) AddAuditMenu();
        if (Wants("stacking")) _steps.Add(("stacking", CheckWindowStacking, 0.3));
        foreach (var id in AuditWindows.Where(Wants)) AddAuditWindow(id, () => _main.Ui.Windows.Open(id));
        if (Wants("npc")) AddAuditNpcs();
        if (Wants("npcviews")) AddAuditNpcViews();
        if (Wants("guildtabs"))
            foreach (var (tab, name) in new[] { ("Thành Viên", "thanh-vien"), ("Phúc Lợi", "phuc-loi") })
                AddAuditWindow($"guild-{name}", () => { var w = _main.Ui.Windows.Open("guild"); Press(w, tab); return w; });
        if (Wants("lifeskilltips"))
        {
            _steps.Add(("", () => { _main.Ui.Windows.CloseAll(); _main.Net.LocalSession!.Progression.GatherLevels["Eitn"] = 6; }, 0.3));
            _steps.Add(("lifeskill-tip", () =>
            {
                var slot = LifeSkillSlots().First(x => x.TooltipProvider?.Invoke().Contains("Khai Khoáng") == true);
                GD.Print("[LifeSkillTip] " + slot.TooltipProvider!());
                slot.EmitSignal(Control.SignalName.MouseEntered);
            }, 1.0));
        }
#if DEBUG
        if (Wants("chat")) AddAuditChat();
#endif
    }

    /// <summary>Bảng bung của nút "Xem thêm": không đổi thang giao diện, Esc chỉ đóng nó, chọn một mục thì mở bảng và tự đóng.</summary>
    private void AddAuditMenu()
    {
        var menu = _main.Hud.NewHud!.Menu;
        var w = _main.Ui.Windows;
        float width = 0;
        bool companionBefore = false;
        void Check(string what, bool ok) => GD.Print($"[UI_AUDIT] menu {what}: {(ok ? "PASS" : "FAIL")}");
        void Send(InputEvent e) => Input.ParseInputEvent(e);
        _steps.Add(("", () => { w.CloseAll(); width = UiSettings.RequiredHudWidth; Press(menu, "Xem thêm"); }, 0.4));
        _steps.Add(("menu-more", () => { Check("mở", menu.MoreOpen); Check("giữ thang giao diện", width == UiSettings.RequiredHudWidth); ReportAudit("menu-more", _main.Hud.NewHud!); }, 0.1));
        _steps.Add(("", () => Send(new InputEventKey { Keycode = Godot.Key.Escape, Pressed = true }), 0.3));
        _steps.Add(("", () => { Check("Esc chỉ đóng bảng bung", !menu.MoreOpen && !w.OpenIds.Any()); Press(menu, "Xem thêm"); Press(menu, "Kinh Mạch"); }, 0.3));
        _steps.Add(("", () => { Check("chọn mục", !menu.MoreOpen && w.OpenIds.SequenceEqual(new[] { "kinhmach" })); w.CloseAll(); Press(_main.Hud.NewHud, "Hoạt Động"); }, 0.2));
        _steps.Add(("", () => { Check("nút Hoạt Động", w.OpenIds.SequenceEqual(new[] { "activity" })); w.CloseAll(); companionBefore = _main.Net.LocalSession!.Companion != null; Press(menu, "Đồng Hành"); }, 0.2));
        _steps.Add(("", () => Check("nút Đồng Hành", (_main.Net.LocalSession!.Companion != null) != companionBefore && !w.OpenIds.Any()), 0.2));
    }

    /// <summary>Mở bảng này thì bảng kia phải tự đóng, trừ các cặp dùng chung; đóng bảng con thì về bảng chính.</summary>
    private void CheckWindowStacking()
    {
        var w = _main.Ui.Windows;
        void Expect(string what, params string[] open) =>
            GD.Print($"[UI_AUDIT] stacking {what}: {(w.OpenIds.OrderBy(i => i).SequenceEqual(open.OrderBy(i => i)) ? "PASS" : "FAIL đang mở " + string.Join(",", w.OpenIds))}");
        w.CloseAll();
        w.Open("map"); w.Open("quests"); Expect("chỉ một bảng", "quests");
        w.Open("character"); w.Open("inventory"); Expect("nhân vật + hành trang", "character", "inventory");
        w.Open("skills"); Expect("bảng khác thay cả cặp", "skills");
        w.Open("character"); w.Open("titles"); Expect("bảng con thay bảng chính", "titles");
        w.CloseTop(); Expect("đóng bảng con về bảng chính", "character");
        w.CloseTop(); Expect("đóng hết");
        w.Open("titles"); w.Open("map"); w.CloseTop(); Expect("không quay lại khi đã sang bảng khác");
        w.Open("dungeon_result"); w.Open("inventory"); Expect("giữ kết quả phụ bản", "dungeon_result", "inventory");
        w.CloseAll(); Expect("CloseAll");
        w.Open("character"); w.Open("inventory");   // để chụp cặp bảng đứng cạnh nhau
    }

    private void FillAuditCharacter()
    {
        _main.Hud.NewHud?.HideTutorial();
        GameWindow.AnimateOpen = false;
        var s = _main.Net.LocalSession!;
        var hero = s.Entity;
        hero.Level = 98;
        hero.BaseStats.MaxHp += 12_345_678;
        hero.CurrentHp = hero.GetEffectiveStats().MaxHp;
        hero.Potentials.UnspentPoints = 388;
        hero.SkillPoints = 97;
        foreach (var id in _main.Content.Sects["thieu_lam"].Branches.First(b => b.Id == "vo_tong").SkillIds) hero.SkillLevels[id] = 12;
        s.Inventory.Gold = 98_765_432;
        s.Inventory.Silver = 8_765;
        var p = s.Progression;
        p.ChuyenSinh = 4;
        p.DanhVong = 1_234_567; p.HiepNghia = 133_456; p.CongTrang = 449_000; p.QuanCong = 345_678; p.TichLuy = 99_999; p.TuQuangPoints = 99_999;
        p.ChanKhi = 123_456_789; p.KinhMachPoints = 88; p.HoaCanhExp = 25_000; p.GuildFund = 9_876_543;
        p.Repeatable.SuMonPoints = 12_345;
        for (int type = 1; type <= GemRules.Types; type++)
            for (int grade = 1; grade <= GemRules.MaxGrade; grade += 3) p.GemStock[GemRules.StockKey(type, grade)] = 80;
        // Tên và chỉ số dài nhất của mỗi loại đồ là trường hợp dễ tràn nhất.
        foreach (var group in _main.Content.Items.Values.GroupBy(i => i.Slot))
            foreach (var item in group.OrderByDescending(i => i.Name.Length).Take(4))
                s.Inventory.AddItem(item.Id, group.Key == EquipSlot.None ? 9_999 : 1, group.Key == EquipSlot.None);
        foreach (var q in _main.Content.Quests.Values.OrderByDescending(q => q.Description.Length).Take(4)) _main.Net.DoUiAction("accept", q.Id);
    }

    private void AddAuditWindow(string id, Func<GameWindow?> open)
    {
        _steps.Add(("", () =>
        {
            _main.Ui.Windows.CloseAll();
            if (open() is not { } window) { GD.Print($"[UI_AUDIT] {id}: không mở được"); return; }
            if (window is DungeonResultWindow result)
                result.SetResult("Thư Viện Thạch Cổ Tri Lễ Các", true, 3912, 18, 50, 500);
            int at = _stepIndex + 1;
            _steps.Insert(at++, ("", () => { }, 0.5));
            var tabs = window.FindChildren("*", "TabContainer", true, false).OfType<TabContainer>().FirstOrDefault(t => t.IsVisibleInTree());
            int count = tabs?.GetTabCount() ?? 1;
            for (int i = 0; i < count; i++)
            {
                int tab = i;
                string name = count > 1 ? $"{id}-{tab}" : id;
                _steps.Insert(at++, ("", () => { if (tabs != null && IsInstanceValid(tabs)) tabs.CurrentTab = tab; }, 0.4));
                _steps.Insert(at++, (name, () => ReportAudit(name, window), 0.1));
            }
        }, 0.1));
    }

    private void AddAuditNpcs()
    {
        foreach (var npc in AuditNpcs) AddAuditWindow($"npc-{npc}", () => { _main.Hud.OpenNpcDialog(npc); return _main.Ui.Windows.Get("npc"); });
        // NPC có nhiều mục nhất: đủ cả danh sách dài lẫn mô tả dài.
        foreach (var bind in _main.Content.NpcCatalog.NpcsByUnitId.Values.OrderByDescending(n => n.MenuOptionIds.Count).Take(6))
            AddAuditWindow($"npc-{bind.UnitId}", () => { _main.Hud.OpenNpcDialog("npc_giang_ho", bind.Name, bind.UnitId); return _main.Ui.Windows.Get("npc"); });
    }

    /// <summary>Các màn con của bảng NPC: bán đồ, cường hóa, nhiệm vụ, Sư Môn, lưới cửa hàng, Xa Phu.</summary>
    private void AddAuditNpcViews()
    {
        var npcs = _main.Content.NpcCatalog.NpcsByUnitId.Values;
        foreach (var (option, name) in new[] { (12, "ban"), (13, "cuong-hoa"), (1, "nhiem-vu"), (50, "su-mon") })
        {
            if (npcs.FirstOrDefault(n => n.MenuOptionIds.Contains(option)) is not { } npc) { GD.Print($"[UI_AUDIT] npc-{name}: không NPC nào có mục {option}"); continue; }
            string title = _main.Content.NpcCatalog.GetMenuOption(option)!.Title;
            string npcId = option == 1 ? _main.Content.Npcs.Values.OrderByDescending(n => n.QuestIds.Count).First().Id : "npc_giang_ho";
            AddAuditWindow($"npc-{name}", () =>
            {
                _main.Hud.OpenNpcDialog(npcId, npc.Name, npc.UnitId);
                var w = _main.Ui.Windows.Get("npc");
                Press(w, title);
                return w;
            });
        }
        foreach (var npc in npcs.Where(n => n.ShopType == 2 && !XaPhuAreas.IsCoachman(n.UnitId)).OrderByDescending(n => n.PointLabel.Length).Take(1).Concat(npcs.Where(n => XaPhuAreas.IsCoachman(n.UnitId)).Take(1)))
            AddAuditWindow($"npc-shop-{npc.UnitId}", () => { _main.Hud.OpenNpcDialog("npc_giang_ho", npc.Name, npc.UnitId); return _main.Ui.Windows.Get("npc"); });
    }

    /// <summary>Bấm nút có chữ bắt đầu như vậy (chữ nằm trên nút hoặc trong nhãn bên trong nút).</summary>
    private static void Press(Node? window, string text)
    {
        var button = window?.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(b => b.Text.StartsWith(text) || b is HudButton h && h.Caption.StartsWith(text)
            || b.GetChildren().OfType<RichTextLabel>().Any(r => r.GetParsedText().TrimStart('-', ' ').StartsWith(text)));
        if (button == null) GD.Print($"[UI_AUDIT] không thấy nút \"{text}\"");
        else button.EmitSignal(BaseButton.SignalName.Pressed);
    }

#if DEBUG
    private void AddAuditChat()
    {
        _steps.Add(("", () =>
        {
            _main.Ui.Windows.CloseAll();
            foreach (var error in _main.Net.RunRewardChatDemo()) GD.Print($"[UI_AUDIT] chat LỖI {error}");
        }, 1));
        var chat = _main.Hud.NewHud!.Chat;
        for (int i = 0; i < 5; i++)
        {
            int tab = i;
            _steps.Add(("", () => chat.FindChildren("*", "TabBar", true, false).OfType<TabBar>().First().CurrentTab = tab, 0.4));
            _steps.Add(($"chat-{tab}", () => ReportAudit($"chat-{tab}", chat), 0.1));
        }
        AddAuditWindow("dungeon_result-drops", () => _main.Ui.Windows.Open("dungeon_result"));
        _steps.Add(("", () => ToastService.Show("Bấm vào lựa chọn để mở cửa hàng, nâng cấp, bán đồ hoặc vào phụ bản. Trong cửa hàng 5×4: rê chuột xem chi tiết, bấm trái mua/chế tạo, giữ Shift + bấm để mua x10."), 0.5));
        _steps.Add(("toast", () => ReportAudit("toast", ToastService.Instance!), 0.1));
    }
#endif

    private static void ReportAudit(string name, Control root)
    {
        var issues = UiLayoutAudit.Check(root);
        GD.Print($"[UI_AUDIT] {name}: {issues.Count} lỗi, kích thước {root.Size}");
        foreach (var issue in issues.Distinct().Take(25)) GD.Print($"[UI_AUDIT]   {name} {issue}");
    }
}
