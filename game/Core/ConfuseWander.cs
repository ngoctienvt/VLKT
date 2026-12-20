using System;

namespace VLKT.Core;

/// <summary>Kết quả một nhịp của <see cref="ConfuseWander.Tick"/>.</summary>
public enum ConfuseWanderStep
{
    /// <summary>Không bị hỗn loạn.</summary>
    None,
    /// <summary>Vừa bị hỗn loạn: người gọi hủy lệnh đang làm (JASS "stop").</summary>
    Started,
    /// <summary>Đang hỗn loạn, chưa tới nhịp đổi điểm đi.</summary>
    Waiting,
    /// <summary>Tới nhịp: người gọi ra lệnh đi tới điểm vừa chọn.</summary>
    NewPoint,
}

/// <summary>
/// Hỗn loạn theo JASS zze/qOjw8: lúc dính ra lệnh "stop", sau đó mỗi 0,3s ra lệnh "move" tới điểm
/// ngẫu nhiên trong hình vuông ±400 (wc3) quanh vị trí hiện tại; chạy R2I(giây/0,3) nhịp, ít nhất một nhịp,
/// rồi gỡ trạng thái. Không cấm đánh / ra chiêu: lệnh "move" mỗi nhịp chỉ đè lên lệnh đang chạy.
/// </summary>
public static class ConfuseWander
{
    public const double TickSeconds = 0.3;
    public const double RadiusUnits = 400.0 / 64;
    private const double Epsilon = 1e-9;

    /// <summary>Thời gian hỗn loạn thật: số nhịp R2I(giây/0,3) (phép tính real 32-bit như WC3), tối thiểu 1, nhân 0,3s.</summary>
    public static double QuantizedDuration(double seconds)
    {
        int ticks = (int)((float)seconds / 0.3f);
        return Math.Max(1, ticks) * TickSeconds;
    }

    /// <summary>
    /// Đẩy đồng hồ hỗn loạn của <paramref name="e"/> thêm <paramref name="dt"/>; trả <see cref="ConfuseWanderStep.NewPoint"/>
    /// kèm điểm đi mới mỗi 0,3s kể từ lúc dính.
    /// </summary>
    public static ConfuseWanderStep Tick(CombatEntity e, double dt, Random rng, out double x, out double z)
    {
        x = e.X;
        z = e.Z;
        if (!e.IsAlive || !e.Buffs.IsConfused)
        {
            e.ConfuseWanderTimer = -1;
            return ConfuseWanderStep.None;
        }
        if (e.ConfuseWanderTimer < 0)
        {
            e.ConfuseWanderTimer = dt;
            return ConfuseWanderStep.Started;
        }
        e.ConfuseWanderTimer += dt;
        if (e.ConfuseWanderTimer < TickSeconds - Epsilon) return ConfuseWanderStep.Waiting;
        e.ConfuseWanderTimer = Math.Max(0, e.ConfuseWanderTimer - TickSeconds);
        x = e.X + (rng.NextDouble() * 2 - 1) * RadiusUnits;
        z = e.Z + (rng.NextDouble() * 2 - 1) * RadiusUnits;
        return ConfuseWanderStep.NewPoint;
    }
}
