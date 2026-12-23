using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Mật Tịch Giang Hồ (map gốc: bảng 20 ô mattichgh_N, z0g chọn cuốn đang dùng, ô kỹ năng phím V).
/// Bấm một cuốn đã sở hữu để dùng; bấm lại cuốn đang dùng để bỏ.
/// </summary>
public partial class JianghuWindow : GameWindow
{
    private readonly MainController _main;
    private ItemSlot[] _slots = null!;
    private Label _info = null!;
    private ItemSlot _active = null!;

    public JianghuWindow(MainController main)
    {
        _main = main;
        WindowId = "jianghu"; WindowTitle = "Mật Tịch Giang Hồ";
        HelpText = "Mỗi cuốn đã mở khóa vĩnh viễn cộng tiềm năng theo cấp. Chỉ dùng được một cuốn một lúc: bấm để dùng, bấm lại để bỏ. "
            + $"Cuốn có chiêu chủ động thi triển bằng phím {Keybinds.Label("jianghu_cast")}. Dùng Võ Lâm Mật Tịch cùng bậc để nâng cấp cuốn đang dùng (tối đa cấp 10).";
        SetContentSize(new Vector2(420, 360));
    }

    protected override void Build()
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        Body.AddChild(v);
        var grid = new GridContainer { Columns = 5, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _slots = new ItemSlot[JianghuTomeRules.Count];
        for (int i = 0; i < _slots.Length; i++)
        {
            int c8 = i + 1;
            _slots[i] = new ItemSlot(52);
            _slots[i].LeftClicked = () => Toggle(c8);
            _slots[i].TooltipProvider = () => Tip(c8);
            grid.AddChild(_slots[i]);
        }
        v.AddChild(grid);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 10);
        _active = new ItemSlot(44);
        _active.SetHotkey("V");
        _active.LeftClicked = () => _main.Net.DoUiAction("jianghu", "cast");
        row.AddChild(_active);
        _info = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.TextDim);
        _info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _info.CustomMinimumSize = new Vector2(320, 0);
        row.AddChild(_info);
        v.AddChild(row);
    }

    private void Toggle(int c8)
    {
        var p = _main.Net.LocalSession?.Progression;
        if (p == null || !JianghuTomeRules.Owns(p, c8)) return;
        _main.Net.DoUiAction("jianghu", "equip", "", p.JianghuEquipped == c8 ? 0 : c8);
    }

    private static int ShopSlotOf(int c8) => c8 <= 5 ? 496 + c8 : c8 <= 15 ? 539 + c8 : 678 + c8;

    private string Tip(int c8)
    {
        var p = _main.Net.LocalSession?.Progression;
        int lv = p == null ? 0 : JianghuTomeRules.Level(p, c8);
        string head = $"[b]{JianghuTomeRules.Name(c8)}[/b]  "
            + (lv > 0 ? $"[color=#7fff00]Cấp {lv}/{JianghuTomeRules.MaxLevel}[/color]" : "[color=#9fb5b0]Chưa sở hữu[/color]")
            + $"\nVĩnh viễn tăng {JianghuTomeRules.Tier(c8) * lv} điểm tất cả thuộc tính (+{JianghuTomeRules.Tier(c8)} mỗi cấp)";
        string body = _main.Content.NpcCatalog.GetShopSlot(ShopSlotOf(c8))?.TooltipBbcode ?? "";
        int cut = body.IndexOf("Kỹ năng:");
        return cut >= 0 ? head + "\n\n" + body[cut..] : head;
    }

    public override void Refresh()
    {
        var s = _main.Net.LocalSession;
        if (s == null || _slots == null) return;
        var p = s.Progression;
        for (int i = 0; i < _slots.Length; i++)
        {
            int c8 = i + 1, lv = JianghuTomeRules.Level(p, c8);
            var icon = UiAssets.Load($"icons/shop/mattichgh_{c8}.png");
            _slots[i].SetContent(icon, JianghuTomeRules.Name(c8)[..1], lv > 0 ? UiColors.GoldBright : UiColors.TextDim, lv, 0, lv == 0);
            _slots[i].SetSelected(p.JianghuEquipped == c8);
        }
        int eq = p.JianghuEquipped;
        if (eq > 0)
        {
            _active.SetContent(UiAssets.Load($"icons/shop/mattichgh_{eq}.png"), "V", UiColors.GoldBright);
            double cd = JianghuTomeRules.Cooldown(eq);
            double left = s.Entity.SkillCooldowns.GetValueOrDefault(VLKT.Net.CoopNetworkManager.JianghuCooldownKey);
            _active.SetCooldown(left, cd);
            _info.Text = $"Đang dùng: {JianghuTomeRules.Name(eq)} cấp {JianghuTomeRules.Level(p, eq)}"
                + (cd > 0 ? $"\nPhím V thi triển, giãn cách {cd} giây." : "\nHiệu quả bị động.");
        }
        else
        {
            _active.SetEmpty();
            _info.Text = "Chưa dùng mật tịch giang hồ nào.";
        }
    }

    private double _tick;

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!Visible || (_tick += delta) < 0.25) return;
        _tick = 0;
        Refresh();
    }
}
