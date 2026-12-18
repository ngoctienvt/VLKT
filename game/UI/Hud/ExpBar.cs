using Godot;
using VLKT.Core;
using VLKT.Net;

namespace VLKT.UI;

/// <summary>Thanh kinh nghiệm mảnh sát dưới thanh hành động; rê chuột hiện "12.345 / 50.000 (24,7%)".</summary>
public partial class ExpBar : HudBar
{
    private string _tip = "";

    public ExpBar() : base(12)
    {
        Fill = UiColors.Exp;
        ShowText = false;
        MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Ready() => TooltipService.Attach(this, () => _tip);

    public void Refresh(PlayerSession s)
    {
        var e = s.Entity;
        if (e.Level >= 100)
        {
            Set(1, 1);
            _tip = "[b]Kinh nghiệm[/b]\nĐã đạt cấp tối đa (100).";
            return;
        }
        long need = ProgressionState.ExpRequiredForLevel(e.Level);
        Set(e.Exp, need);
        _tip = $"[b]Kinh nghiệm[/b]\n{UiTextFormatter.Number(e.Exp)} / {UiTextFormatter.Number(need)} ({UiTextFormatter.Percent(need > 0 ? (double)e.Exp / need : 0)})";
    }
}
