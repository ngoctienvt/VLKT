using System;

namespace VLKT.Core;

// zi7/gf59f: a separate host-seeded stream for each missile. No combat RNG on peers.
public sealed class WanderingMissile
{
    private readonly Random _random;
    private readonly double _distance, _turn;
    public double X { get; private set; }
    public double Z { get; private set; }
    public double Angle { get; private set; }
    public int Steps { get; private set; }
    public int Total { get; }

    public WanderingMissile(SkillEffectDef effect, int seed, double x, double z, double angle)
    {
        _random = new Random(seed);
        Angle = angle;
        X = x + Math.Cos(angle) * effect.MissileStartOffset;
        Z = z - Math.Sin(angle) * effect.MissileStartOffset;
        _distance = effect.TravelSpeed * CombatWorld.MissileStep;
        _turn = effect.TurnPerStepDeg * Math.PI / 180;
        Total = (int)((effect.Length - effect.MissileStartOffset) / _distance);
    }

    public void Advance()
    {
        if (Steps >= Total) return;
        Angle += (_random.NextDouble() * 2 - 1) * _turn;
        X += _distance * Math.Cos(Angle);
        Z -= _distance * Math.Sin(Angle);
        Steps++;
    }
}
