using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using VLKT.Core.AutoPlay;

namespace VLKT.Net;

/// <summary>Theo sau đồng đội: ai đang theo ai, đi nhanh tới chỗ đồng đội, và tình trạng đồng đội gửi cho Auto.</summary>
public partial class CoopNetworkManager
{
    /// <summary>Ra chiêu lên một con quái thì coi như đang đánh nó thêm chừng này giây.</summary>
    private const double LeaderCastTargetSeconds = 4.0;

    private bool InDungeon(PlayerSession s) => ActiveDungeon != null && s.ZoneId == ActiveDungeonZoneId;

    private PlayerSession? SessionOf(string entityId) => Sessions.Values.FirstOrDefault(p => p.Entity.Id == entityId);

    private LiveAutoMateDto MateOf(PlayerSession s)
    {
        string target = s.AutoAttackTargetMobId;
        if (target.Length == 0 && Combat != null && Combat.Time - s.LastCast.At <= LeaderCastTargetSeconds
            && Mobs.TryGetValue(s.LastCast.MobId, out var mob) && mob.entity.IsAlive) target = s.LastCast.MobId;
        return new()
        {
            Name = s.Entity.Name, X = System.Math.Round(s.Entity.X, 2), Z = System.Math.Round(s.Entity.Z, 2),
            HpPct = System.Math.Round(100.0 * s.Entity.CurrentHp / System.Math.Max(1, s.Entity.GetEffectiveStats().MaxHp), 1),
            Alive = s.Entity.IsAlive && !s.Death.IsDead,
            Target = target,
            Busy = s.Ferry != null ? "đang đi thuyền" : s.Flight != null ? "đang ngự kiếm" : "",
            Dungeon = InDungeon(s),
            Dest = DestinationOf(s) is { } to ? new[] { to.X, to.Z } : null,
        };
    }

    private static (double X, double Z)? DestinationOf(PlayerSession s) =>
        s.ReturnScroll is { } scroll ? s.ReturnRunTo ?? (scroll.X, scroll.Z) : null;

    /// <summary>Đồng đội của người chơi trên máy này: host tính tại chỗ, máy khách lấy từ trạng thái host gửi.</summary>
    public (IReadOnlyDictionary<string, LiveAutoMateDto> Mates, bool SelfInDungeon) LocalMates()
    {
        if (!IsHost) return LastLiveSelf?.Auto is { } live ? (live.Mates, live.Dungeon) : (new Dictionary<string, LiveAutoMateDto>(), false);
        var me = LocalSession;
        return (Sessions.Values.Where(p => p != me).ToDictionary(p => p.Entity.Id, MateOf), me != null && InDungeon(me));
    }

    private bool TrySetFollowing(PlayerSession s, string leaderId, out string message)
    {
        message = "";
        if (leaderId.Length == 0) { s.FollowingId = ""; return true; }
        if (SessionOf(leaderId) is not { } lead) { message = "Không tìm thấy đồng đội này."; return false; }
        if (FollowRules.WouldLoop(s.Entity.Id, leaderId, id => SessionOf(id)?.FollowingId ?? ""))
        {
            message = $"{lead.Entity.Name} đang theo bạn, không thể theo lẫn nhau.";
            return false;
        }
        s.FollowingId = leaderId;
        return true;
    }

    private bool TryPartyTravel(PlayerSession s, string leaderId, out string message)
    {
        if (SessionOf(leaderId) is not { } lead || lead == s) { message = "Không tìm thấy đồng đội này."; return false; }
        string name = lead.Entity.Name;
        if (s.ReturnScroll != null) { message = "Đang di chuyển."; return false; }
        if (!CanBeginReturn(s) || BusyWithWork(s)) { message = "Không thể di chuyển lúc này."; return false; }
        if (InDungeon(lead) != InDungeon(s))
        {
            message = InDungeon(lead) ? $"{name} đang trong phụ bản." : $"{name} đang ở ngoài phụ bản.";
            return false;
        }
        if (lead.Ferry != null || lead.Flight != null) { message = $"{name} đang trên đường, hãy chờ một chút."; return false; }
        return TryQuickTravel(s, new[] { DestinationOf(lead) ?? (lead.Entity.X, lead.Entity.Z) }, name, name, 2, out message);
    }
}
