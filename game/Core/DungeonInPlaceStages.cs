using System;

namespace VLKT.Core;

/// <summary>Ải kế diễn ra ngay tại chỗ (Thái Hư, Sát Thủ Đường...): tự nối tiếp như map gốc, không hỏi qua ải.</summary>
public sealed partial class DungeonInstance
{
    /// <summary>Hai điểm vào ải gần hơn mức này thì coi là cùng chỗ, không dịch chuyển tổ đội.</summary>
    public const double SamePlaceMeters = 3;
    /// <summary>Map gốc: "ải tiếp theo sẽ bắt đầu sau 10 giây" (Thái Hư, Sát Thủ Đường, Lương Sơn).</summary>
    public const double InPlacePauseSeconds = 10;

    public bool NextStageInPlace => NextStage is { } next && CurrentStage is { } cur && StageDistance(cur, next) <= SamePlaceMeters;

    /// <summary>Nghỉ giữa hai ải cùng chỗ. Ải kế đã có độ trễ riêng cho quái hoặc boss thì không cộng thêm.</summary>
    public double NextStagePauseSeconds =>
        NextStage is { WaveStartDelaySeconds: > 0 } or { BossSpawnDelaySeconds: > 0 } ? 0 : InPlacePauseSeconds;

    /// <summary>Giây còn lại trước khi ải cùng chỗ tự bắt đầu.</summary>
    public double NextStageIn { get; private set; }

    public bool ReadyForNextStage => WaitingForNextStage && NextStageInPlace && NextStageIn <= 0;

    /// <summary>Đồng hồ đang đứng vì ải có giờ riêng và tổ đội đang nghỉ giữa hai ải (Yêu Tháp).</summary>
    public bool ClockPaused => WaitingForNextStage && CurrentStage is { StageTimeLimitSeconds: > 0 };

    private double StageDistance(DungeonStageDef a, DungeonStageDef b)
    {
        double dx = (a.PlayerSpawnX ?? Def.EntryX) - (b.PlayerSpawnX ?? Def.EntryX);
        double dz = (a.PlayerSpawnZ ?? Def.EntryZ) - (b.PlayerSpawnZ ?? Def.EntryZ);
        return Math.Sqrt(dx * dx + dz * dz);
    }
}
