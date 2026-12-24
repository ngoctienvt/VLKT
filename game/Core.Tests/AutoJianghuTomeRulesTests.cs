using System.Collections.Generic;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoJianghuTomeRulesTests
{
    private static AutoPlaySnapshot MakeSnap(
        int tome, int lv = 5, double hp = 1000, double maxHp = 1000, double mp = 1000, double maxMp = 1000,
        bool hasTomeBuff = false, double cd = 0, bool isMelee = true, AutoEntityInfo? target = null, double now = 10.0, int cooldownTome = 0)
    {
        var buffs = new List<AutoBuffSnapshot>();
        if (hasTomeBuff) buffs.Add(new AutoBuffSnapshot(JianghuTomeRules.BuffId(tome), 30, false));
        var cds = new Dictionary<string, double>();
        if (cd > 0) cds[JianghuTomeRules.CooldownKey(cooldownTome > 0 ? cooldownTome : tome)] = cd;

        return new AutoPlaySnapshot
        {
            NowSeconds = now,
            CombatTimeSeconds = now,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = hp, MaxHp = maxHp, CurrentMp = mp, MaxMp = maxMp,
                IsAlive = true, CanCast = true, IsMeleeBranch = isMelee,
                JianghuEquipped = tome, JianghuEquippedLevel = lv,
                ActiveBuffs = buffs, SkillCooldowns = cds
            },
            SelectedTarget = target,
            NearbyEnemies = target != null ? new[] { target } : new AutoEntityInfo[0]
        };
    }

    [Fact]
    public void EachTomeHasItsOwnCooldown()
    {
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(8, cd: 100), new AutoPlayConfig(), new AutoPlayState(), null, 0, out _, out _));
        Assert.NotNull(AutoJianghuTomeRules.Decide(MakeSnap(8, cd: 100, cooldownTome: 9), new AutoPlayConfig(), new AutoPlayState(), null, 0, out _, out _));
    }

    [Theory]
    [InlineData(8)]  // Kim Thiền Phổ
    [InlineData(11)] // Thiên Hà Mật Tịch
    [InlineData(12)] // Tử Hà Mật Tịch
    public void MaintenanceTomes_8_11_12_CastEvenWithoutTarget(int tome)
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };
        var intent = AutoJianghuTomeRules.Decide(MakeSnap(tome), cfg, new AutoPlayState(), target: null, 0, out _, out _);
        Assert.NotNull(intent);
        Assert.Equal(AutoIntentKind.PressTomeV, intent!.Kind);
    }

    [Fact]
    public void TuLaMatTich_9_RequiresEliteOrCluster_AndHpAbove70Pct()
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };
        var normal = new AutoEntityInfo("m1", "Quái", 30, 0, 1000, 1000, false, false, true, 2, 0);
        var elite = new AutoEntityInfo("e1", "Tinh Anh", 50, 0, 1000, 1000, false, true, true, 2, 0);
        var state = new AutoPlayState();
        state.UpdateCombatTimer(0, elite);

        // Normal mob -> NO
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(9, hp: 900, target: normal, now: 5), cfg, state, normal, 0, out _, out _));

        // Elite, HP 69% -> NO
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(9, hp: 690, target: elite, now: 5), cfg, state, elite, 0, out _, out _));

        // Elite, HP 75% -> YES
        var ok = AutoJianghuTomeRules.Decide(MakeSnap(9, hp: 750, target: elite, now: 5), cfg, state, elite, 0, out _, out _);
        Assert.Equal(AutoIntentKind.PressTomeV, ok?.Kind);
    }

    [Fact]
    public void LangBaVuBo_20_OffByDefault_AndWhenEnabledTurnsOffOnLowMana()
    {
        var cfgOff = new AutoPlayConfig { Tier = AutoPlayTier.Afk, EnableLangBaAuto = false };
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(20), cfgOff, new AutoPlayState(), null, plannedTravelDistance: 25, out _, out _));

        var cfgOn = new AutoPlayConfig { Tier = AutoPlayTier.Afk, EnableLangBaAuto = true, MpPotionThresholdPct = 40.0 };

        // Already active & traveling far with high mana -> do NOT press V (would turn off!)
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(20, mp: 800, hasTomeBuff: true), cfgOn, new AutoPlayState(), null, plannedTravelDistance: 25, out _, out _));

        // Already active & mana below threshold -> press V to turn OFF
        var turnOff = AutoJianghuTomeRules.Decide(MakeSnap(20, mp: 350, hasTomeBuff: true), cfgOn, new AutoPlayState(), null, plannedTravelDistance: 25, out _, out _);
        Assert.Equal(AutoIntentKind.PressTomeV, turnOff?.Kind);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(10)]
    [InlineData(19)]
    public void PassiveTomes_NeverPressV(int tome)
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat };
        Assert.Null(AutoJianghuTomeRules.Decide(MakeSnap(tome), cfg, new AutoPlayState(), null, 0, out _, out _));
    }
}
