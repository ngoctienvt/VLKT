#if DEBUG
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

public partial class CoopNetworkManager
{
    /// <summary>follow-smoke: gọi đồng hành và một Cương Thi cạnh người chơi, dọn quái quanh đó để chỉ thử việc đi theo.</summary>
    internal (CombatEntity Friend, CombatEntity Pet) PlaceFollowersForSmoke(PlayerSession s, string petUnit)
    {
        foreach (var id in Mobs.Where(m => double.Hypot(m.Value.entity.X - s.Entity.X, m.Value.entity.Z - s.Entity.Z) < 60).Select(m => m.Key).ToList()) Mobs.Remove(id);
        SpawnCompanion(s);
        var pet = CuongThiRules.Build(CuongThiData.ByUnit(petUnit)!, s.Entity, 1, "petsmoke_follow");
        pet.X -= 1.5;
        Combat!.Register(pet);
        Combat.Summons.Add(pet);
        return (s.Companion!, pet);
    }

    internal void MoveForSmoke(PlayerSession s, double x, double z) => IssueMoveOrder(s, x, z, forceRecompute: true);
}
#endif
