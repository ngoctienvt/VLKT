using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

// Client: chép các mảnh tường của host vào bản đồ đường đi, để bước đi dự đoán dừng và vòng đúng như host.
public partial class CoopNetworkManager
{
    private void MirrorWallPiece(SummonEventDto? s)
    {
        if (IsHost || s == null || Pathing is not { } map) return;
        if (s.Phase == "expired") { map.RemoveBlocker(s.EntityId); return; }
        if (s.Phase != "created" || !Content.Skills.TryGetValue(s.SkillId, out var skill)) return;
        if (skill.Effects.Select(e => e.UnitWall).FirstOrDefault(w => w != null) is { } wall)
            map.AddBlocker(s.EntityId, s.X, s.Z, map.SealedRadius(wall.Spacing));
    }
}
