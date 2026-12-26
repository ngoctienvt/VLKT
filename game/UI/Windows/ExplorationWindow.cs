using Godot;

namespace VLKT.UI;

/// <summary>Nhật ký Khám phá của nội dung "Mở rộng". Chỉ mở được khi phòng bật Mở rộng.</summary>
public partial class ExplorationWindow : GameWindow
{
    private readonly MainController _main;
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

    public ExplorationWindow(MainController main)
    {
        _main = main;
        WindowId = "kham_pha"; WindowTitle = "Khám Phá";
        HelpText = "Tiến độ khám phá từng vùng và đổi trang mật tịch.";
        SetContentSize(new Vector2(640, 600));
    }

    protected override void Build()
    {
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        scroll.AddChild(_list);
        Body.AddChild(scroll);
    }

    public override void Refresh()
    {
        if (_main.Net.LocalSession is not { } s || _main.Net.Exploration is not { } map) return;
        ExplorationTab.Fill(_list, map, s.Progression, tome => _main.Net.DoUiAction("kham_pha", "doi_trang", n: tome));
    }
}
