using Godot;

namespace VLKT.UI;

/// <summary>
/// Thanh thi triển (khung VLKT_CASTINGBAR, 51 hình). Hiện khi gọi <see cref="Begin"/>, tự tắt khi hết giờ hoặc <see cref="Cancel"/>.
/// Bật theo sự kiện gồng của chính người chơi (SkillVfxDirector.LocalChannel).
/// </summary>
public partial class CastBar : Control
{
    private const int FrameCount = 51;
    private readonly TextureRect _frame = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _name = ScreenKit.Text("", VlktTheme.FontSmall, Colors.White, true, HorizontalAlignment.Center);
    private double _total, _elapsed;
    private readonly Texture2D?[] _frames = new Texture2D?[FrameCount];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(360, 90);
        Visible = false;
        _frame.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_frame);
        _name.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _name.GrowHorizontal = GrowDirection.Both;
        AddChild(_name);
    }

    public void Begin(string skillName, double seconds)
    {
        if (seconds <= 0) return;
        _total = seconds; _elapsed = 0;
        _name.Text = skillName;
        Visible = true;
        SetFrame(0);
    }

    public void Cancel() => Visible = false;

    public override void _Process(double delta)
    {
        if (!Visible) return;
        _elapsed += delta;
        if (_elapsed >= _total) { Visible = false; return; }
        SetFrame((int)(_elapsed / _total * (FrameCount - 1)));
    }

    private void SetFrame(int i)
    {
        _frames[i] ??= UiAssets.Load($"ui/castbar/VLKT_CASTINGBAR{i}.png");
        _frame.Texture = _frames[i];
    }
}
