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
    /// <summary>Chuỗi cốt truyện JASS: Hoàng Kim (z_J) và Thế Giới.</summary>
    private static readonly int[] HoangKimChains = { 1, 2, 3, 4, 5, 6, 7, 18 };
    private static readonly int[] TheGioiChains = { 8, 9, 10, 11, 12, 13, 14 };

    private readonly MainController _main;
    private VBoxContainer _treeList = null!;
    private VBoxContainer _detailBox = null!;
    private string _selectedId = "";
    private string _quickGuideKey = "";
    private readonly Dictionary<string, Button> _quickButtons = new();

    public QuestLogWindow(MainController main)
    {
        _main = main;
        WindowId = "quests"; WindowTitle = "Nhiệm Vụ";
        HelpText = "Danh sách trái hiển thị toàn bộ nhiệm vụ có thể làm, đang làm và đã xong. Bấm từng mục để xem NPC hướng dẫn, tiến độ và phần thưởng.";
        SetContentSize(new Vector2(630, 560));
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
        quickBox.AddChild(MakeQuickBtn("[ Hiệp Khách Hành ]", "hkh"));
        rightV.AddChild(quickBox);

        rightCard.AddChild(rightV);
        split.AddChild(rightCard);
    }

    private Button MakeQuickBtn(string text, string key)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 30), FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        _quickButtons[key] = b;
        b.Pressed += () => { _quickGuideKey = key; _selectedId = ""; Refresh(); };
        return b;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _treeList == null) return;
        foreach (var c in _treeList.GetChildren()) { _treeList.RemoveChild(c); c.QueueFree(); }
        foreach (var c in _detailBox.GetChildren()) { _detailBox.RemoveChild(c); c.QueueFree(); }

        foreach (var (key, button) in _quickButtons)
            button.AddThemeColorOverride("font_color", RepeatableQuestAvailability.CanTake(key, s.Entity, s.Progression) ? UiColors.GoldBright : UiColors.TextDim);

        // Tự chọn nhiệm vụ đầu tiên đang làm hoặc có thể nhận để khung Thông Tin không bao giờ trống
        if (string.IsNullOrEmpty(_selectedId) && string.IsNullOrEmpty(_quickGuideKey) && !TanThuRules.IsDone(s.Progression.Repeatable))
            _selectedId = TanThuChainId;
        if (string.IsNullOrEmpty(_selectedId) && string.IsNullOrEmpty(_quickGuideKey)) _selectedId = "story:1";

        // 1. Nhiệm Vụ Tân Thủ (từ dữ liệu game thật — luôn hiển thị cả Có thể nhận, Đang làm, Đã xong)
        _treeList.AddChild(ScreenKit.Text("Nhiệm Vụ Tân Thủ:", VlktTheme.FontSmall, UiColors.GoldBright, true));
        AddTanThuChainButton(s);

        // 2-3. Nhiệm Vụ Hoàng Kim / Thế Giới: chuỗi cốt truyện chạy theo JASS (story-quests.json)
        void Chains(string header, int[] ids)
        {
            if (_main.Content.Story is not { } story) return;
            _treeList.AddChild(ScreenKit.Text(header, VlktTheme.FontSmall, UiColors.GoldBright, true));
            foreach (int c in ids)
            {
                if (!story.Chains.TryGetValue(c, out var def)) continue;
                string id = "story:" + c;
                int step = StoryQuestRules.GetStep(s.Progression, c);
                bool selected = _selectedId == id;
                bool open = StoryObjectives.CanStart(story, c, s.Progression, s.Entity.Level, s.Entity.ChuyenSinh);
                string prefix = step >= def.Steps ? "✔ " : step > 0 ? "▶ " : open ? "! " : "▸ ";
                // Chỉ nhiệm vụ nhận được ngay mới sáng vàng.
                Color col = open ? UiColors.GoldBright : step > 0 && step < def.Steps ? UiColors.Text : UiColors.TextDim;
                AddTreeButton(id, prefix + def.Name, col, selected);
            }
        }
        Chains("Nhiệm Vụ Hoàng Kim:", HoangKimChains);
        Chains("Nhiệm Vụ Thế Giới:", TheGioiChains);

        // Cột phải: Thông Tin chi tiết
        if (!string.IsNullOrEmpty(_quickGuideKey))
            RenderQuickGuide(_quickGuideKey);
        else if (_selectedId == TanThuChainId)
            RenderTanThuChainDetail(s);
        else if (_selectedId.StartsWith("story:") && int.TryParse(_selectedId[6..], out int chain))
            RenderStoryDetail(chain, s);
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

    private void RenderStoryDetail(int chain, PlayerSession s)
    {
        if (_main.Content.Story?.Chains.TryGetValue(chain, out var def) != true) return;
        int step = StoryQuestRules.GetStep(s.Progression, chain);
        _detailBox.AddChild(ScreenKit.Text(def!.Name, VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        bool open = StoryObjectives.CanStart(_main.Content.Story!, chain, s.Progression, s.Entity.Level, s.Entity.ChuyenSinh);
        string status = step >= def.Steps ? "Trạng thái: Đã hoàn thành"
            : step > 0 ? $"Trạng thái: Đang làm (bước {step}/{def.Steps})"
            : open ? "Trạng thái: Có thể nhận ngay" : "Trạng thái: Chưa nhận được";
        _detailBox.AddChild(ScreenKit.Text(status, VlktTheme.FontSmall, step >= def.Steps ? UiColors.TextDim : step > 0 || open ? UiColors.Good : UiColors.Warn, true));
        if (step == 0 && def.Npc != "")
        {
            var npcLbl = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
            npcLbl.Text = $"Tới gặp [color=#{UiColors.Hex(UiColors.Good)}][b]{def.Npc}[/b][/color] tại [color=#{UiColors.Hex(UiColors.Link)}]{def.Location}[/color] để tiếp nhận nhiệm vụ.";
            _detailBox.AddChild(npcLbl);
        }
        // Việc cần làm (kèm chỗ tới) đứng trước phần diễn biến để không phải cuộn mới thấy.
        if (step < def.Steps && _main.Hud.NewHud?.Quests.Guide is { } guide && _main.Content.Story is { } cat)
        {
            // Việc cần làm ở bước hiện tại (suy từ cây lệnh JASS): gặp ai, hạ gì, bao nhiêu, điều kiện cấp / chuyển sinh.
            var lines = StoryObjectives.Describe(cat, chain, s.Progression, s.Entity.Level, s.Entity.ChuyenSinh, guide.Context(s));
            if (lines.Count > 0)
            {
                _detailBox.AddChild(ScreenKit.Text(step == 0 ? "Cách nhận:" : "Việc cần làm:", VlktTheme.FontSmall, UiColors.Accent, true));
                foreach (var l in lines)
                {
                    string where = l.Done || l.Blocked ? "" : WhereText(l.Target);
                    var t = ScreenKit.Text($"  {(l.Done ? "✔" : "•")} {l.Text}{(where == "" ? "" : $" — {where}")}", VlktTheme.FontSmall, l.Done ? UiColors.Good : l.Blocked ? UiColors.Warn : UiColors.Text, false);
                    t.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                    _detailBox.AddChild(t);
                }
            }
        }
        for (int i = 0; i < System.Math.Min(step, def.StepText.Count); i++)
        {
            bool cur = i == step - 1 && step < def.Steps;
            var t = ScreenKit.Text((cur ? "▶ " : "✔ ") + StoryQuestRules.StripColor(def.StepText[i]), VlktTheme.FontSmall, cur ? UiColors.Text : UiColors.TextDim, false);
            t.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _detailBox.AddChild(t);
        }
    }

    /// <summary>Nơi của mục tiêu nhiệm vụ so với nhân vật đang chơi; rỗng khi không biết.</summary>
    private string WhereText(string? unit) =>
        unit != null && _main.Hud.NewHud?.Quests is { Guide: { } guide, PlayerPos: { } pos } && pos() is { } from
            ? guide.Where(unit, from)
            : "";

    private void RenderHiepKhach(PlayerSession s)
    {
        var st = s.Progression.HiepKhach;
        _detailBox.AddChild(ScreenKit.Text("Hiệp Khách Hành", VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        _detailBox.AddChild(ScreenKit.Text($"Điểm: {st.Points}   Nhận Linh Phách Đơn: {st.LinhPhachDon}/{HiepKhachHanhRules.MaxLinhPhachDon}", VlktTheme.FontSmall, UiColors.Accent, true));
        int reached = HiepKhachHanhRules.Reached(st.Points);
        for (int xc = 1; xc <= 7; xc++)
        {
            int k = xc;
            string name = HiepKhachHanhRules.ChestNames[xc - 1];
            if (xc <= st.Claimed) _detailBox.AddChild(ScreenKit.Text("✔ " + name, VlktTheme.FontSmall, UiColors.TextDim, false));
            else if (xc == st.Claimed + 1 && reached >= xc)
                _detailBox.AddChild(ScreenKit.Small("Nhận " + name, () => { _main.Net.DoUiAction("hkh", "claim", "", k); Refresh(); }, 230));
            else _detailBox.AddChild(ScreenKit.Text("▸ " + name, VlktTheme.FontSmall, UiColors.Text, false));
        }
        if (st.LinhPhachDon < HiepKhachHanhRules.MaxLinhPhachDon)
            _detailBox.AddChild(ScreenKit.Small($"Đổi Linh Phách Đơn ({(st.LinhPhachDon + 1) * 6} điểm)", () => { _main.Net.DoUiAction("hkh", "lpd"); Refresh(); }, 230));
        for (int fg = 1; fg <= 39; fg++)
        {
            var (max, pts) = HiepKhachHanhRules.Rule(fg);
            int n = st.Tasks.GetValueOrDefault(fg);
            _detailBox.AddChild(ScreenKit.Text($"{HiepKhachHanhRules.TaskNames[fg - 1]}: {n}/{max} (+{pts * n})", VlktTheme.FontSmall, n >= max ? UiColors.Good : UiColors.Text, false));
        }
    }

    private void RenderQuickGuide(string key)
    {
        if (key == "hkh" && _main.Net.LocalSession is { } hs) { RenderHiepKhach(hs); return; }
        var (title, npc, desc) = key switch
        {
            "da_tau" => ("Nhiệm Vụ Dã Tẩu", "Dã Tẩu", "Chuỗi nhiệm vụ tuần hoàn giúp nhận Kinh Nghiệm, Bạc và Tích Lũy liên tục mỗi ngày."),
            "su_mon" => ("Nhiệm Vụ Sư Môn", "Chưởng Môn / Sứ Giả Sư Môn", "Chọn 1 trong 3 nhiệm vụ: quét quái, săn thủ lĩnh hoặc hạ Tinh Anh. Đồng đội đứng gần có cùng mục tiêu được tính chung. Mỗi nhiệm vụ được 2 tích lũy và 4 điểm mốc quà. Không giới hạn số nhiệm vụ."),
            _ => ("Nhiệm Vụ Bang Hội", "Sứ Giả Bang Hội", "Tới gặp Sứ Giả Bang Hội tiếp nhận nhiệm vụ cống hiến để nâng cấp Bang Hội và nhận Lệnh Bài."),
        };
        _detailBox.AddChild(ScreenKit.Text(title, VlktTheme.FontBody + 2, UiColors.GoldBright, true));
        var npcLbl = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        string? unit = key switch
        {
            "da_tau" => RepeatableQuestTracker.DaTauNpcs,
            "su_mon" => _main.Net.LocalSession is { } me ? Core.SuMonTravel.MasterOf(me.Entity.SectId) : null,
            _ => RepeatableQuestTracker.GuildEnvoy,
        };
        string at = WhereText(unit);
        npcLbl.Text = $"Tới gặp [color=#{UiColors.Hex(UiColors.Good)}][b]{npc}[/b][/color]"
            + (at == "" ? "" : $" tại [color=#{UiColors.Hex(UiColors.Link)}]{at}[/color]") + " tiếp nhận nhiệm vụ.";
        _detailBox.AddChild(npcLbl);
        var d = ScreenKit.Text(desc, VlktTheme.FontSmall, UiColors.Text, false);
        d.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailBox.AddChild(d);
        if (key == "su_mon" && _main.Net.LocalSession is { } sm)
        {
            var st = sm.Progression.Repeatable;
            _detailBox.AddChild(ScreenKit.Text(SuMonRules.TaskText(_main.Net.BuildRepeatableEnv(sm)), VlktTheme.FontSmall, UiColors.Good, false));
            bool hunting = st.SuMonActive && st.SuMonRemaining > 0;
            _detailBox.AddChild(ScreenKit.Small(hunting ? "Tới bãi quái" : "Về sư môn", () => _main.Net.DoUiAction("su_mon_go", hunting ? "target" : "master"), 180));
        }
    }
}
