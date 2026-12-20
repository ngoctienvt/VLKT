using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

public partial class ProgressionWindow
{
    private void BuildBrewing(ProgressionState p)
    {
        if (_main.Content.Sandbox is not { } data) return;
        _brew.AddChild(Line("Mỗi lần chế được 20 viên. Chọn thuốc hồi sinh lực hoặc nội lực.", UiColors.Accent));
        for (int i = 1; i <= 10; i++)
        {
            int tier = i;
            var (first, cost) = SandboxData.BrewCost(tier);
            int Have(int n) => p.CraftResources.GetValueOrDefault($"KjFc:{n}");
            string Herb(int n) => $"{data.Npc.ShopSlots[(683+n).ToString()].Title} {Have(n)}/{cost}";
            bool ready = Have(first) >= cost && Have(first+1) >= cost;
            _brew.AddChild(Line($"Cấp {tier}   ·   {Herb(first)}   +   {Herb(first+1)}", ready ? UiColors.Good : UiColors.TextDim));
            var row = new HBoxContainer();
            foreach (bool hp in new[]{true,false})
            {
                var rule = data.BrewOutput(hp,tier);
                var button = ScreenKit.Small(rule.Name, () => _main.Net.DoUiAction("brew_potion", hp ? "hp" : "mp", "", tier));
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                button.Disabled = !ready;
                button.TooltipText = $"Hồi {(hp ? "sinh lực" : "nội lực")} • Cấp sử dụng: {rule.Level} • Chuyển sinh: {rule.Cs}";
                row.AddChild(button);
            }
            _brew.AddChild(row);
        }
    }
}
