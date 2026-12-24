using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VLKT.Core;

namespace VLKT.Net;

// Thú triệu hồi của người chơi (Cương Thi...): AI theo chủ / đánh quái, quái đánh lại được, hiện trên client.
public partial class CoopNetworkManager
{
    private readonly Dictionary<string, MobAiController> _petAi = new();
    private readonly Dictionary<string, PetFollowState> _petFollow = new();

    private sealed class PetFollowState
    {
        public readonly FollowMover Mover = new();
        /// <summary>Số giây còn đứng ở điểm được chỉ định (Dẫn Hồn Tà Chú) trước khi quay lại theo chủ.</summary>
        public double Hold;
        /// <summary>Bị bỏ xa: bỏ đánh, chạy về tới gần chủ mới nhận mục tiêu lại.</summary>
        public bool Recalled;
        /// <summary>Quái thú tự chọn đánh; xét lại mỗi PetThinkSeconds.</summary>
        public CombatEntity? Pick;
        public double Think;
    }

    // xey1: xa chủ > 1500 wc3 thì dịch tới sau lưng chủ; > 500 bỏ đánh chạy về. Bản gốc xét mỗi 2 giây nên thú đi từng đoạn
    // rồi dừng và chạy theo tốc độ riêng; ở đây xét liên tục và chạy ngang tốc độ chủ (yêu cầu của người chơi).
    private const double PetTeleportRange = 1500.0 / 64, PetMoveRange = 500.0 / 64, PetBehind = 100.0 / 64;
    /// <summary>Nhiều thú cùng theo thì con sau đứng xa hơn con trước chừng này để không chồng lên nhau.</summary>
    private const double PetSpacing = 1.7, PetRejoinSlack = 0.8;
    /// <summary>Đang đánh boss, hoặc chủ đứng lại, thì thú được xa chủ tới chừng này; chủ chạy khỏi quái thường thì chỉ trong LeashRange.</summary>
    private const double PetAssistRange = 16.0;
    private const double PetThinkSeconds = 0.4, OwnerHitMemorySeconds = 4.0, OwnerHitKeepSeconds = 1.5;

    /// <summary>Con quái chủ vừa đánh trúng bằng chiêu hoặc đòn thường, để thú phụ đánh cùng.</summary>
    private readonly Dictionary<string, (CombatEntity Mob, double At)> _ownerHits = new();

    private PlayerSession? SessionOfEntity(string entityId) => Sessions.Values.FirstOrDefault(s => s.Entity.Id == entityId);

    private IEnumerable<CombatEntity> PlayerPets() => Combat?.Summons.Where(p => p.IsAlive && p.PetKind != "") ?? Enumerable.Empty<CombatEntity>();

    private IEnumerable<CombatEntity> PetsInZone(string zoneId)
        => PlayerPets().Where(p => ZoneSpace.Same(SessionOfEntity(p.OwnerId)?.ZoneId, zoneId));

    /// <summary>Thứ của người chơi mà quái đánh được ngoài chính họ: thú và các mảnh tường đang chặn đường.</summary>
    private IEnumerable<CombatEntity> PlayerMinions() => PlayerPets().Concat(Combat?.Summons.Where(p => p.IsAlive && p.IsBarrier) ?? []);

    private IEnumerable<CombatEntity> MinionsInZone(string zoneId)
        => PlayerMinions().Where(p => ZoneSpace.Same(SessionOfEntity(p.OwnerId)?.ZoneId, zoneId));

    private MobAiController PetAiFor(CombatEntity pet)
    {
        if (_petAi.TryGetValue(pet.Id, out var ai)) return ai;
        var t = CuongThiData.ByUnit(pet.UnitTypeId);
        ai = new MobAiController
        {
            // Host tự chọn mục tiêu (PetTargeting) nên tầm của AI chỉ cần đủ rộng để không tự bỏ mục tiêu đó.
            AggroRange = PetTeleportRange, LeashRange = Math.Max(PetMoveRange, t?.AcquireRange ?? 0), AttackRange = t?.AttackRange ?? 1.8,
            ProvokedAggroRange = PetTeleportRange, HealOnReturnHome = false,
            WaypointReach = 0.08,
        };
        _petAi[pet.Id] = ai;
        return ai;
    }

    private void TickPets(double delta)
    {
        if (Combat == null) return;
        foreach (var id in _petAi.Keys.Where(id => !Combat.Summons.Any(p => p.Id == id && p.IsAlive)).ToList())
        { _petAi.Remove(id); _petFollow.Remove(id); }
        foreach (var pet in PlayerPets().ToList())
        {
            var owner = SessionOfEntity(pet.OwnerId);
            if (owner == null) { pet.CurrentHp = 0; continue; }
            pet.Tick(delta);
            var ai = PetAiFor(pet);
            var follow = PetFollowFor(pet);
            double behind = PetBehind + PetSpacing * PlayerPets().TakeWhile(p => p != pet).Count(p => p.OwnerId == pet.OwnerId);
            double speed = FollowMover.SpeedMps(pet, owner.Entity);
            ai.MoveSpeedMps = speed;
            follow.Hold = Math.Max(0, follow.Hold - delta);
            if (OwnerDistance(pet, owner) > PetTeleportRange || follow.Mover.IsStuck)
            {
                double fr = owner.Entity.FacingDeg * Math.PI / 180.0;
                (pet.X, pet.Z) = ResolveWalkablePos(owner.Entity.X - Math.Cos(fr) * behind, owner.Entity.Z + Math.Sin(fr) * behind);
                follow.Mover.Reset();
                follow.Hold = 0;
                ai.ForcedTarget = null;
                Combat.SetDanHonMark(owner.Entity, null);
            }
            if (ai.ForcedTarget is { IsAlive: false }) { ai.ForcedTarget = null; Combat.SetDanHonMark(owner.Entity, null); }
            UpdatePetRecall(pet, ai, follow, owner, behind);
            // Không có điểm chỉ định thì "nhà" là chỗ đang đứng: việc đi theo chủ do FollowMover lo.
            if (follow.Hold <= 0) { pet.HomeX = pet.X; pet.HomeZ = pet.Z; }
            var enemies = new List<CombatEntity>(2);
            if (!follow.Recalled && ThinkPetTarget(pet, owner, ai, follow, delta) is { } pick) enemies.Add(pick);
            if (ai.ForcedTarget != null && !enemies.Contains(ai.ForcedTarget)) enemies.Add(ai.ForcedTarget);
            ai.Update(pet, enemies, delta, _rng,
                onHit: (victim, dmg) =>
                {
                    EmitCombatVfx(CombatWorld.PetAttackSkillId, (float)victim.X, (float)victim.Z, (float)dmg.FinalDamage, dmg.IsCrit);
                    if (Mobs.TryGetValue(victim.Id, out var vm)) vm.ai.OnAttackedBy(pet, victim);
                    if (!victim.IsAlive && victim.Team != pet.Team && Mobs.ContainsKey(victim.Id)) HandleMobKilled(owner, victim);
                },
                pathing: Pathing,
                onAttacked: (attacker, victim) => { Combat?.ReactToBasicAttack(attacker, victim); Combat?.OnPetAttack(attacker, victim); });
            if (follow.Hold <= 0 && pet.IsAlive && ai.State == MobAiState.Idle && ai.CurrentTargetId == "" && CanPetWalk(pet))
                follow.Mover.Update(pet, owner.Entity, behind, speed, delta, Pathing);
            else follow.Mover.Reset();
        }
    }

    /// <summary>
    /// Host: đồng hành, thú hoặc Linh Điêu của chính người chơi trên máy này, để vẽ thẳng từ mô phỏng như nhân vật mình
    /// thay vì trễ qua snapshot. null nếu không phải.
    /// </summary>
    internal CombatEntity? LocalFollower(string entityId)
    {
        if (!IsHost || LocalSession is not { } me) return null;
        if (me.Companion?.Id == entityId) return me.Companion;
        if (_linhDieuFollowers.TryGetValue(me.PeerId, out var bird) && bird.Id == entityId) return bird;
        if (Combat == null) return null;
        foreach (var p in Combat.Summons)
            if (p.Id == entityId) return p.PetKind != "" && p.OwnerId == me.Entity.Id ? p : null;
        return null;
    }

    private PetFollowState PetFollowFor(CombatEntity pet)
        => _petFollow.TryGetValue(pet.Id, out var f) ? f : _petFollow[pet.Id] = new PetFollowState();

    private static double OwnerDistance(CombatEntity pet, PlayerSession owner)
        => double.Hypot(owner.Entity.X - pet.X, owner.Entity.Z - pet.Z);

    private static bool OwnerRunning(PlayerSession owner) => owner.Entity.AnimState == "Walk";

    private static double PetRange(MobAiController ai, PlayerSession owner, PetFollowState follow)
        => OwnerRunning(owner) && follow.Pick is not { IsAlive: true, IsBoss: true } ? ai.LeashRange : Math.Max(ai.LeashRange, PetAssistRange);

    private CombatEntity? ThinkPetTarget(CombatEntity pet, PlayerSession owner, MobAiController ai, PetFollowState follow, double delta)
    {
        follow.Think -= delta;
        if (follow.Think > 0 && follow.Pick is null or { IsAlive: true }) return follow.Pick;
        follow.Think = PetThinkSeconds;
        double range = PetRange(ai, owner, follow) + ai.AttackRange;
        var near = Mobs.Values.Where(m => m.entity.Id != ai.UnreachableTargetId && (m.zoneId == "world" || ZoneSpace.Same(m.zoneId, owner.ZoneId))
            && Math.Abs(m.entity.X - owner.Entity.X) <= range && Math.Abs(m.entity.Z - owner.Entity.Z) <= range)
            .Select(m => new PetTargeting.Candidate(m.entity, m.ai.CurrentTargetId));
        double acquire = CuongThiData.ByUnit(pet.UnitTypeId)?.AcquireRange ?? PetMoveRange;
        return follow.Pick = PetTargeting.Pick(pet, owner.Entity, near, OwnerTargetId(owner), follow.Pick?.Id ?? "", OwnerRunning(owner), range, acquire);
    }

    /// <summary>Con chủ đang đánh thường, không có thì con chủ vừa đánh trúng bằng chiêu.</summary>
    private string OwnerTargetId(PlayerSession owner)
    {
        if (!string.IsNullOrEmpty(owner.AutoAttackTargetMobId)) return owner.AutoAttackTargetMobId;
        return _ownerHits.TryGetValue(owner.Entity.Id, out var hit) && hit.Mob.IsAlive && Combat!.Time - hit.At <= OwnerHitMemorySeconds ? hit.Mob.Id : "";
    }

    private void NoteOwnerHit(DamageReport report)
    {
        if (report.Credited is not { IsPlayer: true } hero || report.Victim.Team == hero.Team || report.Tag.IsDot
            || report.Tag.Origin is not (DamageOrigin.Skill or DamageOrigin.BasicAttack or DamageOrigin.JianghuTome)) return;
        double now = Combat!.Time;
        // Chiêu diện rộng trúng nhiều con: giữ con đầu, chỉ đổi khi chủ thôi đánh nó hoặc nó chết.
        if (_ownerHits.TryGetValue(hero.Id, out var last) && last.Mob != report.Victim && last.Mob.IsAlive && now - last.At < OwnerHitKeepSeconds) return;
        _ownerHits[hero.Id] = (report.Victim, now);
    }

    private static bool CanPetWalk(CombatEntity pet)
        => pet.Buffs.CanMove && !pet.Buffs.IsConfused && !pet.IsDisplaced && !pet.Paused && pet.BaseStats.TocChay > 0;

    private static void UpdatePetRecall(CombatEntity pet, MobAiController ai, PetFollowState follow, PlayerSession owner, double behind)
    {
        double distance = OwnerDistance(pet, owner);
        if (ai.ForcedTarget != null || follow.Hold > 0) { follow.Recalled = false; return; }
        if (follow.Recalled) follow.Recalled = distance > behind + PetRejoinSlack;
        else if (distance > PetRange(ai, owner, follow))
        {
            follow.Recalled = true;
            follow.Pick = null;
            follow.Think = 0;
            pet.ActionLockTimer = 0;
        }
    }

    /// <summary>Dẫn Hồn Tà Chú (qy8qe): chỉ định mục tiêu cho Cương Thi, hoặc ra khoảng trống thì bỏ mục tiêu và đi tới điểm (trong 800).</summary>
    internal void CommandPet(PlayerSession s, string kind, CombatEntity? target, double tx, double tz)
    {
        var pet = Combat?.PetOf(s.Entity, kind);
        if (pet == null) return;
        var ai = PetAiFor(pet);
        Combat!.SetDanHonMark(s.Entity, null);
        if (target != null && target.Team != pet.Team) { ai.ForcedTarget = target; Combat.SetDanHonMark(s.Entity, target); return; }
        ai.ForcedTarget = null;
        if (double.Hypot(tx - s.Entity.X, tz - s.Entity.Z) < 800.0 / 64) { pet.HomeX = tx; pet.HomeZ = tz; PetFollowFor(pet).Hold = 2.0; }
    }

    private void AppendPetSnapshot(List<string> parts, string zoneId)
    {
        foreach (var p in PetsInZone(zoneId))
            parts.Add(FormattableString.Invariant($"C|{p.Id}|{p.Name}|{p.Level}|{p.X:F2}|{p.Z:F2}|{p.CurrentHp:F0}|{p.GetEffectiveStats().MaxHp:F0}|{p.FacingDeg:F0}|{p.AnimState}|{p.ActionSeq}|{p.UnitTypeId}|{p.OwnerId}"));
        if (Combat == null) return;
        foreach (var c in Combat.Corpses)
        {
            if (!ZoneSpace.Same(SessionOfEntity(c.OwnerId)?.ZoneId, zoneId)) continue;
            parts.Add(FormattableString.Invariant($"M|{c.Id}|Thi thể {c.Name}|1|{c.X:F2}|{c.Z:F2}|0|1|0|{c.UnitId}|{c.FacingDeg:F0}|0|Death|0||{c.OwnerId}|{c.Remaining:F1}|{(c.FromPet ? 1 : 0)}"));
        }
    }

    private Dictionary<int, string>? _jassToRuntimeItem;

    /// <summary>z1d: trao 1 Thi Phù bậc tier (zoh) vào hành trang.</summary>
    private void GrantThiPhu(CombatEntity e, int tier)
    {
        if (SessionOfEntity(e.Id) is not { } s || CuongThiData.ByTier(tier) is not { } t) return;
        _jassToRuntimeItem ??= (Content.Sandbox?.Links ?? Array.Empty<MapItemLink>())
            .Where(l => l.RuntimeId != null).GroupBy(l => l.ItemId).ToDictionary(g => g.Key, g => g.First().RuntimeId!);
        if (!_jassToRuntimeItem.TryGetValue(t.ThiPhuItem, out var id)) return;
        s.Inventory.AddItem(id, 1);
        PushPlayerState(s.PeerId);
    }

    /// <summary>Trao 1 vật phẩm theo chỉ số JASS (vd. Diệu Thủ Quyết trộm đồ); trả tên vật phẩm.</summary>
    private string? GiveJassItem(CombatEntity e, int jassItem)
    {
        if (SessionOfEntity(e.Id) is not { } s) return null;
        _jassToRuntimeItem ??= (Content.Sandbox?.Links ?? Array.Empty<MapItemLink>())
            .Where(l => l.RuntimeId != null).GroupBy(l => l.ItemId).ToDictionary(g => g.Key, g => g.First().RuntimeId!);
        if (!_jassToRuntimeItem.TryGetValue(jassItem, out var id) || !Content.Items.TryGetValue(id, out var def)) return null;
        if (!s.Inventory.AddItem(id, 1, stackable: def.Slot == EquipSlot.None)) return null;
        PushPlayerState(s.PeerId);
        return def.Name;
    }

    /// <summary>Dùng Thi Phù (zpD loại 3): gọi thi thể đã phong ấn ra tại chỗ.</summary>
    private string? TryUseThiPhu(PlayerSession s, ItemDefinition def)
    {
        if (JassIndexOfItem(def.Id) is not { } j || CuongThiData.ByThiPhuItem(j) is not { } type) return null;
        EnsureCombatWorld();
        Combat!.AddCorpse(s.Entity, type, s.Entity.X, s.Entity.Z);
        s.Inventory.RemoveItem(def.Id, 1);
        return $"Đã gọi ra thi thể {type.Name}.";
    }
}
