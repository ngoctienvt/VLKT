namespace VLKT.Core.AutoPlay;

/// <summary>Việc Auto đang làm ở mức Treo máy. Mỗi lúc chỉ chạy một việc.</summary>
public enum AutoTaskKind
{
    /// <summary>Đánh quái quanh điểm neo cố định.</summary>
    Stay = 0,
    /// <summary>Tự nhận, làm và trả nhiệm vụ Sư Môn.</summary>
    SuMon = 1,
    /// <summary>Chạy theo và đánh cùng một đồng đội.</summary>
    Follow = 2,
    DaTau = 3
}

public static class AutoTaskRules
{
    /// <summary>Người chơi vừa bấm tay thì việc đang làm nhường chừng này giây rồi mới làm tiếp.</summary>
    public const double TaskManualGraceSeconds = 5.0;

    /// <summary>Việc chỉ chạy ở mức Treo máy; các mức khác coi như không có việc.</summary>
    public static AutoTaskKind Active(AutoPlayConfig config) =>
        config.Tier == AutoPlayTier.Afk ? config.Task : AutoTaskKind.Stay;

    public static double ManualGrace(AutoPlayConfig config) =>
        Active(config) == AutoTaskKind.Stay ? AutoPlayBrain.ManualGraceSeconds : TaskManualGraceSeconds;

    /// <summary>
    /// Đổi khu vực: chỉ giữ Auto khi chuyến đi do việc đang làm gọi, hoặc đang theo đồng đội (người dẫn đi đâu mình theo đó).
    /// </summary>
    public static bool KeepsRunningOnZoneChange(AutoPlayConfig config, bool taskTravelling) => Active(config) switch
    {
        AutoTaskKind.SuMon or AutoTaskKind.DaTau => taskTravelling,
        AutoTaskKind.Follow => true,
        _ => false,
    };
}
