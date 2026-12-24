using System;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Bảng Đồng Hành (F8 của map gốc): con đang xuất chiến và chỉ số nó cho, 6 ô kỹ năng (bấm để xóa, trả sách),
/// 4 ô Chân Nguyên (bấm để chọn) cùng các nút xuất chiến, giải tán, thu hồi.
/// </summary>
public partial class CompanionWindow : GameWindow
{
    private const int SkillSlots = 6, EssenceSlots = 4;
    private readonly MainController _main;
    private readonly ItemSlot[] _skills = new ItemSlot[SkillSlots], _essences = new ItemSlot[EssenceSlots];
    private ItemSlot _portrait = null!;
    private Label _title = null!, _info = null!, _picked = null!;
    private Button _deploy = null!, _dissolve = null!, _recall = null!;
    private int _selected = -1;

    public CompanionWindow(MainController main)
    {
        _main = main;
        WindowId = "companion"; WindowTitle = "Đồng Hành";
        HelpText = "Đồng hành không đánh quái, chỉ cho chủ nhân chỉ số khi đang xuất chiến. Trứng Linh Thú nở ra Chân Nguyên, giữ được tối đa 4 con. Con mới xuất chiến kế thừa cấp và linh lực của con trước. Từ cấp 4 mỗi cấp mở một ô kỹ năng, học bằng Sách Kỹ Năng Đồng Hành. Muốn thu hồi thì phải xóa hết kỹ năng trước, sách sẽ trả về hành trang. Tiến cấp ở Vân Du Chân Nhân.";
        SetContentSize(new Vector2(400, 430));
    }

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        _portrait = new ItemSlot(64) { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _title = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.GoldBright, true);
        _info = ScreenKit.Text("", VlktTheme.FontTiny, UiColors.Text);
        _info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.AddChild(_title); text.AddChild(_info);
        top.AddChild(_portrait); top.AddChild(text);
        v.AddChild(top);

        v.AddChild(Heading("Kỹ năng (bấm để xóa và lấy lại sách)"));
        v.AddChild(Row(_skills, 48, i => ForgetSkill(i), SkillTip));
        v.AddChild(Heading("Chân Nguyên (bấm để chọn)"));
        v.AddChild(Row(_essences, 56, i => { _selected = _selected == i ? -1 : i; Refresh(); }, EssenceTip));
        _picked = ScreenKit.Text("", VlktTheme.FontTiny, UiColors.TextDim, false, HorizontalAlignment.Center);
        v.AddChild(_picked);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 8);
        _deploy = ScreenKit.Small("Xuất chiến", () => Do("deploy", _selected), 110);
        _dissolve = ScreenKit.Small("Giải tán", AskDissolve, 110);
        _recall = ScreenKit.Small("Thu hồi", () => Do("recall", 0), 110);
        buttons.AddChild(_deploy); buttons.AddChild(_dissolve); buttons.AddChild(_recall);
        v.AddChild(buttons);
        Body.AddChild(v);
    }

    private static Label Heading(string text) => ScreenKit.Text(text, VlktTheme.FontTiny, UiColors.Accent, true, HorizontalAlignment.Center);

    private static HBoxContainer Row(ItemSlot[] slots, float size, Action<int> click, Func<int, string> tip)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 6);
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i] = new ItemSlot(size) { LeftClicked = () => click(index), TooltipProvider = () => tip(index) };
            row.AddChild(slots[i]);
        }
        return row;
    }

    private ProgressionState? State => _main.Net.LocalSession?.Progression;

    private void Do(string op, int index)
    {
        _main.Net.DoUiAction("companion", op, "", index);
        _selected = -1;
        Refresh();
    }

    private void ForgetSkill(int i)
    {
        if (State?.CompanionTraining is not { Active: not null } t || i >= t.Skills.Count) return;
        ConfirmDialog.Ask($"Xóa kỹ năng {CompanionSpecies.Skills[t.Skills[i] - 1].Name}? Sách kỹ năng sẽ trả về hành trang.", () => Do("forget", i), "Xóa");
    }

    private void AskDissolve()
    {
        int slot = _selected;
        if (State is not { } p || slot < 0 || slot >= p.CompanionEssences.Count) return;
        var core = p.CompanionEssences[slot];
        ConfirmDialog.Ask($"Giải tán {CompanionSpecies.Get(core.Type)?.Name} (tư chất {core.Aptitude})? Không lấy lại được.", () => Do("dissolve", slot), "Giải tán");
    }

    private string SkillTip(int i)
    {
        if (State?.CompanionTraining is not { Active: not null } t) return "";
        if (i < t.Skills.Count)
        {
            var (name, effect) = CompanionSpecies.Skills[t.Skills[i] - 1];
            return $"[b]{name}[/b]\n{effect}\n[color=#9fb5b0]Bấm để xóa và lấy lại sách.[/color]";
        }
        return i < t.SkillSlots ? "Ô trống: dùng Sách Kỹ Năng Đồng Hành để học." : $"Mở khi đồng hành đạt cấp {i + 4}.";
    }

    private string EssenceTip(int i)
    {
        if (State is not { } p || i >= p.CompanionEssences.Count) return "Ô trống: dùng Trứng Linh Thú để nhận Chân Nguyên.";
        var core = p.CompanionEssences[i];
        var kind = CompanionSpecies.Get(core.Type)!;
        return $"[b]{kind.Name}[/b]\nCăn cốt: {CompanionSpecies.AttributeNames[kind.Attribute]}\nTư chất: {core.Aptitude}/120";
    }

    public override void Refresh()
    {
        if (State is not { } p || _title == null) return;
        var t = p.CompanionTraining;
        var kind = t.Active == null ? null : CompanionSpecies.Get(t.Active.Type);
        if (kind == null) _portrait.SetEmpty();
        else _portrait.SetContent(UiAssets.Load(kind.Icon), kind.Name[..1], UiColors.GoldBright);
        _title.Text = kind?.Name ?? "Chưa có đồng hành xuất chiến";
        _info.Text = t.Active == null ? "Chọn một Chân Nguyên bên dưới rồi bấm Xuất chiến." : InfoText(t, t.Active);

        for (int i = 0; i < SkillSlots; i++)
        {
            bool has = t.Active != null && i < t.Skills.Count;
            if (has) _skills[i].SetContent(UiAssets.Load(CompanionSpecies.SkillIcon(t.Skills[i])), "", UiColors.GoldBright);
            else _skills[i].SetEmpty();
            _skills[i].SetLocked(t.Active == null || !has && i >= t.SkillSlots);
        }
        var bag = p.CompanionEssences;
        if (_selected >= bag.Count) _selected = -1;
        for (int i = 0; i < EssenceSlots; i++)
        {
            if (i < bag.Count && CompanionSpecies.Get(bag[i].Type) is { } s) _essences[i].SetContent(UiAssets.Load(s.Icon), s.Name[..1], UiColors.Jade);
            else _essences[i].SetEmpty();
            _essences[i].SetSelected(i == _selected);
        }
        var picked = _selected >= 0 ? bag[_selected] : null;
        _picked.Text = picked == null ? $"{bag.Count}/{EssenceSlots} Chân Nguyên" : $"{CompanionSpecies.Get(picked.Type)?.Name}, tư chất {picked.Aptitude}/120";
        _deploy.Disabled = picked == null || t.Active != null;
        _dissolve.Disabled = picked == null;
        _recall.Disabled = t.Active == null;
    }

    private static string InfoText(CompanionTraining t, CompanionEssence core)
    {
        string attribute = CompanionSpecies.AttributeNames[Math.Clamp(t.Attribute, 0, 4)];
        var lines = new System.Collections.Generic.List<string>
        {
            $"Cấp {t.Level}/9 · Tư chất {core.Aptitude}/120 · Căn cốt {attribute}",
            t.Level < 9 ? $"Linh lực {UiTextFormatter.Number(t.Spirit)}/{UiTextFormatter.Number(t.Level * 1000)}" : "Đã đạt cấp tối đa",
            $"{attribute} +{core.Aptitude + (15 + core.Aptitude / 10) * t.Level} · Kinh nghiệm luyện cấp +20%",
        };
        if (t.Level >= 2) lines.Add("Giảm 20% thời gian thu thập" + (t.Level >= 3 ? " · Tất cả thuộc tính +40" : ""));
        if (t.SkillSlots > 0) lines.Add($"Học được {t.SkillSlots} kỹ năng, tối đa {CompanionTraining.AdvancedSkillCap(core.Aptitude)} cao cấp");
        return string.Join('\n', lines);
    }
}
