using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Quay mặt trở lại sau chiêu bắn ra sau lưng.</summary>
public sealed partial class CombatWorld
{
    private readonly List<(CombatEntity Entity, double TurnedDeg, double OriginalDeg, double DueAt)> _turnBacks = new();

    private void ScheduleTurnBack(CombatEntity e, double originalDeg, double seconds)
    {
        _turnBacks.RemoveAll(t => ReferenceEquals(t.Entity, e));
        _turnBacks.Add((e, e.FacingDeg, originalDeg, Time + seconds));
    }

    private void TickTurnBacks()
    {
        for (int i = _turnBacks.Count - 1; i >= 0; i--)
        {
            var t = _turnBacks[i];
            if (t.DueAt > Time + 1e-9) continue;
            _turnBacks.RemoveAt(i);
            // Đã đi hoặc đánh sang hướng khác thì lệnh mới quyết định hướng mặt.
            if (t.Entity.IsAlive && Math.Abs(t.Entity.FacingDeg - t.TurnedDeg) < 1e-6) t.Entity.FacingDeg = t.OriginalDeg;
        }
    }
}
