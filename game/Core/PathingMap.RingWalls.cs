using System;
using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Tường vòng tạm thời (vd. 18 trụ Thiên La Địa Võng e003 "TUONG CHAN" của DMAK zBt): không đi xuyên qua vòng tròn
/// bán kính Radius, dày 2 × HalfThickness. Đang đứng trong bề dày tường thì được đi ra.
/// </summary>
public sealed class RingWall
{
    public double X { get; init; }
    public double Z { get; init; }
    public double Radius { get; init; }
    public double HalfThickness { get; init; }
    public double ActiveFrom { get; init; }
    public double ExpiresAt { get; init; }
    public bool Active { get; set; }
}

public sealed partial class PathingMap
{
    public List<RingWall> RingWalls { get; } = new();

    /// <summary>Bước (x,z) → (tx,tz) bị tường vòng đang bật chặn: đổi phía hoặc bước vào bề dày tường.</summary>
    public bool CrossesRingWall(double x, double z, double tx, double tz, double radius)
    {
        foreach (var w in RingWalls)
        {
            if (!w.Active) continue;
            double ds = double.Hypot(x - w.X, z - w.Z), dt = double.Hypot(tx - w.X, tz - w.Z);
            double band = w.HalfThickness + radius;
            if (Math.Abs(ds - w.Radius) < band) continue;
            if ((ds < w.Radius) != (dt < w.Radius) || Math.Abs(dt - w.Radius) < band) return true;
        }
        return false;
    }
}
