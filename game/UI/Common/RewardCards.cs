using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>Vẽ phần thưởng thành các ô hình kèm số lượng; tên món nằm trong gợi ý khi rê chuột.</summary>
public static class RewardCards
{
    private const int SlotSize = 58;
    private const int CardWidth = 66;

    /// <summary>Lưới ô thưởng: món hiếm trước. Quá <paramref name="max"/> ô thì ô cuối ghi còn bao nhiêu món.</summary>
    public static Control Grid(IEnumerable<RewardEntry> entries, MainController main, int columns, int max, bool interactive)
    {
        var sorted = entries.OrderByDescending(e => (int)(main.Content.Items.GetValueOrDefault(e.Key)?.Rarity ?? 0)).ToList();
        int shown = sorted.Count > max ? max - 1 : sorted.Count;
        var grid = new GridContainer
        {
            Columns = Mathf.Clamp(sorted.Count, 1, columns), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 6);
        foreach (var entry in sorted.Take(shown)) grid.AddChild(Card(entry, main, interactive));
        if (shown < sorted.Count)
        {
            var rest = sorted.Skip(shown).ToList();
            var more = new ItemSlot(SlotSize) { TooltipProvider = () => string.Join("\n", rest.Select(Line)) };
            more.SetContent(null, $"+{rest.Count}", UiColors.JadeLight);
            grid.AddChild(Wrap(more, "", interactive));
        }
        return grid;
    }

    private static Control Card(RewardEntry entry, MainController main, bool interactive)
    {
        var item = main.Content.Items.GetValueOrDefault(entry.Key);
        var slot = new ItemSlot(SlotSize) { TooltipProvider = () => item != null && main.Net.LocalSession is { } s ? ItemTooltip.Build(new ItemInstance { ItemId = item.Id }, s, main.Content) : Line(entry) };
        string icon = item?.IconPath ?? entry.CraftIcon ?? "";
        var frame = item != null ? UiColors.ForRarity(item.Rarity) : UiColors.Jade;
        slot.SetContent(icon.Length > 0 ? UiAssets.Load(icon) : null, entry.Name.Length > 0 ? entry.Name[..1].ToUpper() : "?", frame);
        return Wrap(slot, entry.Quantity > 1 ? "×" + RewardEntry.Compact(entry.Quantity) : "", interactive);
    }

    private static string Line(RewardEntry e) => $"{e.Name}: {UiTextFormatter.Number(e.Quantity)}";

    private static VBoxContainer Wrap(ItemSlot slot, string amount, bool interactive)
    {
        var box = new VBoxContainer { CustomMinimumSize = new Vector2(CardWidth, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 0);
        slot.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        if (!interactive) slot.MouseFilter = Control.MouseFilterEnum.Ignore;
        box.AddChild(slot);
        if (amount.Length > 0) box.AddChild(Label(amount));
        return box;
    }

    private static Label Label(string text)
    {
        var label = ScreenKit.Text(text, VlktTheme.FontSmall, UiColors.Text, true, HorizontalAlignment.Center);
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        return label;
    }
}
