using System;
using System.Collections.Generic;

namespace VLKT.Core;

public sealed partial class CombatWorld
{
    private sealed class Steering
    {
        public double Start, Speed;
        public int Steps, Done;
        public (double X, double Z) Aim, Before;
    }

    private readonly Dictionary<CombatEntity, Steering> _steering = new();

    private void StartSteering(CombatEntity hero, SkillCastSpec spec, (double X, double Z) aim)
    {
        hero.IsSteering = true;
        _steering[hero] = new Steering { Start = Time, Speed = spec.SteerSpeed, Aim = aim,
            Steps = (int)Math.Round(spec.SteerSeconds * 32), Before = (hero.X, hero.Z) };
    }

    public void SetSteeringAim(CombatEntity hero, double x, double z)
    {
        if (double.IsFinite(x) && double.IsFinite(z) && _steering.TryGetValue(hero, out var s))
            s.Aim = (x, z);
    }

    // vpkv samples the circle before moving, but places the finisher ahead of the new position.
    private (double X, double Z) FollowPosition(PendingStrike p, SkillEffectDef effect)
        => effect.Shape == SkillShape.SelfCircle && p.Skill.Cast?.SteerSeconds > 0 &&
           _steering.TryGetValue(p.Caster, out var state) ? state.Before : (p.Caster.X, p.Caster.Z);

    private void AdvanceSteering(double until)
    {
        foreach (var (hero, s) in _steering)
        {
            while (hero.IsAlive && s.Done < s.Steps && s.Start + (s.Done + 1) / 32.0 <= until + 1e-9)
            {
                s.Done++;
                s.Before = (hero.X, hero.Z);
                if (double.Hypot(s.Aim.X - hero.X, s.Aim.Z - hero.Z) >= 1.0 / 64)
                    hero.FaceTowards(s.Aim.X, s.Aim.Z);
                double a = hero.FacingDeg * Math.PI / 180;
                double x = hero.X + Math.Cos(a) * s.Speed / 32;
                double z = hero.Z - Math.Sin(a) * s.Speed / 32;
                if (Pathing == null || Pathing.IsWalkable(x, z, 0)) (hero.X, hero.Z) = (x, z);
            }
            if (hero.IsAlive && s.Done < s.Steps) continue;
            hero.IsSteering = false;
            _steering.Remove(hero);
        }
    }
}
