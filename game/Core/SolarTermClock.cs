namespace VLKT.Core;

/// <summary>
/// Ô tiết khí của map gốc (zWyow / iHwcw): đồng hồ lặp 20 phút đếm ngược tới lần Hạ Vũ Tiên Tử xuất hiện,
/// tên tiết đổi vòng sáu tiết mùa hạ, số phía sau tăng một sau mỗi lần.
/// </summary>
public static class SolarTermClock
{
    /// <summary>Mã dòng giờ này trong gói lịch host gửi client; giá trị là số giây lịch đã chạy.</summary>
    public const int SyncSlot = 1000;

    private static readonly string[] Terms = { "Lập Hạ", "Tiểu Mãn", "Mang Chủng", "Hạ Chí", "Tiểu Thử", "Đại Thử" };

    public readonly record struct State(string Title, double Remaining, bool FairyPresent);

    public static State At(double elapsed)
    {
        const double period = HaVuTienTuRules.PeriodSeconds;
        elapsed = Math.Max(0, elapsed);
        int round = (int)(elapsed / period);
        double into = elapsed - round * period;
        return new($"{Terms[round % Terms.Length]} {round + 1}", period - into, round > 0 && into < HaVuTienTuRules.LifetimeSeconds);
    }
}
