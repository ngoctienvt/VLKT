using System.Collections.Generic;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoPartySupportRulesTests
{
    private static SkillDefinition AllyHeal() => new()
    {
        Id = "nga_my_03", Name = "Phổ Tế Chúng Sinh", Cooldown = 5, ManaCost = 20, Range = 10,
        Cast = new SkillCastSpec { Targeting = SkillTargeting.Ally },
        Effects = new List<SkillEffectDef>
        {
            new() { Kind = SkillEffectKind.Heal, TargetTeam = TargetTeam.Ally, HealPctMaxHp = 0.3 }
        }
    };

    private static SkillDefinition AllyRevive() => new()
    {
        Id = "nga_my_12", Name = "Đại Từ Đại Bi Chú", Cooldown = 30, ManaCost = 50, Range = 8,
        Cast = new SkillCastSpec { Targeting = SkillTargeting.Point },
        Effects = new List<SkillEffectDef>
        {
            new()
            {
                Kind = SkillEffectKind.Heal,
                TargetTeam = TargetTeam.Ally,
                ReviveAlly = new ReviveAllyDef { Radius = 5, CostItemId = "xa_loi_kim_don" }
            }
        }
    };

    private static AutoEntityInfo Ally(string id, double hpPct, bool alive = true, ControlStatus ctrl = ControlStatus.None)
        => new(id, id, 50, 0, hpPct * 10, 1000, false, false, alive, 3, 0,
            Buffs: ctrl != ControlStatus.None ? new[] { new AutoBuffSnapshot("debuff_cc", 3, true, ctrl) } : null);

    [Fact]
    public void HealsLowestHpAlly_Below60Pct_AndPrioritizesSelfWhenUnderEmergency()
    {
        var heal = AllyHeal();
        var allies = new[] { Ally("a1", 80), Ally("a2", 50), Ally("a3", 55) };
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat, AllyHealThresholdPct = 60.0, EmergencyHpThresholdPct = 30.0 };

        // Bản thân 90% -> hồi cho đồng đội thấp máu nhất (a2 = 50%)
        var snapHealthySelf = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "player_1", CurrentHp = 900, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int> { ["nga_my_03"] = 10 }
            },
            BranchSkills = new[] { heal },
            NearbyAllies = allies
        };
        var intentAlly = AutoPlayBrain.Decide(snapHealthySelf, cfg, null, new AutoPlayState());
        Assert.Equal(AutoIntentKind.CastSkill, intentAlly.Kind);
        Assert.Equal("a2", intentAlly.TargetId);

        // Bản thân 25% (dưới ngưỡng nguy hiểm 30%) và thuốc đang hồi -> ưu tiên hồi chính mình trước!
        var snapLowSelf = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "player_1", CurrentHp = 250, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int> { ["nga_my_03"] = 10 }
            },
            Potions = new AutoPotionChannelState(HpCooldownRemaining: 10, 0, 0, 0),
            BranchSkills = new[] { heal },
            NearbyAllies = allies
        };
        var intentSelf = AutoPlayBrain.Decide(snapLowSelf, cfg, null, new AutoPlayState());
        Assert.Equal(AutoIntentKind.CastSkill, intentSelf.Kind);
        Assert.Equal("player_1", intentSelf.TargetId);
    }

    [Fact]
    public void ReviveAlly_OnlyWhenHasCostItem_AndNoNearbyEnemies()
    {
        var rev = AllyRevive();
        var deadAlly = Ally("a_dead", 0, alive: false);
        var mob = new AutoEntityInfo("m1", "Quái", 30, 0, 500, 500, false, false, true, 3, 0);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };

        // Có quái gần -> không hồi sinh
        var snapDanger = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState { Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000, IsAlive = true, CanCast = true, SkillLevels = new Dictionary<string, int> { ["nga_my_12"] = 10 } },
            BranchSkills = new[] { rev },
            NearbyAllies = new[] { deadAlly },
            NearbyEnemies = new[] { mob },
            BagItems = new[] { new AutoBagItem("i1", "xa_loi_kim_don", 2, null) }
        };
        Assert.Null(AutoPartySupportRules.Decide(snapDanger, cfg, null, out _, out _));

        // Hết quái nhưng thiếu Xá Lợi Kim Đơn -> không hồi sinh
        var snapNoItem = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState { Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000, IsAlive = true, CanCast = true, SkillLevels = new Dictionary<string, int> { ["nga_my_12"] = 10 } },
            BranchSkills = new[] { rev },
            NearbyAllies = new[] { deadAlly },
        };
        Assert.Null(AutoPartySupportRules.Decide(snapNoItem, cfg, null, out _, out _));

        // Hết quái + có Xá Lợi Kim Đơn -> hồi sinh!
        var snapOk = new AutoPlaySnapshot
        {
            NowSeconds = 10, CombatTimeSeconds = 10,
            Self = new AutoSelfState { Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000, IsAlive = true, CanCast = true, SkillLevels = new Dictionary<string, int> { ["nga_my_12"] = 10 } },
            BranchSkills = new[] { rev },
            NearbyAllies = new[] { deadAlly },
            BagItems = new[] { new AutoBagItem("i1", "xa_loi_kim_don", 2, null) }
        };
        var intent = AutoPartySupportRules.Decide(snapOk, cfg, null, out _, out _);
        Assert.Equal(AutoIntentKind.CastSkill, intent?.Kind);
        Assert.Equal("nga_my_12", intent?.SkillId);
        Assert.Equal("a_dead", intent?.TargetId);
    }
}
