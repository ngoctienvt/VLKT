using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Biểu quyết sang ải kế trong phụ bản. Đủ người đồng ý thì sang ngay; hết <see cref="AutoAdvanceSeconds"/> giây thì
/// sang luôn dù còn người chưa đồng ý hoặc đã từ chối. Riêng người đề nghị từ chối là rút lại đề nghị.
/// </summary>
public sealed class DungeonStageVote
{
    public const double AutoAdvanceSeconds = 10;

    public enum Outcome { Pending, Advance, Cancelled }

    private readonly HashSet<long> _required, _agreed = new();
    private readonly long _initiator;

    public DungeonStageVote(int id, string nextStageName, long initiator, IEnumerable<long> voters)
    {
        (Id, NextStageName, _initiator) = (id, nextStageName, initiator);
        _required = new HashSet<long>(voters);
    }

    public int Id { get; }
    public string NextStageName { get; }
    public double Remaining { get; private set; } = AutoAdvanceSeconds;
    public IReadOnlyCollection<long> Voters => _required;
    public int Agreed => _agreed.Count;
    public int Total => _required.Count;

    public bool CanVote(long peer) => _required.Contains(peer);

    public Outcome Vote(long peer, bool agree)
    {
        if (!CanVote(peer)) return Outcome.Pending;
        if (agree) _agreed.Add(peer);
        else if (peer == _initiator) return Outcome.Cancelled;
        else _agreed.Remove(peer);
        return Tally();
    }

    /// <summary>Thành viên rời phòng: không phải chờ người đó nữa.</summary>
    public Outcome Leave(long peer)
    {
        _required.Remove(peer);
        _agreed.Remove(peer);
        return Tally();
    }

    public Outcome Tick(double dt)
    {
        Remaining = Math.Max(0, Remaining - dt);
        return Remaining <= 0 ? Outcome.Advance : Outcome.Pending;
    }

    private Outcome Tally() =>
        _required.Count == 0 ? Outcome.Cancelled : _agreed.Count == _required.Count ? Outcome.Advance : Outcome.Pending;
}
