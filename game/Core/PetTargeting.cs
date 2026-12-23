using System.Collections.Generic;

namespace VLKT.Core;

/// <summary>
/// Thú triệu hồi chọn mục tiêu thay cho "đánh con gần nhất": (1) con chủ đang đánh, (2) con đang đánh chủ,
/// (3) con đang đánh thú hay đồng đội, (4) quái đứng yên trong tầm phát hiện, chỉ khi chủ dừng lại (chạy ngang thì không kéo thêm quái).
/// Đang đánh boss đã vào trận thì giữ boss, chỉ bỏ khi chủ chuyển sang đánh con khác.
/// Cùng mức thì giữ con đang đánh, nếu không thì lấy con gần thú nhất.
/// </summary>
public static class PetTargeting
{
    /// <summary>Quái ứng viên và id mục tiêu nó đang nhắm (rỗng = đang rảnh).</summary>
    public readonly record struct Candidate(CombatEntity Mob, string TargetId);

    /// <param name="ownerRange">Quái phải ở trong khoảng này tính từ chủ.</param>
    /// <param name="acquireRange">Tầm tự phát hiện quái đang rảnh, tính từ thú.</param>
    public static CombatEntity? Pick(CombatEntity pet, CombatEntity owner, IEnumerable<Candidate> candidates,
        string ownerTargetId, string currentId, bool ownerMoving, double ownerRange, double acquireRange)
    {
        CombatEntity? best = null;
        int bestRank = 0;
        double bestDist = 0;
        foreach (var (mob, targetId) in candidates)
        {
            if (!mob.IsAlive || mob.Invulnerable || mob.Team == pet.Team || mob.Buffs.IsStealthed) continue;
            if (BasicAttackSwing.Distance(mob, owner) > ownerRange) continue;
            double dist = BasicAttackSwing.Distance(mob, pet);
            int rank = mob.Id == ownerTargetId ? 4 : targetId == owner.Id ? 3 : targetId != "" ? 2
                : !ownerMoving && dist <= acquireRange ? 1 : 0;
            if (rank == 0) continue;
            if (mob.Id == currentId)
            {
                dist = -1;
                if (mob.IsBoss && rank == 2) rank = 3;
            }
            if (rank < bestRank || rank == bestRank && dist >= bestDist) continue;
            (best, bestRank, bestDist) = (mob, rank, dist);
        }
        return best;
    }
}
