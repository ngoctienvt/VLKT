using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;

namespace VLKT.Net;

/// <summary>Đồ rơi riêng từng người và độ khó theo số người tham gia (luật ở <see cref="CoopBalance"/>).</summary>
public partial class CoopNetworkManager
{
    private static bool IsDungeonMobId(string id) => id.StartsWith("dg_", StringComparison.Ordinal);

    /// <summary>Quái tăng sức theo số người: mọi quái phụ bản (trừ rương thưởng), boss và Tinh Anh ngoài bản đồ.</summary>
    private static bool ScalesWithParty(CombatEntity mob) =>
        !mob.IsStaticDummy && !mob.Id.StartsWith("dg_chest_", StringComparison.Ordinal)
        && (IsDungeonMobId(mob.Id) || mob.IsBoss || mob.IsElite);

    private void UpdatePartyScaling(CombatEntity mob)
    {
        if (!ScalesWithParty(mob))
        {
            CoopBalance.SetPartySize(mob, 1); // Tinh Anh hồi sinh lại thành quái thường
            return;
        }
        bool dungeon = IsDungeonMobId(mob.Id);
        int present = Sessions.Values.Count(p => dungeon
            ? p.ZoneId == ActiveDungeonZoneId
            : p.ZoneId != ActiveDungeonZoneId && InParticipationRange(p, mob));
        if (Math.Max(1, present) == mob.PartySize) return;
        bool damaged = mob.CurrentHp < mob.GetEffectiveStats().MaxHp * 0.999;
        CoopBalance.SetPartySize(mob, CoopBalance.ScalingPlayers(mob.PartySize, present, dungeon, damaged));
    }

    private static bool InParticipationRange(PlayerSession p, CombatEntity mob) =>
        double.Hypot(p.Entity.X - mob.X, p.Entity.Z - mob.Z) <= CoopBalance.ParticipationRange;

    /// <summary>
    /// Người được chia đồ: trong phụ bản là người hạ và cả đội ở trong đó; ngoài bản đồ theo <see cref="CoopBalance.WorldLoot"/>.
    /// Người vừa gục vẫn có phần.
    /// </summary>
    private List<PlayerSession> LootRecipients(PlayerSession killer, CombatEntity mob) =>
        Sessions.Values.Where(p => DeliveryFor(p, killer, mob) != LootDelivery.None).ToList();

    private LootDelivery DeliveryFor(PlayerSession p, PlayerSession killer, CombatEntity mob)
    {
        bool isKiller = p.PeerId == killer.PeerId;
        if (IsDungeonMobId(mob.Id))
            return isKiller || p.ZoneId == ActiveDungeonZoneId ? LootDelivery.Ground : LootDelivery.None;
        return CoopBalance.WorldLoot(IsRoomWideBoss(mob), isKiller, ZoneSpace.Same(p.ZoneId, killer.ZoneId) && InParticipationRange(p, mob));
    }

    /// <summary>Boss ngoài bản đồ chia đồ cho cả phòng. Thủ lĩnh Quỷ Môn Hồi Lang thuộc một phụ bản dạng khu mở nên không tính.</summary>
    private static bool IsRoomWideBoss(CombatEntity mob) => mob.IsBoss && QuyMonZone.StageOf(mob.UnitTypeId) == 0;

    /// <summary>
    /// Cho mỗi người một bản riêng của món đồ: người ở gần thấy bản của mình dưới đất tại cùng chỗ,
    /// người ở xa nhận thẳng vào túi (<see cref="CoopBalance.WorldLoot"/>).
    /// </summary>
    private void DropForEach(IEnumerable<PlayerSession> recipients, PlayerSession killer, CombatEntity mob, string itemId, int quantity,
        double x, double z, DungeonInstance? dungeon = null)
    {
        var def = Content.Items.GetValueOrDefault(itemId);
        foreach (var p in recipients)
        {
            if (DeliveryFor(p, killer, mob) == LootDelivery.Bag)
            {
                DungeonRewards.Give(p.Inventory, itemId, quantity);
                SayReward(p.PeerId, $"Đồng đội hạ {mob.Name}, nhận vào túi: {def?.Name ?? itemId}{(quantity > 1 ? $" ×{quantity}" : "")}.");
                continue;
            }
            var loot = new GroundLoot
            {
                OwnerPeerId = p.PeerId,
                DungeonInstanceId = dungeon?.InstanceId,
                DungeonStage = dungeon?.CurrentStageIndex ?? -1,
                ZoneId = killer.ZoneId, ItemId = itemId, Quantity = quantity,
                DisplayName = def?.Name ?? itemId,
                Rarity = def?.Rarity ?? ItemRarity.Green,
                X = x, Z = z
            };
            GroundLoots[loot.LootId] = loot;
        }
    }

    /// <summary>Đồ của ải vừa xong mà người này chưa nhặt, để ghi vào bảng kết quả phụ bản.</summary>
    private static (List<GroundLoot> Mine, Vector2 Target) UnclaimedDrops(IEnumerable<GroundLoot> loots, long peerId)
    {
        var mine = loots.Where(l => l.OwnerPeerId == 0 || l.OwnerPeerId == peerId).ToList();
        return (mine, mine.Count == 0 ? default : new((float)mine[0].X, (float)mine[0].Z));
    }
}
