using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Thanh số liệu HUD (HP/MP/EXP): rút từ phải sang trái, chữ có viền ở giữa.
/// Chuyển động (vệt sát thương, bóng hồi, lóe) do <see cref="HealthBarMotion"/> lo; phần vẽ dùng chung
/// <see cref="HealthBarPainter"/> với thanh máu trên đầu actor. Chỉ chạy _Process khi đang có hiệu ứng.
/// </summary>
public partial class HudBar : Control
{
    public Color Fill { get; set; } = HealthBarPainter.PlayerHp;
    public int Ticks { get; set; }
    public Color? Frame { get; set; }
    public bool LowPulse { get; set; }
    public bool ShowText { get; set; } = true;
    public bool Animate { get; set; } = true;
    public int FontSize { get; set; } = VlktTheme.FontSmall;
    private double _value, _max = 1, _time;
    private string _text = "";
    private readonly HealthBarMotion _motion = new();

    public HudBar(float minHeight = 18)
    {
        CustomMinimumSize = new Vector2(0, minHeight);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SetProcess(false);
    }

    public double Ratio => _max > 0 ? Mathf.Clamp(_value / _max, 0, 1) : 0;

    /// <summary>Đặt giá trị; text null thì tự ghi "giá trị / tối đa" theo định dạng nghìn.</summary>
    public void Set(double value, double max, string? text = null)
    {
        _value = value; _max = max;
        _text = text ?? $"{UiTextFormatter.Number((long)value)} / {UiTextFormatter.Number((long)max)}";
        if (Animate) _motion.SetTarget(Ratio); else _motion.Snap(Ratio);
        UpdateProcessing();
        QueueRedraw();
    }

    /// <summary>Nhảy thẳng tới giá trị hiện tại, bỏ hiệu ứng (dùng khi đổi mục tiêu).</summary>
    public void Snap()
    {
        _motion.Snap(Ratio);
        UpdateProcessing();
        QueueRedraw();
    }

    private void UpdateProcessing() => SetProcess(_motion.IsAnimating || (LowPulse && Ratio is > 0 and < 0.3));

    public override void _Process(double delta)
    {
        _time += delta;
        _motion.Tick(delta);
        QueueRedraw();
        UpdateProcessing();
    }

    public override void _Draw()
    {
        HealthBarPainter.Draw(this, new Rect2(Vector2.Zero, Size), _motion, new BarLook(Fill, Ticks, Frame, LowPulse), _time);
        if (!ShowText || _text.Length == 0) return;
        var font = GetThemeDefaultFont();
        var sz = font.GetStringSize(_text, HorizontalAlignment.Left, -1, FontSize);
        var pos = new Vector2(Mathf.Round((Size.X - sz.X) / 2), Mathf.Round((Size.Y + sz.Y) / 2 - font.GetDescent(FontSize) - 1));
        DrawStringOutline(font, pos, _text, HorizontalAlignment.Left, -1, FontSize, 4, new Color(0, 0, 0, 0.9f));
        DrawString(font, pos, _text, HorizontalAlignment.Left, -1, FontSize, new Color(1f, 0.98f, 0.94f));
    }
}
