namespace VLKT.Core.AutoPlay;

/// <summary>Mức được phép đánh một con quái theo việc đang làm.</summary>
public enum AutoEngage
{
    /// <summary>Không đụng tới.</summary>
    Ignore = 0,
    /// <summary>Chỉ đánh khi nó đang đánh mình.</summary>
    RetaliateOnly = 1,
    /// <summary>Được chủ động đánh.</summary>
    Attack = 2
}

/// <summary>Kiểu đánh khi theo đồng đội.</summary>
public enum FollowFightMode
{
    /// <summary>Đánh mục tiêu người dẫn đang đánh.</summary>
    AssistLeader = 0,
    /// <summary>Đánh tự do quanh người dẫn.</summary>
    Free = 1,
    /// <summary>Chỉ theo và hỗ trợ, không đánh.</summary>
    SupportOnly = 2
}

/// <summary>Người dẫn đường, phần bộ lọc mục tiêu cần biết.</summary>
public sealed record AutoLeaderFilter(string Id, double X, double Z, string TargetId, FollowFightMode Mode)
{
    /// <summary>Không đuổi quái xa người dẫn quá chừng này mét.</summary>
    public const double ChaseLimitMeters = 15.0;

    public double HpPct { get; init; } = 100.0;

    public bool InRange(AutoEntityInfo mob) => double.Hypot(mob.X - X, mob.Z - Z) <= ChaseLimitMeters + 1e-9;
}

/// <summary>Bộ lọc mục tiêu do việc đang làm cung cấp. Mặc định: treo máy như cũ.</summary>
public sealed record AutoTargetFilter
{
    public static readonly AutoTargetFilter None = new();

    /// <summary>Chỉ chủ động đánh loại quái này; rỗng = mọi loại.</summary>
    public string OnlyUnitType { get; init; } = "";
    /// <summary>Chỉ Tinh Anh của loại đó mới tính tiến độ.</summary>
    public bool ElitesOnly { get; init; }
    /// <summary>Tinh Anh được ưu tiên hơn quái thường.</summary>
    public bool PreferElites { get; init; }
    /// <summary>Quái thường là chính: không chủ động đánh Tinh Anh, chỉ tự vệ khi không còn quái thường.</summary>
    public bool NormalFirst { get; init; }
    /// <summary>Chỉ đánh trả con đang đánh mình (lúc đi đường, nghỉ, ở sư môn).</summary>
    public bool RetaliateOnly { get; init; }
    public AutoLeaderFilter? Leader { get; init; }

    public bool IsTask => RetaliateOnly || OnlyUnitType.Length > 0 || Leader != null;

    public AutoEngage Engage(AutoEntityInfo mob, string selfId)
    {
        if (Leader is { } lead)
        {
            if (lead.Mode == FollowFightMode.SupportOnly) return AutoEngage.Ignore;
            if (!lead.InRange(mob)) return AutoEngage.Ignore;
            if (lead.Mode == FollowFightMode.Free || mob.Id == lead.TargetId || mob.TargetEntityId == lead.Id) return AutoEngage.Attack;
            return AutoEngage.RetaliateOnly;
        }
        if (RetaliateOnly) return AutoEngage.RetaliateOnly;
        if (OnlyUnitType.Length == 0) return AutoEngage.Attack;
        if (mob.UnitTypeId != OnlyUnitType) return AutoEngage.RetaliateOnly;
        if (NormalFirst && (mob.IsElite || mob.IsBoss)) return AutoEngage.RetaliateOnly;
        return ElitesOnly && !mob.IsElite && !mob.IsBoss ? AutoEngage.RetaliateOnly : AutoEngage.Attack;
    }

    /// <summary>Được đánh con này ngay lúc này không (đã xét nó có đang đánh mình).</summary>
    public bool Allows(AutoEntityInfo mob, string selfId) => Engage(mob, selfId) switch
    {
        AutoEngage.Attack => true,
        AutoEngage.RetaliateOnly => mob.TargetEntityId == selfId,
        _ => false,
    };

    /// <summary>Con quái là mục tiêu của chính việc đang làm: đánh dù người chơi bật "né Tinh Anh".</summary>
    public bool IsObjective(AutoEntityInfo mob) => OnlyUnitType.Length > 0
        ? mob.UnitTypeId == OnlyUnitType
        : Leader is { } lead && mob.Id == lead.TargetId;
}
