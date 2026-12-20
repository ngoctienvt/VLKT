using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VLKT.Core;

/// <summary>Cột chắn trong đấu trường; X/Z là độ lệch (m) so với tâm.</summary>
public sealed class ArenaPillar
{
    public double X { get; set; }
    public double Z { get; set; }
    public double Radius { get; set; } = 1.5;
}

/// <summary>
/// Đấu trường riêng của một phụ bản (không có trong map gốc): một sân tròn tự thiết kế đặt vào vùng trống của bản đồ,
/// thay cho việc dùng một góc địa hình WC3. Dữ liệu ở Content/arenas.json; host khoét đường đi (<see cref="ArenaCatalog.Carve"/>),
/// client dựng sàn/tường/cột, và mọi ải của phụ bản được dời vào đây (<see cref="ArenaCatalog.ApplyToDungeon"/>).
/// </summary>
public sealed class ArenaDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string DungeonId { get; set; } = "";
    public double CenterX { get; set; }
    public double CenterZ { get; set; }
    public double Radius { get; set; } = 30.0;
    public double PlayerOffsetX { get; set; } = -18.0;
    public double PlayerOffsetZ { get; set; }
    public double BossOffsetX { get; set; } = 10.0;
    public double BossOffsetZ { get; set; }
    public List<ArenaPillar> Pillars { get; set; } = new();

    public bool Contains(double x, double z, double margin = 0) => double.Hypot(x - CenterX, z - CenterZ) <= Radius + margin;
}

public static class ArenaCatalog
{
    /// <summary>Bề dày vành tường chặn quanh sân (m).</summary>
    public const double WallThickness = 4.0;
    private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };

    public static List<ArenaDef> Load(string contentDir)
    {
        string p = Path.Combine(contentDir, "arenas.json");
        if (!File.Exists(p)) return new();
        return JsonSerializer.Deserialize<List<ArenaDef>>(File.ReadAllText(p), Opts) ?? new();
    }

    /// <summary>Mở ô đi được trong sân, chặn vành tường và các cột. Gọi trước khi dựng vùng liên thông.</summary>
    public static void Carve(PathingMap map, ArenaDef a)
    {
        double outer = a.Radius + WallThickness;
        var (c0x, c0y) = map.WorldToCell(a.CenterX - outer, a.CenterZ + outer);
        var (c1x, c1y) = map.WorldToCell(a.CenterX + outer, a.CenterZ - outer);
        for (int cy = Math.Min(c0y, c1y); cy <= Math.Max(c0y, c1y); cy++)
        for (int cx = Math.Min(c0x, c1x); cx <= Math.Max(c0x, c1x); cx++)
        {
            if (!map.InBounds(cx, cy)) continue;
            var (gx, gz) = map.CellToWorld(cx, cy);
            double d = double.Hypot(gx - a.CenterX, gz - a.CenterZ);
            if (d > outer) continue;
            bool blocked = d > a.Radius;
            if (!blocked)
                foreach (var p in a.Pillars)
                    if (double.Hypot(gx - (a.CenterX + p.X), gz - (a.CenterZ + p.Z)) <= p.Radius) { blocked = true; break; }
            int i = cy * map.Width + cx;
            if (blocked) map.Flags[i] |= PathingMap.NoWalkBit;
            else map.Flags[i] &= unchecked((byte)~PathingMap.NoWalkBit);
        }
    }

    /// <summary>Dời điểm vào, điểm người chơi, tâm quái và boss của mọi ải vào đấu trường.</summary>
    public static void ApplyToDungeon(ArenaDef a, DungeonDefinition d)
    {
        double px = a.CenterX + a.PlayerOffsetX, pz = a.CenterZ + a.PlayerOffsetZ;
        d.EntryX = px; d.EntryZ = pz;
        foreach (var st in d.Stages)
        {
            st.PlayerSpawnX = px; st.PlayerSpawnZ = pz;
            st.MobCenterX = a.CenterX; st.MobCenterZ = a.CenterZ;
            st.BossSpawnX = a.CenterX + a.BossOffsetX; st.BossSpawnZ = a.CenterZ + a.BossOffsetZ;
            st.MobSpawnPoints = null;
            st.MobSpreadRadius = Math.Min(st.MobSpreadRadius, a.Radius * 0.6);
        }
    }
}
