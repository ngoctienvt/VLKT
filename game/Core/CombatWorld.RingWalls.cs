using System;
using System.Linq;

namespace VLKT.Core;

/// <summary>Vòng trụ chặn đường (DMAK Thiên La Liên Châu Võng zBt/lXa1/zBJ/zvth).</summary>
public sealed class RingWallDef
{
    /// <summary>Bán kính vòng trụ (lXa1: 250 wc3).</summary>
    public double Radius { get; set; } = 250 / 64.0;
    /// <summary>Bán kính va chạm mỗi trụ (e003 collision 20).</summary>
    public double PillarRadius { get; set; } = 20 / 64.0;
    /// <summary>Số trụ, mỗi trụ dựng sau 1 flaj (18 trụ cách 20°): vòng kín sau Pillars × flaj giây.</summary>
    public int Pillars { get; set; } = 18;
    /// <summary>Thời gian tồn tại (zBJ SeT = F9×5 nhịp .2s = F9 giây, F9 = DurationBase + DurationPerLevel × cấp).</summary>
    public double DurationBase { get; set; } = 4;
    public double DurationPerLevel { get; set; } = 1;
    /// <summary>zBY: đồng minh trong AllyPushRadius bị đẩy AllyPushDistance ra xa tâm trong .1s.</summary>
    public double AllyPushRadius { get; set; } = 500 / 64.0;
    public double AllyPushDistance { get; set; } = 300 / 64.0;
}

public sealed partial class SkillEffectDef
{
    public RingWallDef? RingWall { get; set; }
}

public sealed partial class CombatWorld
{
    private const double Flaj = 0.03125;

    private void CreateRingWall(CombatEntity caster, RingWallDef def, int lv, double cx, double cz)
    {
        foreach (var e in AllEntities().Where(e => e.IsAlive && e.Team == caster.Team
                     && double.Hypot(e.X - cx, e.Z - cz) <= def.AllyPushRadius).ToList())
        {
            double ang = Math.Atan2(e.Z - cz, e.X - cx);
            if (double.Hypot(e.X - cx, e.Z - cz) < 1e-6) ang = 0;
            Displace(e, Math.Cos(ang) * def.AllyPushDistance, Math.Sin(ang) * def.AllyPushDistance, 0.1);
        }
        if (Pathing == null) return;
        Pathing.RingWalls.Add(new RingWall
        {
            X = cx, Z = cz, Radius = def.Radius, HalfThickness = def.PillarRadius,
            ActiveFrom = Time + def.Pillars * Flaj, ExpiresAt = Time + def.DurationBase + def.DurationPerLevel * lv
        });
    }

    private void TickRingWalls()
    {
        if (Pathing == null || Pathing.RingWalls.Count == 0) return;
        Pathing.RingWalls.RemoveAll(w => w.ExpiresAt <= Time);
        foreach (var w in Pathing.RingWalls) w.Active = Time >= w.ActiveFrom - 1e-9;
    }
}
