using System.Linq;
using System.Text;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Hàng icon buff/debuff đang có: viền xanh = có lợi, đỏ = bất lợi, số giây còn lại, tooltip mô tả.</summary>
public partial class BuffRow : HBoxContainer
{
    private const int MaxIcons = 12;
    private string _signature = "";

    public BuffRow()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 3);
    }

    private static BuffIcons? _icons;
    private static ContentDatabase? _iconsFor;

    public void Refresh(CombatEntity? e, ContentDatabase? content = null)
    {
        if (content != null && !ReferenceEquals(content, _iconsFor)) { _icons = new BuffIcons(content); _iconsFor = content; }
        var buffs = e?.Buffs.ActiveBuffs.Take(MaxIcons).ToList() ?? new();
        // Chỉ dựng lại khi danh sách đổi; số giây cập nhật nhẹ bằng Text của từng nhãn
        string sig = string.Join(",", buffs.Select(b => b.Def.Id + b.Stacks));
        if (sig != _signature)
        {
            _signature = sig;
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            foreach (var b in buffs) AddChild(MakeIcon(b, _icons?.For(b.Def)));
        }
        for (int i = 0; i < buffs.Count && i < GetChildCount(); i++)
            if (GetChild(i).GetNodeOrNull<Label>("Time") is { } t) t.Text = Format(buffs[i].Remaining);
    }

    private static string Format(double s) => s >= 3600 ? "∞" : s >= 60 ? $"{(int)(s / 60)}p" : $"{(int)System.Math.Ceiling(s)}";

    private static Control MakeIcon(BuffInstance b, string? iconPath)
    {
        var tile = new Panel { CustomMinimumSize = new Vector2(30, 30), MouseFilter = Control.MouseFilterEnum.Stop };
        var col = b.Def.IsDebuff ? UiColors.Error : UiColors.Good;
        tile.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.SlotBg, col, 3, 2, 0, 0));
        if (UiAssets.Load(iconPath ?? "") is { } tex)
        {
            // Icon của chiêu / vật phẩm gây ra buff (như WC3), viền màu vẫn báo có lợi / bất lợi.
            var img = new TextureRect
            {
                Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            img.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            img.OffsetLeft = 2; img.OffsetTop = 2; img.OffsetRight = -2; img.OffsetBottom = -2;
            tile.AddChild(img);
        }
        else
        {
            string initial = b.Def.Name.Length > 0 ? b.Def.Name[..1] : "?";
            var glyph = ScreenKit.Text(initial, VlktTheme.FontBody, col, true, HorizontalAlignment.Center);
            glyph.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            glyph.VerticalAlignment = VerticalAlignment.Center;
            glyph.MouseFilter = Control.MouseFilterEnum.Ignore;
            tile.AddChild(glyph);
        }
        var time = ScreenKit.Text(Format(b.Remaining), VlktTheme.FontTiny, Colors.White, true, HorizontalAlignment.Right);
        time.Name = "Time";
        time.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        time.OffsetTop = -14; time.OffsetRight = -2; time.OffsetBottom = 2;
        time.MouseFilter = Control.MouseFilterEnum.Ignore;
        tile.AddChild(time);
        var sb = new StringBuilder();
        sb.Append($"[b]{b.Def.Name}[/b]  [color=#{UiColors.Hex(col)}]{(b.Def.IsDebuff ? "Bất lợi" : "Có lợi")}[/color]");
        if (b.Stacks > 1) sb.Append($"\nChồng: {b.Stacks}");
        if (b.Remaining < 3600) sb.Append($"\nCòn: {b.Remaining:F0} giây");
        TooltipService.Attach(tile, sb.ToString());
        return tile;
    }
}
