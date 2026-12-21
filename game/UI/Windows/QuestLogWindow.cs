using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>
/// Sổ Nhiệm Vụ (J) chuẩn VLKT 2.396:
/// luôn hiển thị ĐẦY ĐỦ tất cả nhiệm vụ có thể nhận, đang làm, đã xong và các chuỗi nhiệm vụ kinh điển
/// (Nhiệm Vụ Tân Thủ, Nhiệm Vụ Hoàng Kim, Nhiệm Vụ Thế Giới) kèm NPC hướng dẫn, tiến độ và phần thưởng.
/// </summary>
public partial class QuestLogWindow : GameWindow
{
    private sealed record ClassicQuestEntry(string Id, string Group, string Title, string NpcName, string ZoneName, int ReqLevel, string Guide, string RewardSummary);

    private static readonly ClassicQuestEntry[] ClassicCatalog =
    {
        // Nhiệm Vụ Hoàng Kim (chuẩn VLKT 2.396)
        new("hk_than_the", "hoang_kim", "Thân Thế Chi Mê", "Dã Tẩu", "Biện Kinh", 10, "Tìm gặp Dã Tẩu tại Biện Kinh để điều tra manh mối thân thế và nhận bí kíp sơ nhập.", "Kinh Nghiệm · Bạc · Trang bị Lam"),
        new("hk_vi_nuoc", "hoang_kim", "Vì Nước Vì Dân", "Tướng Quân Biện Kinh", "Biện Kinh", 20, "Hỗ trợ quân Tống đẩy lùi gian tế và tiễu trừ sơn tặc ở Ngoại Ô Biện Kinh.", "Kinh Nghiệm · Công Trạng · Bạc"),
        new("hk_hanh_hiep", "hoang_kim", "Hành Hiệp Trượng", "Sứ Giả Tàng Kiếm", "Biện Kinh", 30, "Vượt qua thử thách Tàng Kiếm Sơn Trang lần đầu để chứng tỏ bản lĩnh giang hồ.", "Tích Lũy Tàng Kiếm · Rương Trang Bị"),
        new("hk_thien_mon", "hoang_kim", "Thiên Môn Trận", "Mục Quế Anh", "Nhạn Môn Quan", 40, "Phá giải bát quái Thiên Môn Trận, tiêu diệt tướng lĩnh địch tại tiền tuyến.", "Kinh Nghiệm lớn · Quân Công · Đá Khảm"),
        new("hk_lan_theo", "hoang_kim", "Lần Theo Dấu Vết", "Bao Chửng", "Biện Kinh", 50, "Truy tìm tung tích thích khách và thu hồi mật thư thất lạc.", "Kinh Nghiệm · Bạc · Chân Khí"),
        new("hk_hoang_thanh", "hoang_kim", "Hoàng Thành Tranh", "Triệu Phổ", "Biện Kinh", 60, "Bảo vệ Hoàng Thành trước đợt tập kích của cao thủ hắc đạo.", "Kinh Nghiệm · Kim Nguyên Bảo · Điểm Kinh Mạch"),
        new("hk_phong_do", "hoang_kim", "Phong Đô Quỷ", "Đạo Sĩ Thanh Vân", "Phong Đô", 70, "Thanh trừ oán khí và hạ gục Quỷ Vương tại Phong Đô Quỷ Thành.", "Trang bị Hoàng Kim · Linh Phách Đơn"),
        new("hk_phuong_tuong", "hoang_kim", "Phượng Tường Chi", "Tổng Binh Phượng Tường", "Phượng Tường", 80, "Hộ tống lương thảo và giải vây thành Phượng Tường.", "Kinh Nghiệm · Tẩy Tâm Luyện Lô · Danh Vọng"),

        // Nhiệm Vụ Thế Giới (chuẩn VLKT 2.396)
        new("tg_dan_chieu", "the_gioi", "Dán Chiếu Thư", "Nha Dịch Biện Kinh", "Biện Kinh", 5, "Nhận chiếu thư tại Nha Dịch và dán tại các cổng thành Biện Kinh.", "500 Kinh Nghiệm · 200 Bạc"),
        new("tg_trung_tri", "the_gioi", "Trừng Trị Côn Đồ", "Chủ Quán Trọ", "Ngoại Ô Biện Kinh", 8, "Đánh đuổi nhóm côn đồ quấy phá thương nhân tại cửa Nam Biện Kinh.", "1.200 Kinh Nghiệm · 400 Bạc"),
        new("tg_duoi_ho", "the_gioi", "Đuổi Hổ Trị Bệnh", "Chủ Tiệm Dược Phẩm", "Linh Bảo Sơn", 15, "Thu thập thảo dược quý và xua đuổi mãnh hổ quanh chân núi.", "2.000 Kinh Nghiệm · Dược Phẩm Cao Cấp"),
        new("tg_ao_long_cao", "the_gioi", "Áo Lông Cáo", "Thợ May Biện Kinh", "Hoa Sơn", 22, "Thu thập 10 bộ lông hồ ly trắng để may áo ấm cho dân làng.", "3.000 Kinh Nghiệm · Y Phục Lục"),
        new("tg_gian_te", "the_gioi", "Gian Tế", "Tuần Tra Thành", "Biện Kinh", 28, "Phát hiện và hạ gục kẻ khả nghi cải trang quanh khu vực Tàng Kiếm.", "4.500 Kinh Nghiệm · 1.000 Bạc"),
        new("tg_manh_dong", "the_gioi", "Tìm Mảnh Đồng", "Thợ Rèn Biện Kinh", "Ngoại Ô Biện Kinh", 35, "Thu thập mảnh đồng cổ từ quái tinh anh để rèn binh khí.", "6.000 Kinh Nghiệm · Nguyên Liệu Rèn"),
        new("tg_da_voi", "the_gioi", "Da Voi", "Thương Nhân Tây Vực", "Tây Vực", 45, "Thu thập da voi rừng chế tác giáp hộ thân hạng nặng.", "8.500 Kinh Nghiệm · Đá Cường Hoá"),
    };

    private readonly MainController _main;
    private VBoxContainer _treeList = null!;
    private VBoxContainer _detailBox = null!;
    private string _selectedId = "";
    private string _quickGuideKey = "";

    public QuestLogWindow(MainController main)
    {
        _main = main;
        WindowId = "quests"; WindowTitle = "Nhiệm Vụ"; HotkeyHint = "J";
        HelpText = "Danh sách trái hiển thị toàn bộ nhiệm vụ có thể làm, đang làm và đã xong. Bấm từng mục để xem NPC hướng dẫn, tiến độ và phần thưởng.";
        SetContentSize(new Vector2(630, 560));
    }

    public static string RewardText(QuestDefinition q, ContentDatabase c)
    {
        var sb = new StringBuilder("Thưởng: ");
        var parts = new List<string>();
        if (q.RewardExp > 0) parts.Add($"{UiTextFormatter.Number(q.RewardExp)} kinh nghiệm");
        if (q.RewardSilver > 0) parts.Add($"{UiTextFormatter.Number(q.RewardSilver)} bạc");
        if (q.RewardSuMonPoints > 0) parts.Add($"{q.RewardSuMonPoints} điểm sư môn");
        foreach (var id in q.RewardItems) parts.Add(c.Items.TryGetValue(id, out var it) ? it.Name : "vật phẩm");
        return parts.Count == 0 ? "Thưởng: không" : sb.Append(string.Join(", ", parts)).ToString();
    }

    protected override void Build()
    {
        var split = new HBoxContainer();
        split.AddThemeConstantOverride("separation", 8);
        Body.AddChild(split);

        // Cột trái: Danh sách đầy đủ Nhiệm Vụ
        var leftCard = new PanelContainer { ThemeTypeVariation = "InsetPanel", CustomMinimumSize = new Vector2(262, 0) };
        var leftV = new VBoxContainer();
        leftV.AddThemeConstantOverride("separation", 6);
        leftV.AddChild(ScreenKit.Text("Nhiệm Vụ", VlktTheme.FontBody, UiColors.GoldBright, true, HorizontalAlignment.Center));
        leftV.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.45f), CustomMinimumSize = new Vector2(0, 1) });
        var sc = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _treeList = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _treeList.AddThemeConstantOverride("separation", 2);
        sc.AddChild(_treeList);
        leftV.AddChild(sc);
        leftCard.AddChild(leftV);
        split.AddChild(leftCard);

        // Cột phải: Thông Tin chi tiết + 3 nút nhanh
        var rightCard = new PanelContainer { ThemeTypeVariation = "InsetPanel", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var rightV = new VBoxContainer();
        rightV.AddThemeConstantOverride("separation", 6);
        rightV.AddChild(ScreenKit.Text("Thông Tin", VlktTheme.FontBody, UiColors.GoldBright, true, HorizontalAlignment.Center));
        rightV.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.45f), CustomMinimumSize = new Vector2(0, 1) });

        var detailScroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _detailBox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _detailBox.AddThemeConstantOverride("separation", 8);
        detailScroll.AddChild(_detailBox);
        rightV.AddChild(detailScroll);

        rightV.AddChild(new ColorRect { Color = new Color(UiColors.Jade, 0.35f), CustomMinimumSize = new Vector2(0, 1) });
        var quickBox = new VBoxContainer();
        quickBox.AddThemeConstantOverride("separation", 4);
        quickBox.AddChild(MakeQuickBtn("[ Nhiệm Vụ Dã Tẩu ]", "da_tau"));
        quickBox.AddChild(MakeQuickBtn("[ Nhiệm Vụ Sư Môn ]", "su_mon"));
        quickBox.AddChild(MakeQuickBtn("[ Nhiệm Vụ Bang Hội ]", "bang_hoi"));
        rightV.AddChild(quickBox);

        rightCard.AddChild(rightV);
        split.AddChild(rightCard);
    }

    private Button MakeQuickBtn(string text, string key)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 30), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.AddThemeColorOverride("font_color", UiColors.GoldBright);
        b.Pressed += () => { _quickGuideKey = key; _selectedId = ""; Refresh(); };
        return b;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _treeList == null) return;
        foreach (var c in _treeList.GetChildren()) { _treeList.RemoveChild(c); c.QueueFree(); }
        foreach (var c in _detailBox.GetChildren()) { _detailBox.RemoveChild(c); c.QueueFree(); }

        var allDbQuests = _main.Content.Quests.Values.OrderBy(q => q.ReqLevel).ToList();
        var progressById = s.Quests.ToDictionary(q => q.QuestId);

        // Tự chọn nhiệm vụ đầu tiên đang làm hoặc có thể nhận để khung Thông Tin không bao giờ trống
        if (string.IsNullOrEmpty(_selectedId) && string.IsNullOrEmpty(_quickGuideKey) && !TanThuRules.IsDone(s.Progression.Repeatable))
            _selectedId = TanThuChainId;
        if (string.IsNullOrEmpty(_selectedId) && string.IsNullOrEmpty(_quickGuideKey))
        {
            var firstActive = allDbQuests.FirstOrDefault(q => progressById.TryGetValue(q.Id, out var p) && !p.TurnedIn);
            var firstAvail = allDbQuests.FirstOrDefault(q => !progressById.ContainsKey(q.Id));
            _selectedId = firstActive?.Id ?? firstAvail?.Id ?? allDbQuests.FirstOrDefault()?.Id ?? ClassicCatalog[0].Id;
        }

        // 1. Nhiệm Vụ Tân Thủ (từ dữ liệu game thật — luôn hiển thị cả Có thể nhận, Đang làm, Đã xong)
        _treeList.AddChild(ScreenKit.Text("Nhiệm Vụ Tân Thủ:", VlktTheme.FontSmall, UiColors.GoldBright, true));
        AddTanThuChainButton(s);
        foreach (var q in allDbQuests)
        {
            progressById.TryGetValue(q.Id, out var prog);
            bool selected = _selectedId == q.Id;
            string prefix;
            Color col;
            if (prog != null && prog.TurnedIn) { prefix = "✔ "; col = UiColors.TextDim; }
            else if (prog != null && prog.Completed) { prefix = "★ "; col = UiColors.Good; }
            else if (prog != null) { prefix = "▶ "; col = UiColors.GoldBright; }
            else if (s.Entity.Level >= q.ReqLevel) { prefix = "! "; col = UiColors.Link; }
            else { prefix = "▸ "; col = UiColors.TextDim; }

            AddTreeButton(q.Id, prefix + q.Title, selected ? UiColors.GoldBright : col, selected);
        }

        // 2. Nhiệm Vụ Hoàng Kim
        _treeList.AddChild(ScreenKit.Text("Nhiệm Vụ Hoàng Kim:", VlktTheme.FontSmall, UiColors.GoldBright, true));
        foreach (var cq in ClassicCatalog.Where(c => c.Group == "hoang_kim"))
        {
            bool selected = _selectedId == cq.Id;
            bool unlocked = s.Entity.Level >= cq.ReqLevel;
            AddTreeButton(cq.Id, "▸ " + cq.Title, selected ? UiColors.GoldBright : unlocked ? UiColors.Text : UiColors.TextDim, selected);
        }

        // 3. Nhiệm Vụ Thế Giới
        _treeList.AddChild(ScreenKit.Text("Nhiệm Vụ Thế Giới:", VlktTheme.FontSmall, UiColors.GoldBright, true));
        foreach (var cq in ClassicCatalog.Where(c => c.Group == "the_gioi"))
        {
            bool selected = _selectedId == cq.Id;
            bool unlocked = s.Entity.Level >= cq.ReqLevel;
            AddTreeButton(cq.Id, "▸ " + cq.Title, selected ? UiColors.GoldBright : unlocked ? UiColors.Text : UiColors.TextDim, selected);
        }

        // Cột phải: Thông Tin chi tiết
        if (!string.IsNullOrEmpty(_quickGuideKey))
            RenderQuickGuide(_quickGuideKey);
        else if (_selectedId == TanThuChainId)
            RenderTanThuChainDetail(s);
        else if (_main.Content.Quests.TryGetValue(_selectedId, out var dbQuest))
            RenderRealQuestDetail(dbQuest, progressById.GetValueOrDefault(dbQuest.Id), s);
        else
        {
            var cq = ClassicCatalog.FirstOrDefault(x => x.Id == _selectedId);
            if (cq != null) RenderClassicQuestDetail(cq, s);
        }
    }

    private void AddTreeButton(string id, string label, Color color, bool selected)
    {
        var b = new Button
        {
            Text = label,
            Alignment = HorizontalAlignment.Left,
            Flat = !selected,
            CustomMinimumSize = new Vector2(0, 26),
            FocusMode = FocusModeEnum.None,
            ClipText = true
        };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        b.AddThemeColorOverride("font_color", color);
        b.Pressed += () => { _selectedId = id; _quickGuideKey = ""; Refresh(); };
        _treeList.AddChild(b);
    }

    private void RenderRealQuestDetail(QuestDefinition q, QuestProgress? prog, PlayerSession s)
    {
        _detailBox.AddChild(ScreenKit.Text(q.Title, VlktTheme.FontBody + 2, UiColors.GoldBright, true));

        // Nhãn trạng thái rõ ràng
        string statusText;
        Color statusColor;
        if (prog != null && prog.TurnedIn) { statusText = "Trạng thái: Đã hoàn thành"; statusColor = UiColors.TextDim; }
        else if (prog != null && prog.Completed) { statusText = "Trạng thái: Đủ điều kiện — Quay lại NPC trả nhiệm vụ!"; statusColor = UiColors.Good; }
        else if (prog != null) { statusText = "Trạng thái: Đang thực hiện"; statusColor = UiColors.GoldBright; }
        else if (s.Entity.Level >= q.ReqLevel) { statusText = $"Trạng thái: Có thể nhận ngay (yêu cầu Cấp {q.ReqLevel})"; statusColor = UiColors.Link; }
        else { statusText = $"Trạng thái: Chưa đủ cấp (cần Cấp {q.ReqLevel})"; statusColor = UiColors.Warn; }
        _detailBox.AddChild(ScreenKit.Text(statusText, VlktTheme.FontSmall, statusColor, true));

        var npcDef = _main.Content.Npcs.GetValueOrDefault(q.GiverNpcId);
        string npcName = npcDef?.Name ?? "Sứ Giả Tân Thủ";
        string zoneName = npcDef != null ? UiTextFormatter.Zone(npcDef.ZoneId) : "Biện Kinh";
        var npcLbl = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        string actionHint = prog == null ? "tiếp nhận nhiệm vụ" : prog.Completed ? "trả nhiệm vụ và nhận thưởng" : "báo cáo khi hoàn thành";
        npcLbl.Text = $"Tới gặp [color=#{UiColors.Hex(UiColors.Good)}][b]{npcName}[/b][/color] ({zoneName}) để {actionHint}.";
        _detailBox.AddChild(npcLbl);

        var desc = ScreenKit.Text(q.Description, VlktTheme.FontSmall, UiColors.Text, false);
        desc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(desc);

        _detailBox.AddChild(ScreenKit.Text("Mục tiêu:", VlktTheme.FontSmall, UiColors.Accent, true));
        foreach (var o in q.Objectives)
        {
            string key = $"{o.Kind}:{o.TargetId}";
            int have = prog == null ? 0 : System.Math.Min(prog.Counts.GetValueOrDefault(key, prog.Counts.GetValueOrDefault(o.TargetId, 0)), o.RequiredCount);
            bool ok = prog != null && (prog.TurnedIn || have >= o.RequiredCount);
            _detailBox.AddChild(ScreenKit.Text($"  {(ok ? "✔" : "•")} {ObjectiveName(o)}: {have}/{o.RequiredCount}", VlktTheme.FontSmall, ok ? UiColors.Good : UiColors.Text, false));
        }

        var rew = ScreenKit.Text(RewardText(q, _main.Content), VlktTheme.FontSmall, UiColors.GoldBright, false);
        rew.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(rew);

        if (npcDef != null)
        {
            var talkBtn = ScreenKit.Small($"Gặp {npcName}", () => _main.Hud.OpenNpcDialog(npcDef.Id), 170);
            _detailBox.AddChild(talkBtn);
        }
    }

    private void RenderClassicQuestDetail(ClassicQuestEntry cq, PlayerSession s)
    {
        _detailBox.AddChild(ScreenKit.Text(cq.Title, VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        bool unlocked = s.Entity.Level >= cq.ReqLevel;
        _detailBox.AddChild(ScreenKit.Text(
            unlocked ? $"Yêu cầu: Cấp {cq.ReqLevel} (Đã đạt)" : $"Yêu cầu: Cấp {cq.ReqLevel} (Chưa đủ cấp)",
            VlktTheme.FontSmall, unlocked ? UiColors.Good : UiColors.Warn, true));

        var npcLbl = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        npcLbl.Text = $"Tới gặp [color=#{UiColors.Hex(UiColors.Good)}][b]{cq.NpcName}[/b][/color] tại [color=#{UiColors.Hex(UiColors.Link)}]{cq.ZoneName}[/color] để tiếp nhận nhiệm vụ.";
        _detailBox.AddChild(npcLbl);

        var guide = ScreenKit.Text("Hướng dẫn: " + cq.Guide, VlktTheme.FontSmall, UiColors.Text, false);
        guide.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(guide);

        var rew = ScreenKit.Text("Phần thưởng: " + cq.RewardSummary, VlktTheme.FontSmall, UiColors.GoldBright, false);
        rew.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(rew);

        var mapBtn = ScreenKit.Small("Mở Bản Đồ", () => _main.Ui.Windows.Open("map"), 130);
        _detailBox.AddChild(mapBtn);
    }

    private void RenderQuickGuide(string key)
    {
        var (title, npc, desc) = key switch
        {
            "da_tau" => ("Nhiệm Vụ Dã Tẩu", "Dã Tẩu (Biện Kinh)", "Chuỗi nhiệm vụ tuần hoàn giúp nhận Kinh Nghiệm, Bạc và Tích Lũy liên tục mỗi ngày."),
            "su_mon" => ("Nhiệm Vụ Sư Môn", "Chưởng Môn / Sứ Giả Sư Môn", "Hoàn thành nhiệm vụ môn phái để tăng Điểm Sư Môn, đổi trang bị và bí kíp trấn phái."),
            _ => ("Nhiệm Vụ Bang Hội", "Sứ Giả Bang Hội", "Tới gặp Sứ Giả Bang Hội tiếp nhận nhiệm vụ cống hiến để nâng cấp Bang Hội và nhận Lệnh Bài."),
        };
        _detailBox.AddChild(ScreenKit.Text(title, VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        var npcLbl = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        npcLbl.Text = $"Tới gặp [color=#{UiColors.Hex(UiColors.Good)}][b]{npc}[/b][/color] tiếp nhận nhiệm vụ.";
        _detailBox.AddChild(npcLbl);
        var d = ScreenKit.Text(desc, VlktTheme.FontSmall, UiColors.Text, false);
        d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(d);
    }

    private string ObjectiveName(QuestObjectiveDef o) => o.Kind switch
    {
        "kill" => "Hạ " + (_main.Content.Mobs.GetValueOrDefault(o.TargetId)?.Name ?? "quái"),
        "collect" => "Thu thập " + (_main.Content.Items.GetValueOrDefault(o.TargetId)?.Name ?? "vật phẩm"),
        "talk" => "Gặp " + (_main.Content.Npcs.GetValueOrDefault(o.TargetId)?.Name ?? "NPC"),
        "dungeon" => "Hoàn thành " + UiTextFormatter.Dungeon(_main.Content, o.TargetId),
        _ => "Mục tiêu",
    };
}
