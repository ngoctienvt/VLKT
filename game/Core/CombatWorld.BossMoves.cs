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

    /// <summary>OnWave tại tâm mỗi đợt; StopAdvanceOnContact: gặp địch thì bỏ các bước sau và chạy OnEnd tại đây.</summary>
    private void ApplyWaveChildren(PendingStrike p, SkillEffectDef eff, List<CombatEntity> victims)
    {
        if (eff.OnWave.Count > 0) ScheduleChildren(p, eff.OnWave, p.CenterX, p.CenterZ, null);
        if (!eff.StopAdvanceOnContact) return;
        bool contact = victims.Any(v => v.IsAlive), last = p.Wave >= p.TotalWaves - 1;
        if (contact && !last)
            _pending.RemoveAll(q => q.CastId == p.CastId && q.EffectIndex == p.EffectIndex &&
                ReferenceEquals(q.Effect, p.Effect) && q.Wave > p.Wave);
        if ((contact || last) && eff.OnEnd.Count > 0) ScheduleChildren(p, eff.OnEnd, p.CenterX, p.CenterZ, null);
    }

    /// <summary>Một bước của đạn đuổi (HomingSpeed): khởi tạo ở bước đầu, bay, quét chạm rồi hẹn bước sau.</summary>
    private void StepHoming(PendingStrike p, SkillEffectDef eff)
    {
        if (!p.RepeatLocked)
        {
            if (!p.Caster.IsAlive) return;
            p.Target ??= AllEntities().Where(v => v.IsAlive && v.IsPlayer &&
                    SkillHitShapeResolver.TeamMatches(p.Caster, v, TargetTeam.Enemy))
                .OrderBy(v => double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ)).FirstOrDefault();
            double a = (p.Caster.FacingDeg + eff.HomingStartAngleDeg) * Math.PI / 180;
            p.CenterX = p.Caster.X + Math.Cos(a) * eff.MissileStartOffset;
            p.CenterZ = p.Caster.Z - Math.Sin(a) * eff.MissileStartOffset;
            p.RepeatLocked = p.ScatterLocked = true;
        }
        if (p.Target is { IsAlive: true } t)
        {
            double dx = t.X - p.CenterX, dz = t.Z - p.CenterZ, d = double.Hypot(dx, dz);
            if (d > 1e-9)
            {
                double step = eff.HomingSpeed * MissileStep;
                p.CenterX += dx / d * step;
                p.CenterZ += dz / d * step;
                (p.DirX, p.DirZ) = (dx / d, dz / d);
            }
        }
        bool contact = AllEntities().Any(v => v.IsAlive && SkillHitShapeResolver.TeamMatches(p.Caster, v, eff.TargetTeam) &&
            double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ) <= eff.HomingContactRadius);
        if (contact)
        {
            ScheduleChildren(p, eff.OnEnd, p.CenterX, p.CenterZ, null);
            return;
        }
        if (++p.RepeatIndex >= eff.HomingSteps) return;
        p.DueAt += MissileStep;
        _pending.Add(p);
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
