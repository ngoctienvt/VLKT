using System.Linq;
using Godot;
using VLKT.Presentation;

namespace VLKT.UI;

/// <summary>Khung đồng đội (dưới khung nhân vật): tên, cấp, HP từng người; dấu chấm xám khi ở quá xa.</summary>
public partial class PartyFrames : VBoxContainer
{
    public const float FarDistance = 70f;
    private const int MaxMembers = 3;
    private string _signature = "";

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);
    }

    public void Refresh(ActorInfoStore store, string localKey)
    {
        var me = store.Get(localKey);
        var members = store.All.Values.Where(a => a.Kind == "P" && a.Key != localKey).OrderBy(a => a.Key).Take(MaxMembers).ToList();
        string sig = string.Join(",", members.Select(m => m.Key));
        if (sig != _signature)
        {
            _signature = sig;
            foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
            foreach (var m in members) AddChild(MakeRow(m.Key));
        }
        for (int i = 0; i < members.Count && i < GetChildCount(); i++)
        {
            var m = members[i];
            var row = (PanelContainer)GetChild(i);
            bool far = me != null && new Vector2(m.X - me.X, m.Z - me.Z).Length() > FarDistance;
            bool down = m.Hp <= 0;   // đồng đội trọng thương: khung chuyển xám
            ((Label)row.FindChild("Name", true, false)!).Text = down ? $"{m.Name}  (trọng thương)" : $"{m.Name}  Lv.{m.Level}";
            ((Label)row.FindChild("Name", true, false)!).Modulate = far ? new Color(1, 1, 1, 0.55f) : Colors.White;
            row.Modulate = down ? new Color(0.55f, 0.55f, 0.58f, 0.85f) : Colors.White;
            ((ColorRect)row.FindChild("Far", true, false)!).Visible = far;
            ((HudBar)row.FindChild("Hp", true, false)!).Set(m.Hp, m.MaxHp);
            TooltipService.Attach(row, down ? $"{m.Name} đang trọng thương" : far ? $"{m.Name} đang ở xa" : m.Name);
        }
    }

    private static PanelContainer MakeRow(string key)
    {
        var p = new PanelContainer { Name = key, ThemeTypeVariation = "HudPanel", CustomMinimumSize = new Vector2(250, 0), MouseFilter = Control.MouseFilterEnum.Stop };
        var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        v.AddThemeConstantOverride("separation", 2);
        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var far = new ColorRect { Name = "Far", Color = UiColors.Warn, CustomMinimumSize = new Vector2(8, 8), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        var name = ScreenKit.Text("", VlktTheme.FontSmall, UiColors.Text, true);
        name.Name = "Name";
        top.AddChild(far); top.AddChild(name);
        var hp = new HudBar(14) { Name = "Hp", Fill = HealthBarPainter.PlayerHp, FontSize = VlktTheme.FontTiny + 1 };
        v.AddChild(top); v.AddChild(hp);
        p.AddChild(v);
        p.AddThemeStyleboxOverride("panel", VlktTheme.Flat(UiColors.PanelHud, new Color(UiColors.Jade, 0.45f), 5, 1, 8, 4));
        return p;
    }
}
