using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using VLKT.Net;

namespace VLKT.AutoPlay;

/// <summary>Chụp trạng thái thế giới cho bộ não Auto: host đọc thẳng mô phỏng, client đọc phần host gửi.</summary>
public partial class AutoPlayDriver
{
    // Khi tắt Auto chỉ đọc sinh lực, nội lực và bình thuốc, không quét quái hay dựng danh sách chiêu.
    private AutoPlaySnapshot? BuildPotionSnapshot(PlayerSession s, double now)
    {
        var e = s.Entity;
        var stats = e.GetEffectiveStats();
        var channels = PotionChannels(s, now);
        bool hp = channels.HpCooldownRemaining <= 0 && e.CurrentHp * 100 < stats.MaxHp * s.AutoPlay.HpPotionThresholdPct;
        bool mp = channels.MpCooldownRemaining <= 0 && e.CurrentMp * 100 < stats.MaxMp * s.AutoPlay.MpPotionThresholdPct;
        if (!hp && !mp) return null;

        var bag = new List<AutoBagItem>();
        foreach (var item in s.Inventory.Bag)
            if (_main.Content.Items.GetValueOrDefault(item.ItemId)?.Potion is { } rule && (rule.Hp ? hp : mp))
                bag.Add(new(item.InstanceId, item.ItemId, item.Quantity, rule));
        if (bag.Count == 0) return null;
        return new AutoPlaySnapshot
        {
            NowSeconds = now, BagItems = bag, Potions = channels,
            Self = new AutoSelfState
            {
                IsAlive = e.IsAlive, Level = e.Level, ChuyenSinh = e.ChuyenSinh,
                CurrentHp = e.CurrentHp, MaxHp = stats.MaxHp, CurrentMp = e.CurrentMp, MaxMp = stats.MaxMp
            }
        };
    }

    private AutoPotionChannelState PotionChannels(PlayerSession s, double now)
    {
        var e = s.Entity;
        AutoPotionChannelState potions;
        if (_main.Net.IsHost)
        {
            potions = new AutoPotionChannelState(
                e.Potions.HpCooldownRemaining,
                e.Potions.HpPendingTotal,
                e.Potions.MpCooldownRemaining,
                e.Potions.MpPendingTotal);
        }
        else
        {
            double hpRem = Math.Max(e.Potions.HpCooldownRemaining, _clientHpPotEnd - now);
            double mpRem = Math.Max(e.Potions.MpCooldownRemaining, _clientMpPotEnd - now);
            double hpPend = hpRem > 5.0 ? _clientHpPotAmount * Math.Clamp(hpRem - 5.0, 0, 10) : 0;
            double mpPend = mpRem > 5.0 ? _clientMpPotAmount * Math.Clamp(mpRem - 5.0, 0, 10) : 0;
            potions = new AutoPotionChannelState(hpRem, hpPend, mpRem, mpPend);
        }

        return potions;
    }

    private AutoPlaySnapshot BuildSnapshot(PlayerSession s, double now)
    {
        var e = s.Entity;
        var potions = PotionChannels(s, now);
        var enemies = new List<AutoEntityInfo>();
        var allies = new List<AutoEntityInfo>();
        var loots = new List<AutoLootInfo>();
        AutoEntityInfo? selected = null;
        string selKey = _main.SelectedEntityId;
        string localKey = _main.LocalPeerKey;
        // Máy khách: thú, bẫy, quái đang đánh ai, buff/ngũ hành quái chỉ host biết → lấy từ trạng thái sống host gửi.
        var clientAuto = _main.Net.IsHost ? null : _main.Net.LastLiveSelf?.Auto;

        foreach (var kv in _main.ActorInfos.All)
        {
            var info = kv.Value;
            if (info.Kind == "M")
            {
                string mobId = info.Key.StartsWith("M_") ? info.Key[2..] : info.Key;
                IReadOnlyList<AutoBuffSnapshot>? buffs = null;
                string targetOfMob = "";
                double? homeX = null, homeZ = null;
                bool goingHome = false;
                ElementType el = info.Element;
                if (_main.Net.IsHost && _main.Net.Combat != null && _main.Net.Combat.FindEntity(mobId) is { } mobEnt)
                {
                    buffs = mobEnt.Buffs.ActiveBuffs
                        .Select(b => new AutoBuffSnapshot(b.Def.Id, b.Remaining, b.Def.IsDebuff, b.Def.Control))
                        .ToList();
                    el = mobEnt.GetEffectiveStats().Element;
                    if (_main.Net.Mobs.TryGetValue(mobId, out var mobEntry))
                    {
                        targetOfMob = mobEntry.ai.CurrentTargetId;
                        goingHome = mobEntry.ai.State == MobAiState.ReturnHome;
                    }
                    (homeX, homeZ) = (mobEnt.HomeX, mobEnt.HomeZ);
                }
                else if (clientAuto != null && clientAuto.Mobs.TryGetValue(mobId, out var liveMob))
                {
                    buffs = ToAutoBuffs(liveMob.Buffs);
                    el = liveMob.Element;
                    targetOfMob = liveMob.Target;
                    goingHome = liveMob.Back;
                    (homeX, homeZ) = (liveMob.Hx, liveMob.Hz);
                }
                bool isElite = info.IsBoss || info.Name.Contains("Tinh Anh", StringComparison.OrdinalIgnoreCase);
                var ae = new AutoEntityInfo(
                    mobId, info.Name, info.Level, info.ChuyenSinh,
                    info.Hp, info.MaxHp, info.IsBoss, isElite,
                    info.Hp > 0, info.X, info.Z, targetOfMob, buffs, el)
                    { HomeX = homeX, HomeZ = homeZ, ReturningHome = goingHome };
                ae = WithMobType(ae, info.UnitTypeId);
                enemies.Add(ae);
                if (info.Key == selKey) selected = ae;
            }
            else if (info.Kind == "P" && info.Key != localKey)
            {
                string peerEntityId = info.Key.StartsWith("P_") ? "player_" + info.Key[2..] : info.Key;
                IReadOnlyList<AutoBuffSnapshot>? buffs = null;
                if (_main.Net.IsHost && _main.Net.Combat != null && _main.Net.Combat.FindEntity(peerEntityId) is { } allyEnt)
                {
                    buffs = allyEnt.Buffs.ActiveBuffs
                        .Select(b => new AutoBuffSnapshot(b.Def.Id, b.Remaining, b.Def.IsDebuff, b.Def.Control))
                        .ToList();
                }
                else if (clientAuto != null && clientAuto.AllyBuffs.TryGetValue(peerEntityId, out var allyLive))
                    buffs = ToAutoBuffs(allyLive);
                allies.Add(new AutoEntityInfo(
                    peerEntityId, info.Name, info.Level, info.ChuyenSinh,
                    info.Hp, info.MaxHp, false, false,
                    info.Hp > 0, info.X, info.Z, "", buffs));
            }
            else if (info.Kind == "L")
            {
                // Điểm thu thập kỹ năng sống không bao giờ mất: Auto mà nhặt thì sẽ đứng thu thập mãi.
                if (GatherNodes.SkillForItem(info.UnitTypeId) != null) continue;
                string lootId = info.Key.StartsWith("L_") ? info.Key[2..] : info.Key;
                if (ThrownItems.IsThrown(lootId)) continue;   // đồ thả cho nhau: chỉ nhặt tay
                loots.Add(new AutoLootInfo(lootId, info.UnitTypeId, info.X, info.Z));
            }
        }

        // Tìm các thú triệu hồi đang sống, buff trên thú và số bẫy đang đặt của bản thân
        var pets = new HashSet<string>();
        var petBuffs = new List<AutoBuffSnapshot>();
        IReadOnlyDictionary<string, int> trapCounts;
        if (_main.Net.IsHost && _main.Net.Combat != null)
        {
            foreach (var ent in _main.Net.Combat.AllEntities())
            {
                if (!ent.IsAlive || !ent.IsSummon || ent.OwnerId != e.Id) continue;
                if (!string.IsNullOrEmpty(ent.PetKind)) pets.Add(ent.PetKind);
                foreach (var b in ent.Buffs.ActiveBuffs)
                    petBuffs.Add(new AutoBuffSnapshot(b.Def.Id, b.Remaining, b.Def.IsDebuff, b.Def.Control));
            }
            var hostTraps = new Dictionary<string, int>();
            foreach (var tr in _main.Net.Combat.Traps)
                if (tr.Owner == e)
                    hostTraps[tr.Skill.Id] = hostTraps.GetValueOrDefault(tr.Skill.Id) + 1;
            trapCounts = hostTraps;
        }
        else if (clientAuto != null)
        {
            foreach (var kind in clientAuto.PetKinds) pets.Add(kind);
            petBuffs.AddRange(ToAutoBuffs(clientAuto.PetBuffs));
            trapCounts = new Dictionary<string, int>(clientAuto.TrapCounts);
        }
        else
        {
            trapCounts = new Dictionary<string, int>(_clientTrapCounts);
        }

        double combatTime = _main.Net.IsHost && _main.Net.Combat != null ? _main.Net.Combat.Time : now;
        bool isSafeZone = _main.World.CurrentZone.IsSafeZone;

        return AutoPlaySnapshot.From(
            e, s.Inventory, s.Progression, _main.Content,
            now, combatTime, s.ZoneId, isSafeZone, potions,
            selected, enemies, allies, loots, _lastManualInputSeconds,
            s.AutoCastSkillId, pets, _main.Net.Pathing,
            activePetBuffs: petBuffs,
            activeTrapCounts: trapCounts,
            staminaOverride: _main.Net.IsHost ? null : (int)_main.LocalStamina,
            isChannelingOverride: _main.Net.IsHost ? null : (now < _clientChannelEnd),
            comboWindowsOverride: _main.Net.IsHost ? null : new Dictionary<string, (double, double)>(_clientComboWindows),
            moveSpeedOverride: _main.Net.IsHost ? null : _main.Net.LastLiveSelf?.MoveSpeed / 64.0);
    }

    private static List<AutoBuffSnapshot> ToAutoBuffs(List<LiveAutoBuffDto> src) =>
        src.Select(b => new AutoBuffSnapshot(b.Id, b.Remaining, b.IsDebuff, b.Control)).ToList();

    /// <summary>Số liệu cố định theo loại quái: cả host và client đều tra cùng một danh mục nên không cần gửi qua mạng.</summary>
    private AutoEntityInfo WithMobType(AutoEntityInfo mob, string unitTypeId)
    {
        mob = mob with { UnitTypeId = unitTypeId };
        var types = _main.Net.IsHost ? _main.Net.MobCatalog : _main.Content.Sandbox?.Units;
        if (types == null || !types.TryGetValue(unitTypeId, out var cat)) return mob;
        return mob with
        {
            AcquireRange = cat.AcquireRange,
            LeashRange = MobAiController.LeashFor(cat.AcquireRange),
            AttackReach = cat.AttackRange + cat.CollisionRadius + HeroCollisionRadius,
            MoveSpeed = cat.IsStaticDummy ? 0 : cat.MoveSpeed / 64.0,
        };
    }

    private double HeroCollisionRadius => _main.Net.LocalSession?.Entity.CollisionRadius ?? 0.5;
}
