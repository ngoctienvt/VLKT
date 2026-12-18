namespace VLKT.Core;

/// <summary>
/// Trạng thái chuyển động của một thanh máu/năng lượng (thuần toán, không phụ thuộc Godot nên test được).
/// Theo quy ước của các game hành động/MMO lớn:
/// - Mất máu: phần đầy (Fill) rút nhanh về mức mới; "vệt sát thương" (Chip) giữ ở mức cũ một nhịp rồi trượt theo.
///   Nhịp giữ chỉ bắt đầu ở đòn ĐẦU của một chuỗi — các đòn tiếp theo không kéo dài thêm, nên khi bị dồn đòn
///   vệt vẫn rút đều (không bị đông cứng), tổng độ trễ tối đa ~HoldSeconds + thời gian trượt.
/// - Hồi máu: "bóng hồi" (HealGhost) nhảy lên mức mới ngay, phần đầy dâng lên đuổi theo (ngược với mất máu).
/// - Lóe sáng khi trúng đòn bị giới hạn tần suất để không nhấp nháy liên tục khi dính nhiều đòn nhỏ.
/// Mọi giá trị là tỉ lệ 0..1.
/// </summary>
public sealed class HealthBarMotion
{
    public const double HoldSeconds = 0.38;
    public const double FlashSeconds = 0.12;
    public const double FlashCooldown = 0.25;
    private const double FillDropRate = 22.0;   // rút phần đầy khi mất máu (mũ / giây) ≈ 0.1 giây
    private const double FillRiseRate = 7.0;    // dâng phần đầy khi hồi, chậm hơn để thấy bóng hồi
    private const double ChipRate = 5.5;        // vệt trượt theo (mũ / giây)
    private const double ChipMinSpeed = 0.22;   // tốc độ tối thiểu để đuôi vệt không lê thê
    private const double Eps = 1e-4;

    public double Target { get; private set; } = 1;
    public double Fill { get; private set; } = 1;
    public double Chip { get; private set; } = 1;
    /// <summary>Đỉnh bóng hồi: mức máu thật khi phần đầy còn đang dâng lên đuổi theo.</summary>
    public double HealGhost => System.Math.Max(Fill, Target);
    private double _hold, _flash, _sinceFlash = FlashCooldown;
    private bool _primed;

    /// <summary>Độ sáng lóe hiện tại 0..1 (giảm dần theo bình phương).</summary>
    public double FlashAmount => _flash <= 0 ? 0 : (_flash / FlashSeconds) * (_flash / FlashSeconds);
    public bool HasChip => Chip > Fill + Eps;
    public bool HasHealGhost => HealGhost > Fill + Eps;
    public bool IsAnimating => HasChip || HasHealGhost || System.Math.Abs(Fill - Target) > Eps || _flash > 0;

    public void Snap(double ratio)
    {
        Target = Fill = Chip = Clamp01(ratio);
        _hold = _flash = 0;
        _primed = true;
    }

    public void SetTarget(double ratio)
    {
        ratio = Clamp01(ratio);
        if (!_primed) { Snap(ratio); return; }
        if (System.Math.Abs(ratio - Target) < Eps) return;
        if (ratio < Target)
        {
            // Đòn đầu của một chuỗi: vệt bắt đầu từ mức đang hiện và giữ một nhịp
            if (!HasChip) { Chip = Fill; _hold = HoldSeconds; }
            if (_sinceFlash >= FlashCooldown) { _flash = FlashSeconds; _sinceFlash = 0; }
        }
        else if (Chip < ratio) Chip = Fill;   // hồi vượt vệt: bỏ vệt, chỉ còn bóng hồi
        Target = ratio;
    }

    public void Tick(double dt)
    {
        if (dt <= 0) return;
        _sinceFlash += dt;
        if (_flash > 0) _flash = System.Math.Max(0, _flash - dt);

        Fill = Approach(Fill, Target, Fill > Target ? FillDropRate : FillRiseRate, 0.05, dt);

        if (_hold > 0) _hold -= dt;
        else Chip = Approach(Chip, Fill, ChipRate, ChipMinSpeed, dt);
        if (Chip < Fill) Chip = Fill;
    }

    /// <summary>Tiến theo hàm mũ (êm cuối) kèm tốc độ tối thiểu để chắc chắn kết thúc.</summary>
    private static double Approach(double cur, double target, double rate, double minSpeed, double dt)
    {
        double diff = target - cur;
        if (System.Math.Abs(diff) < Eps) return target;
        double step = diff * (1 - System.Math.Exp(-rate * dt));
        double min = minSpeed * dt;
        if (System.Math.Abs(step) < min) step = System.Math.Sign(diff) * min;
        return System.Math.Abs(step) >= System.Math.Abs(diff) ? target : cur + step;
    }

    private static double Clamp01(double v) => double.IsNaN(v) ? 0 : System.Math.Clamp(v, 0, 1);
}
