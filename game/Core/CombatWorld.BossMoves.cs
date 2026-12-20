using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

public sealed partial class CombatWorld
{
    private readonly Dictionary<(int CastId, int EffectIndex), (double X, double Z)> _chaseCenters = new();
    private readonly List<(double DueAt, CombatEntity Who, double X, double Z)> _relocations = new();

    /// <summary>Trước khi quét: tâm đuổi theo anh hùng (ChaseHeroRadius) và dịch người thi triển tới tâm.</summary>
    private void ApplyCenterMoves(PendingStrike p, SkillEffectDef eff)
    {
        if (eff.ChaseHeroRadius > 0 && !p.RepeatLocked && _chaseCenters.TryGetValue((p.CastId, p.EffectIndex), out var c))
            (p.CenterX, p.CenterZ) = c;
        if (eff.CasterTeleportsToCenter && p.Caster.IsAlive)
            (p.Caster.X, p.Caster.Z) = (p.CenterX, p.CenterZ);
    }

    /// <summary>Sau khi quét: chốt tâm đuổi, hẹn đưa người thi triển về, lặp lại vùng nổ tại chỗ.</summary>
    private void AfterCenterMoves(PendingStrike p, SkillEffectDef eff)
    {
        if (eff.ChaseHeroRadius > 0)
        {
            var hero = AllEntities().Where(v => v.IsAlive && v.IsPlayer &&
                    SkillHitShapeResolver.TeamMatches(p.Caster, v, TargetTeam.Enemy) &&
                    double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ) <= eff.ChaseHeroRadius)
                .OrderBy(v => double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ)).FirstOrDefault();
            if (hero != null) _chaseCenters[(p.CastId, p.EffectIndex)] = (hero.X, hero.Z);
        }
        if (eff.CasterReturnAfterSeconds >= 0 && !p.RepeatLocked && p.Wave >= p.TotalWaves - 1)
        {
            _chaseCenters.Remove((p.CastId, p.EffectIndex));
            _relocations.Add((Time + eff.CasterReturnAfterSeconds, p.Caster, p.ReturnX, p.ReturnZ));
        }
        if (eff.RepeatTicks > 0 && p.RepeatIndex < eff.RepeatTicks)
        {
            var q = p.CopyStrike();
            q.RepeatIndex = p.RepeatIndex + 1;
            q.RepeatLocked = q.ScatterLocked = true;
            q.StrikeIndex = NextStrikeIndex(p.CastId);
            q.DueAt = Time + eff.RepeatInterval;
            _pending.Add(q);
        }
    }

    private void TickRelocations()
    {
        for (int i = _relocations.Count - 1; i >= 0; i--)
        {
            var r = _relocations[i];
            if (r.DueAt > Time + 1e-9) continue;
            _relocations.RemoveAt(i);
            if (r.Who.IsAlive) (r.Who.X, r.Who.Z) = (r.X, r.Z);
        }
    }
}
