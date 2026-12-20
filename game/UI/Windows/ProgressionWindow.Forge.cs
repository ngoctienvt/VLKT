using System.Collections.Generic;
using Godot;
using VLKT.Core;

namespace VLKT.UI;

public partial class ProgressionWindow
{
    private void BuildForge(ProgressionState state)
    {
        if (_main.Content.Sandbox is not { } data) return;
        _forge.AddChild(Line("Vũ khí theo nhánh môn phái. Thuộc tính được chọn ngẫu nhiên.", UiColors.Accent));
        for (int i=1;i<=10;i++)
        {
            int tier=i;
            int Have(string k)=>state.CraftResources.GetValueOrDefault($"{k}:{tier}");
            string LabelFor(string k)=>$"{data.MaterialNames[$"{k}:{tier}"]} {Have(k)}/3";
            void Row(string a,string b,params (string name,int category)[] choices)
            {
                bool available=Have(a)>=3 && Have(b)>=3;
                _forge.AddChild(Line($"{LabelFor(a)}   +   {LabelFor(b)}", available?UiColors.Good:UiColors.TextDim));
                var row=new HBoxContainer();
                foreach(var (name,category) in choices)
                {
                    var button=ScreenKit.Small(name,()=>_main.Net.DoUiAction("craft_gear",category.ToString(),"",tier));
                    button.Disabled=!available;
                    button.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                    row.AddChild(button);
                }
                _forge.AddChild(row);
            }
            _forge.AddChild(Line($"Rèn cấp {tier}",UiColors.Accent));
            Row("Eitn","KW7k",("Vũ khí",1));
            Row("Hz6S","D2NK",("Nón",2),("Áo",3),("Quần",4));
        }
    }
}
