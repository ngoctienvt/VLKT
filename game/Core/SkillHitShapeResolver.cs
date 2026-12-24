using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>Chọn nạn nhân theo dạng vùng trúng của effect.</summary>
public static class SkillHitShapeResolver
{
    public static (double X, double Z) WaveCenter(SkillEffectDef effect, int wave, double x, double z, double dx, double dz)
    {
        if (effect.AbsoluteWaveStepDeg != 0)
        {
            double angle = (effect.WaveAngleDeg + wave * effect.AbsoluteWaveStepDeg) * Math.PI / 180;
            double radius = effect.MissileStartOffset + wave * effect.WaveAdvance;
            return (x + radius * Math.Cos(angle), z - radius * Math.Sin(angle));
        }
        if (effect.WaveAngleAbsolute) (dx, dz) = (1, 0);
        double a = effect.WaveAngleDeg * Math.PI / 180;
        double distance = effect.MissileStartOffset + (wave + 1) * effect.WaveAdvance;
        return (x + distance * (dx * Math.Cos(a) + dz * Math.Sin(a)),
                z + distance * (dz * Math.Cos(a) - dx * Math.Sin(a)));
    }

    public static bool TeamMatches(CombatEntity caster, CombatEntity e, TargetTeam team) => team switch
    {
        TargetTeam.Enemy => e.Team != caster.Team,
        TargetTeam.Ally => e.Team == caster.Team,
        _ => ReferenceEquals(e, caster)
    };

    /// <summary>origin = thân người cast; center = điểm đích (hoặc tâm đợt rơi); dir = vector đơn vị.</summary>
    public static List<CombatEntity> Select(
        SkillEffectDef eff, CombatEntity caster,
        double ox, double oz, double dirX, double dirZ,
        double cx, double cz, CombatEntity? target,
        IEnumerable<CombatEntity> candidates)
    {
        var res = new List<CombatEntity>();
        if (eff.TargetTeam == TargetTeam.Self) { if (caster.IsAlive) res.Add(caster); return res; }

        if (eff.Shape == SkillShape.Single)
        {
            if (target != null && target.IsAlive && TeamMatches(caster, target, eff.TargetTeam)) res.Add(target);
            return res;
        }

        foreach (var e in candidates)
        {
            if (!e.IsAlive || !TeamMatches(caster, e, eff.TargetTeam)) continue;
            if (eff.OnlyTargetElement is { } only && e.GetEffectiveStats().Element != only) continue;
            if (Inside(eff, ox, oz, dirX, dirZ, cx, cz, e.X, e.Z)) res.Add(e);
        }
        return res;
    }

    public static bool Inside(SkillEffectDef eff, double ox, double oz, double dirX, double dirZ,
        double cx, double cz, double px, double pz)
    {
        switch (eff.Shape)
        {
            case SkillShape.TargetCircle:
                return double.Hypot(px - cx, pz - cz) <= eff.Radius;
            case SkillShape.SelfCircle:
                return double.Hypot(px - ox, pz - oz) <= eff.Radius;
            case SkillShape.Cone:
            {
                double dx = px - ox, dz = pz - oz, d = double.Hypot(dx, dz);
                if (d > eff.Length) return false;
                if (d < 1e-6) return true;
                double cos = (dx * dirX + dz * dirZ) / d;
                return Math.Acos(Math.Clamp(cos, -1, 1)) <= eff.ConeAngleDeg * Math.PI / 360.0;
            }
            case SkillShape.Line:
            {
                double dx = px - ox, dz = pz - oz;
                double along = dx * dirX + dz * dirZ;
                double side = Math.Abs(dx * -dirZ + dz * dirX);
                return along >= 0 && along <= eff.Length && side <= eff.LineWidth / 2.0;
            }
            default:
                return false;
        }
    }

    /// <summary>Khoảng cách vuông góc từ điểm tới đoạn thẳng a-b (cho dash gây sát thương).</summary>
    public static double DistanceToSegment(double px, double pz, double ax, double az, double bx, double bz)
    {
        double vx = bx - ax, vz = bz - az, len2 = vx * vx + vz * vz;
        if (len2 < 1e-9) return double.Hypot(px - ax, pz - az);
        double t = Math.Clamp(((px - ax) * vx + (pz - az) * vz) / len2, 0, 1);
        return double.Hypot(px - (ax + t * vx), pz - (az + t * vz));
    }
}
