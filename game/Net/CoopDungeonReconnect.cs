using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    // Nhân vật mới chưa có bản lưu và Test Nhanh dùng mã của lần chạy game này.
    private static readonly string ClientSessionId = Guid.NewGuid().ToString("N");
    private readonly Dictionary<string, long> _disconnectedMembers = new();
    private (float X, float Z, string Name)? _stageMessenger;

    private void RememberDungeonMember(PlayerSession s)
    {
        if (!_dungeonMembers.Remove(s.PeerId) || !InDungeon(s)
            || ActiveDungeon is not { IsCompleted: false, IsFailed: false }) return;
        _disconnectedMembers[s.DungeonOwnerKey] = s.PeerId;
        GD.Print($"[DungeonReconnect] left peer={s.PeerId} run={ActiveDungeon.InstanceId} stage={ActiveDungeon.CurrentStageIndex + 1}");
    }

    // Chỉ khôi phục chỗ trong lượt của host. Không mở lại ải, gọi thêm quái hay trả thưởng cho thời gian vắng mặt.
    private void RestoreDungeonPosition(PlayerSession s)
    {
        if (ActiveDungeon is { IsCompleted: false, IsFailed: false, CurrentStage: { } stage } run
            && _disconnectedMembers.Remove(s.DungeonOwnerKey, out long previous)
            && (s.IsDebugTestMode || s.Entity.ChuyenSinh >= stage.MemberMinChuyenSinh))
        {
            _dungeonMembers.Add(s.PeerId);
            s.ZoneId = ActiveDungeonZoneId;
            (s.Entity.X, s.Entity.Z) = StageEntry(stage, 0);
            foreach (var loot in GroundLoots.Values)
                if (loot.OwnerPeerId == previous && loot.DungeonInstanceId == run.InstanceId)
                    loot.OwnerPeerId = s.PeerId;
            GD.Print($"[DungeonReconnect] back peer={s.PeerId} run={run.InstanceId} stage={run.CurrentStageIndex + 1} mobs={run.RemainingWaveMobs}");
        }
        else if (Content.Dungeons.Values.Any(d => !d.OpenZone && d.ZoneId == s.ZoneId))
        {
            // Tọa độ trong bản lưu không cấp quyền vào một lượt khác.
            s.ZoneId = "bien_kinh";
            (s.Entity.X, s.Entity.Z) = ResolveWalkablePos(TownSpawn.x, TownSpawn.z);
        }
        else return;

        if (s.Companion != null) (s.Companion.X, s.Companion.Z) = (s.Entity.X, s.Entity.Z);
    }

    private (double X, double Z) StageEntry(DungeonStageDef stage, int index)
    {
        double x = stage.PlayerSpawnX ?? ActiveDungeon!.Def.EntryX;
        double z = stage.PlayerSpawnZ ?? ActiveDungeon!.Def.EntryZ;
        if (index > 0)
        {
            x += Math.Cos(index * 2.094) * 2.2;
            z += Math.Sin(index * 2.094) * 2.2;
        }
        return ResolveStagePos(stage, x, z);
    }
}
