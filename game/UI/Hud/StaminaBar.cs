using Godot;
using VLKT.Core;

namespace VLKT.UI;

/// <summary>
/// Thanh Thể lực Khinh Công: chia ô theo số điểm tối đa (<see cref="CombatEntity.StaminaMax"/>).
/// Ô đầy sáng vàng ngọc, ô đang hồi đầy dần theo thời gian (dự đoán giữa 2 snapshot), ô vừa hồi xong lóe sáng.
/// Hết thể lực thì viền nhấp nháy đỏ nhẹ để biết chưa dùng được Khinh Công.
/// </summary>
public partial class StaminaBar : Control
{
    private static readonly Color FullColor = new(0.90f, 0.70f, 0.24f);
    private static readonly Color ChargeColor = new(0.70f, 0.55f, 0.20f, 0.85f);
    private static readonly Color EmptyColor = new(0.03f, 0.06f, 0.07f, 0.9f);
    private const float LabelWidth = 46f;
    private const float Gap = 3f;

    private readonly int _max = CombatEntity.StaminaMax;
    private double _value;      // giá trị hiển thị (đã dự đoán hồi)
    private int _lastFull;
    private readonly double[] _segFlash = new double[CombatEntity.StaminaMax];
    private double _time;

    public StaminaBar()
    {
        CustomMinimumSize = new Vector2(0, 12);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _value = _max; _lastFull = _max;
    }

    /// <summary>Nhận giá trị từ host: phần nguyên = điểm đầy, phần lẻ = tiến độ hồi.</summary>
    public void Set(double progress)
    {
        progress = Mathf.Clamp(progress, 0, _max);
        // Giữ phần dự đoán nếu host chỉ trễ chút trong cùng một ô, tránh giật lùi
        if ((int)progress != (int)_value || progress > _value || _value - progress > 0.15) _value = progress;
        CheckSegmentFlash();
    }

    public override void _Process(double delta)
    {
        _time += delta;
        if (_value < _max)
        {
            // Dự đoán hồi giữa các nhịp snapshot; không vượt sang ô kế tiếp trước khi host xác nhận
            double cap = System.Math.Min(_max, System.Math.Floor(_value) + 0.999);
            _value = System.Math.Min(cap, _value + delta / CombatEntity.StaminaRegenSeconds);
        }
        for (int i = 0; i < _segFlash.Length; i++) if (_segFlash[i] > 0) _segFlash[i] -= delta;
        QueueRedraw();
    }

    private void CheckSegmentFlash()
    {
        int full = (int)System.Math.Floor(_value + 1e-6);
        for (int i = _lastFull; i < full && i < _segFlash.Length; i++) _segFlash[i] = 0.35;
        _lastFull = full;
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        int fs = VlktTheme.FontTiny;
        int full = (int)System.Math.Floor(_value + 1e-6);
        string label = $"Thể lực {full}/{_max}";
        var lsz = font.GetStringSize(label, HorizontalAlignment.Left, -1, fs);
        float labelW = Mathf.Max(LabelWidth, lsz.X + 6);
        var lpos = new Vector2(0, (Size.Y + lsz.Y) / 2 - font.GetDescent(fs) - 1);
        DrawStringOutline(font, lpos, label, HorizontalAlignment.Left, -1, fs, 3, new Color(0, 0, 0, 0.9f));
        DrawString(font, lpos, label, HorizontalAlignment.Left, -1, fs, full > 0 ? UiColors.GoldBright : new Color(1f, 0.45f, 0.40f));

        float x0 = labelW, w = Size.X - labelW;
        float segW = (w - Gap * (_max - 1)) / _max, h = Size.Y;
        for (int i = 0; i < _max; i++)
        {
            var r = new Rect2(x0 + i * (segW + Gap), 0, segW, h);
            DrawRect(r, EmptyColor);
            double fillAmt = Mathf.Clamp(_value - i, 0, 1);
            if (fillAmt >= 0.999)
            {
                HealthBarPainter.GradientRect(this, r.Grow(-1), FullColor.Lightened(0.12f), FullColor.Darkened(0.32f));
                DrawRect(new Rect2(r.Position + Vector2.One, new Vector2(segW - 2, 1)), new Color(1, 1, 1, 0.2f));
            }
            else if (fillAmt > 0)
                HealthBarPainter.GradientRect(this, new Rect2(r.Position + Vector2.One, new Vector2((segW - 2) * (float)fillAmt, h - 2)), ChargeColor, ChargeColor.Darkened(0.3f));
            if (i < _segFlash.Length && _segFlash[i] > 0)
            {
                float a = (float)(_segFlash[i] / 0.35);
                DrawRect(r, new Color(1, 1, 1, 0.8f * a * a));
            }
            Color border = full == 0 ? new Color(0.95f, 0.25f, 0.2f, 0.55f + 0.35f * Mathf.Sin((float)_time * 8f)) : new Color(0, 0, 0, 0.85f);
            DrawRect(r, border, false, 1);
        }
    }
}
