using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Net;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>
/// Thanh hành động (giữa-dưới): 2 ô thuốc (1, 2), 10 ô kỹ năng Q W E R D F Z X C T và nút Đồng Hành.
/// Ô G/S chỉ hiện khi nhánh phái có kỹ năng gán phím đó (để không mất chiêu nào). Kéo thả để đổi chỗ, lưu theo nhân vật.
/// </summary>
public partial class ActionBar : HBoxContainer
{
    public static readonly string[] MainKeys = { "Q", "W", "E", "R", "D", "F", "Z", "X", "C", "T" };
    private static readonly string[] ExtraKeys = { "G", "S" };
    private const float SlotSize = 48;

    public HotbarLayout Layout { get; set; } = new();
    public Action<string>? CastKey;
    public Action<string>? UseItem;
    public Action? ToggleCompanion;
    /// <summary>Chuột phải ô kỹ năng chính: bật/tắt tự động dùng khi đánh thường.</summary>
    public Action<string>? ToggleAutoCast;
    public Action? LayoutChanged;

    private readonly Dictionary<string, ItemSlot> _slots = new();
    private ItemSlot _hpPot = null!, _mpPot = null!;
    private Button _companion = null!;
    private ContentDatabase _content = null!;
    private List<SkillDefinition> _branchSkills = new();
    private string _branchKey = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);
        _hpPot = MakePotion("1", () => UseItem?.Invoke("pot_hp_1"));
        _mpPot = MakePotion("2", () => UseItem?.Invoke("pot_mp_1"));
        AddChild(new Control { CustomMinimumSize = new Vector2(8, 0), MouseFilter = MouseFilterEnum.Ignore });
        foreach (var k in MainKeys.Concat(ExtraKeys)) AddChild(MakeSkillSlot(k));
        _companion = new Button { Text = "Đồng\nhành", CustomMinimumSize = new Vector2(64, SlotSize), FocusMode = FocusModeEnum.None };
        _companion.AddThemeFontSizeOverride("font_size", VlktTheme.FontSmall);
        _companion.Pressed += () => ToggleCompanion?.Invoke();
        TooltipService.Attach(_companion, "[b]Đồng Hành[/b]\nGọi hoặc giải tán người bạn đồng hành.");
        AddChild(_companion);
    }

    private ItemSlot MakePotion(string key, Action use)
    {
        var s = new ItemSlot(SlotSize);
        s.SetHotkey(key);
        s.LeftClicked = use;
        AddChild(s);
        return s;
    }

    private ItemSlot MakeSkillSlot(string key)
    {
        var s = new ItemSlot(SlotSize) { Name = "Slot" + key };
        s.SetHotkey(Keybinds.Label("slot_" + key));
        Keybinds.Changed += () => { if (IsInstanceValid(s)) s.SetHotkey(Keybinds.Label("slot_" + key)); };
        s.LeftClicked = () => CastKey?.Invoke(key);
        s.RightClicked = () =>
        {
            string? id = Layout.Resolve(key, _branchSkills);
            if (id != null && HeroBasicAttackRules.IsAutoAttackSkill(id)) ToggleAutoCast?.Invoke(id);
        };
        s.CanDrop = d => d.Source is "skill" or "hotbar";
        s.Dropped = d => OnDropped(key, d);
        _slots[key] = s;
        return s;
    }

    public string? HotkeyFor(string skillId)
    {
        var key = _slots.Keys.FirstOrDefault(k => Layout.Resolve(k, _branchSkills) == skillId);
        return key == null ? null : Keybinds.Label("slot_" + key);
    }

    private void OnDropped(string slot, SlotDragData d)
    {
        if (d.Source == "hotbar" && d.Key == slot) return;
        string? skillId = d.Source == "hotbar" ? Layout.Resolve(d.Key, _branchSkills) : d.Key;
        if (skillId == null) return;
        Layout.Assign(slot, skillId, _branchSkills, _slots.Keys);
        LayoutChanged?.Invoke();
    }

    /// <summary>Cập nhật toàn bộ ô theo nhân vật, mục tiêu đang chọn (để tô đỏ khi ngoài tầm) và kho đồ.</summary>
    public void Refresh(PlayerSession s, ContentDatabase content, ActorInfoStore actors, string localKey, string selectedKey)
    {
        _content = content;
        var e = s.Entity;
        var sect = content.Sects.GetValueOrDefault(e.SectId);
        var branch = sect?.Branches.FirstOrDefault(b => b.Id == e.Branch) ?? sect?.Branches.FirstOrDefault();
        _branchSkills = branch == null ? new() : branch.SkillIds.Select(id => content.Skills.GetValueOrDefault(id)).Where(k => k != null).Select(k => k!).ToList();
        _branchKey = branch?.Id ?? "";

        var target = selectedKey.StartsWith("M_") ? actors.Get(selectedKey) : null;
        var me = actors.Get(localKey);
        foreach (var (key, slot) in _slots)
        {
            string? id = Layout.Resolve(key, _branchSkills);
            var sk = id == null ? null : content.Skills.GetValueOrDefault(id);
            bool isExtra = ExtraKeys.Contains(key);
            slot.Visible = !isExtra || sk != null;
            RefreshSkillSlot(slot, key, sk, e, target, me, s.AutoCastSkillId);
        }
        RefreshPotion(_hpPot, "pot_hp_1", s, "Dược Phẩm Hồi Sinh Lực");
        RefreshPotion(_mpPot, "pot_mp_1", s, "Dược Phẩm Hồi Nội Lực");
        _companion.Text = s.Companion != null ? "Giải\ntán" : "Đồng\nhành";
    }

    private void RefreshSkillSlot(ItemSlot slot, string key, SkillDefinition? sk, CombatEntity e, ActorInfo? target, ActorInfo? me, string autoCastId)
    {
        slot.SetSelected(sk != null && sk.Id == autoCastId);
        if (sk == null)
        {
            slot.SetEmpty();
            slot.SetCooldown(0, 0); slot.SetLocked(false);
            slot.DragData = null;
            slot.TooltipWidth = 0;
            slot.TooltipProvider = () => $"[b]Ô {key}[/b]\n[color=#9fb5b0]Trống. Kéo kỹ năng từ cửa sổ Kỹ Năng (K) vào đây.[/color]";
            return;
        }
        int lv = e.SkillLevels.GetValueOrDefault(sk.Id, 0);
        double cd = e.SkillCooldowns.GetValueOrDefault(sk.Id, 0);
        bool noMana = lv > 0 && e.CurrentMp < sk.ManaCost;
        // Thiếu Cổ (Ngũ Độc Cổ Sư) / vật phẩm tiêu hao: làm mờ như thiếu nội lực.
        bool noCost = lv > 0 && (sk.CoCost is { } cc && e.CoMau != null && e.CoMau.Count(cc.Kind) < cc.CountAt(lv)
                                 || sk.ItemCost is { } ic && e.Inventory != null && e.Inventory.CountOf(ic.ItemId) < ic.CountFor(null));
        bool outOfRange = lv > 0 && target != null && me != null && sk.Range > 0 && !sk.IsPassive
                          && new Vector2(target.X - me.X, target.Z - me.Z).Length() > sk.Range;
        bool autoCast = sk.Id == autoCastId;
        bool canAutoCast = HeroBasicAttackRules.IsAutoAttackSkill(sk.Id);
        var frame = outOfRange ? UiColors.Error : noMana ? UiColors.Mp : autoCast ? UiColors.GoldBright : UiColors.Jade;
        slot.SetContent(UiAssets.Load(sk.IconPath), sk.Name.Length > 0 ? sk.Name[..1] : "?", frame, 0, 0, lv == 0);
        slot.SetLocked(lv == 0);
        slot.SetDim(noMana || noCost);
        double cdMax = sk.CooldownFor(e);
        slot.SetCooldown(cd, cdMax);
        slot.DragData = new SlotDragData { Source = "hotbar", Key = key, Icon = UiAssets.Load(sk.IconPath) };
        string state = lv == 0 ? "\n[color=#ffa633]Chưa học[/color]" : noMana ? "\n[color=#5fa8ff]Thiếu nội lực[/color]" : outOfRange ? "\n[color=#ff6b5c]Mục tiêu ngoài tầm[/color]" : "";
        if (canAutoCast)
            state += autoCast
                ? "\n[color=#ffdb66]Đang tự động dùng khi đánh thường.[/color] Chuột phải để tắt."
                : "\n[color=#9fb5b0]Chuột phải: tự động dùng kỹ năng này khi đánh thường.[/color]";
        slot.TooltipWidth = SkillTooltip.Width;
        slot.TooltipProvider = () => SkillTooltip.Build(sk, lv, e, key, state);
    }

    private void RefreshPotion(ItemSlot slot, string itemId, PlayerSession s, string fallbackName)
    {
        int count = s.Inventory.Bag.Where(i => i.ItemId == itemId).Sum(i => i.Quantity);
        var def = _content.Items.GetValueOrDefault(itemId);
        string name = def?.Name ?? fallbackName;
        var icon = def == null || string.IsNullOrEmpty(def.IconPath) ? null : UiAssets.Load(def.IconPath);
        slot.SetContent(icon, name[..1], itemId.Contains("hp") ? UiColors.Hp : UiColors.Mp, count, 0, count == 0);
        slot.TooltipProvider = () => $"[b]{name}[/b]\nCòn {count}" + (count == 0 ? "\n[color=#ffa633]Hết! Mua ở Chủ Tiệm Dược Phẩm tại Biện Kinh.[/color]" : "");
    }
}
