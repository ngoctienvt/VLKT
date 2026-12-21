using System;
using System.Collections.Generic;
using System.Linq;

namespace VLKT.Core;

public sealed partial class CombatWorld
{
    private readonly Dictionary<(int CastId, int EffectIndex), (double X, double Z)> _chaseCenters = new();
    private readonly List<(double DueAt, CombatEntity Who, double X, double Z)> _relocations = new();
    private readonly List<(double DueAt, int CastId, int EffectIndex, CombatEntity Who, double X, double Z)> _originCaptures = new();
    private readonly Dictionary<(int CastId, int EffectIndex), (double Dx, double Dz)> _originShifts = new();
    private readonly List<(double DueAt, PendingStrike Strike)> _launchOriginCaptures = new();

    /// <summary>LaunchOriginLeadSeconds: hẹn ghi vị trí người thi triển làm gốc bay của viên đạn này.</summary>
    private void ScheduleLaunchOriginCapture(PendingStrike p, SkillEffectDef eff)
    {
        if (eff.LaunchOriginLeadSeconds <= 0) return;
        double at = p.DueAt - eff.LaunchOriginLeadSeconds;
        if (at <= Time + 1e-9) (p.ReturnX, p.ReturnZ) = (p.Caster.X, p.Caster.Z);
        else _launchOriginCaptures.Add((at, p));
    }

    /// <summary>WaveOriginLiveAtSeconds: hẹn đọc vị trí người thi triển; các đợt dời theo độ lệch so với chỗ lúc thi triển.</summary>
    private void ScheduleOriginCapture(CombatEntity caster, SkillEffectDef eff, int castId, int idx)
    {
        if (eff.WaveOriginLiveAtSeconds < 0) return;
        _originCaptures.Add((Time + eff.WaveOriginLiveAtSeconds, castId, idx, caster, caster.X, caster.Z));
    }

    /// <summary>Trước khi quét: tâm đuổi theo anh hùng (ChaseHeroRadius) và dịch người thi triển tới tâm.</summary>
    private void ApplyCenterMoves(PendingStrike p, SkillEffectDef eff)
    {
        if (eff.WaveOriginLiveAtSeconds >= 0 && _originShifts.TryGetValue((p.CastId, p.EffectIndex), out var sh))
        {
            p.CenterX += sh.Dx; p.CenterZ += sh.Dz;
            p.OriginX += sh.Dx; p.OriginZ += sh.Dz;
            if (p.Wave >= p.TotalWaves - 1) _originShifts.Remove((p.CastId, p.EffectIndex));
        }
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
                .LastOrDefault(); // iHyub/odnqb: vòng FirstOfGroup ghi đè tâm, nên giữ anh hùng duyệt sau cùng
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
            if (eff.HomingRandomTargetRadius > 0)
            {
                var pool = AllEntities().Where(v => v.IsAlive && !v.Invulnerable &&
                        SkillHitShapeResolver.TeamMatches(p.Caster, v, TargetTeam.Enemy) &&
                        double.Hypot(v.X - p.Caster.X, v.Z - p.Caster.Z) <= eff.HomingRandomTargetRadius).ToList();
                if (pool.Count == 0) return;
                p.Target = pool[Rng.Next(pool.Count)];
            }
            p.Target ??= AllEntities().Where(v => v.IsAlive && v.IsPlayer &&
                    SkillHitShapeResolver.TeamMatches(p.Caster, v, TargetTeam.Enemy))
                .OrderBy(v => double.Hypot(v.X - p.CenterX, v.Z - p.CenterZ)).FirstOrDefault();
            double a = (p.Caster.FacingDeg + eff.HomingStartAngleDeg) * Math.PI / 180;
            p.CenterX = p.Caster.X + Math.Cos(a) * eff.MissileStartOffset;
            p.CenterZ = p.Caster.Z - Math.Sin(a) * eff.MissileStartOffset;
            p.RepeatLocked = p.ScatterLocked = true;
            if (p.Target != null)
                OnMissileLaunch?.Invoke(new(p.CastId, p.Caster.Id, p.Skill.Id, p.EffectIndex, p.Wave, p.CenterX, p.CenterZ,
                    Math.Atan2(-(p.Target.Z - p.CenterZ), p.Target.X - p.CenterX) * 180 / Math.PI, p.Target.Id,
                    eff.HomingSpeed, eff.HomingSteps * MissileStep, eff.HomingContactRadius));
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
        for (int i = _launchOriginCaptures.Count - 1; i >= 0; i--)
        {
            var c = _launchOriginCaptures[i];
            if (c.DueAt > Time + 1e-9) continue;
            _launchOriginCaptures.RemoveAt(i);
            (c.Strike.ReturnX, c.Strike.ReturnZ) = (c.Strike.Caster.X, c.Strike.Caster.Z);
        }
        for (int i = _originCaptures.Count - 1; i >= 0; i--)
        {
            var c = _originCaptures[i];
            if (c.DueAt > Time + 1e-9) continue;
            _originCaptures.RemoveAt(i);
            _originShifts[(c.CastId, c.EffectIndex)] = (c.Who.X - c.X, c.Who.Z - c.Z);
        }
        for (int i = _relocations.Count - 1; i >= 0; i--)
        {
            var r = _relocations[i];
            if (r.DueAt > Time + 1e-9) continue;
            _relocations.RemoveAt(i);
            if (r.Who.IsAlive) (r.Who.X, r.Who.Z) = (r.X, r.Z);
        }
    }
}
