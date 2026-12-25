using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

/// <summary>
/// Lời mời vào phụ bản: một người đăng ký, những người khác trong phòng có <see cref="WaitSeconds"/> giây để đồng ý.
/// Mọi người trả lời xong hoặc hết giờ thì vào; chỉ người đăng ký và người đã đồng ý được vào, im lặng tính là không đi.
/// </summary>
public sealed class DungeonInvite
{
    public const double WaitSeconds = 30;

    public enum Outcome { Pending, Start, Cancelled }

    private readonly HashSet<long> _waiting, _agreed = new();

    public DungeonInvite(int id, string dungeonId, int startStage, long initiator, IEnumerable<long> invited,
        int chosenCs = DungeonDifficulty.Auto)
    {
        (Id, DungeonId, StartStage, Initiator) = (id, dungeonId, startStage, initiator);
        ChosenCs = chosenCs;
        _waiting = invited.Where(p => p != initiator).ToHashSet();
        Invited = _waiting.ToArray();
    }

    public int Id { get; }
    public string DungeonId { get; }
    public int StartStage { get; }
    public long Initiator { get; }
    /// <summary>Độ khó người đăng ký chọn, hoặc <see cref="DungeonDifficulty.Auto"/>.</summary>
    public int ChosenCs { get; }
    public IReadOnlyList<long> Invited { get; }
    public double Remaining { get; private set; } = WaitSeconds;
    public int Agreed => _agreed.Count;
    public int Waiting => _waiting.Count;

    /// <summary>Những người sẽ vào nếu bắt đầu ngay lúc này.</summary>
    public IEnumerable<long> Goers => _agreed.Prepend(Initiator);

    /// <summary>Người đăng ký chỉ có thể rút lại; người được mời trả lời một lần.</summary>
    public bool CanAnswer(long peer, bool agree) => peer == Initiator ? !agree : _waiting.Contains(peer);

    public Outcome Answer(long peer, bool agree)
    {
        if (!CanAnswer(peer, agree)) return Outcome.Pending;
        if (peer == Initiator) return Outcome.Cancelled;
        _waiting.Remove(peer);
        if (agree) _agreed.Add(peer);
        return Tally();
    }

    /// <summary>Có người rời phòng: người đăng ký rời thì huỷ, người khác rời thì không chờ nữa.</summary>
    public Outcome Leave(long peer)
    {
        if (peer == Initiator) return Outcome.Cancelled;
        _waiting.Remove(peer);
        _agreed.Remove(peer);
        return Tally();
    }

    public Outcome Tick(double dt)
    {
        Remaining = Math.Max(0, Remaining - dt);
        return Remaining <= 0 ? Outcome.Start : Outcome.Pending;
    }

    private Outcome Tally() => _waiting.Count == 0 ? Outcome.Start : Outcome.Pending;
}
