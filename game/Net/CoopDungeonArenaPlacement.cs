using System.Runtime.CompilerServices;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Đặt người chơi/quái/boss phụ bản vào đấu trường của ải (xem <see cref="DungeonArenaPlacement"/>).</summary>
public partial class CoopNetworkManager
{
    private sealed class ArenaInfo { public int Region = -1; }
    private readonly ConditionalWeakTable<DungeonStageDef, ArenaInfo> _stageArenas = new();

    private int StageArenaRegion(DungeonStageDef stg)
    {
        if (Pathing == null) return -1;
        if (_stageArenas.TryGetValue(stg, out var cached)) return cached.Region;
        int region = DungeonArenaPlacement.ArenaRegion(Pathing,
            stg.PlayerSpawnX ?? ActiveDungeon?.Def.EntryX ?? 0, stg.PlayerSpawnZ ?? ActiveDungeon?.Def.EntryZ ?? 0,
            stg.MobCenterX, stg.MobCenterZ, stg.BossSpawnX, stg.BossSpawnZ);
        _stageArenas.Add(stg, new ArenaInfo { Region = region });
        return region;
    }

    /// <summary>Điểm đi được của ải, ưu tiên nằm trong đấu trường của ải.</summary>
    private (double x, double z) ResolveStagePos(DungeonStageDef? stg, double x, double z)
    {
        if (Pathing == null || stg == null) return ResolveWalkablePos(x, z);
        return DungeonArenaPlacement.Resolve(Pathing, StageArenaRegion(stg), x, z);
    }
}
