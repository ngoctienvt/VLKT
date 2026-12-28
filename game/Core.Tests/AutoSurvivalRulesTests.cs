using System.Collections.Generic;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoSurvivalRulesTests
{
    private static AutoBagItem HpPot(string instId, string id, int level, int cs, int amount)
        => new(instId, id, 5, new PotionRule(id, id, level, cs, true, amount, 1));

    private static AutoBagItem MpPot(string instId, string id, int level, int cs, int amount)
        => new(instId, id, 5, new PotionRule(id, id, level, cs, false, amount, 1));

    private static AutoPlaySnapshot MakeSnap(
        double hp, double maxHp,
        double mp = 1000, double maxMp = 1000,
        double hpCd = 0, double hpPending = 0,
        double mpCd = 0, double mpPending = 0,
        int level = 50, int cs = 0,
        IReadOnlyList<AutoBagItem>? bag = null,
        IReadOnlyList<SkillDefinition>? skills = null,
        Dictionary<string, int>? skillLevels = null,
        Dictionary<string, double>? cooldowns = null,
        int jhEquipped = 0, int jhLevel = 0,
        double now = 10.0, double lastManual = -10.0)
    {
        return new AutoPlaySnapshot
        {
            NowSeconds = now,
            LastManualInputSeconds = lastManual,
            Self = new AutoSelfState
            {
                Id = "player_1",
                Level = level,
                ChuyenSinh = cs,
                CurrentHp = hp,
                MaxHp = maxHp,
                CurrentMp = mp,
                MaxMp = maxMp,
                IsAlive = hp > 0,
                CanCast = true,
                SkillLevels = skillLevels ?? new Dictionary<string, int>(),
                SkillCooldowns = cooldowns ?? new Dictionary<string, double>(),
                JianghuEquipped = jhEquipped,
                JianghuEquippedLevel = jhLevel,
            },
            Potions = new AutoPotionChannelState(hpCd, hpPending, mpCd, mpPending),
            BagItems = bag ?? new List<AutoBagItem> { HpPot("i1", "pot_hp_1", 1, 0, 100) },
            BranchSkills = skills ?? new List<SkillDefinition>(),
        };
    }

    [Fact]
    public void OffUsesOnlyPotionsEvenDuringManualInput()
    {
        var config = new AutoPlayConfig();
        var bag = new[] { HpPot("hp", "red", 1, 0, 100), MpPot("mp", "blue", 1, 0, 100) };
        AutoIntent Tick(double hp, double mp, double hpCd = 0, double mpCd = 0) =>
            AutoPlayBrain.Decide(MakeSnap(hp, 1000, mp, 1000, hpCd: hpCd, mpCd: mpCd, bag: bag,
                jhEquipped: 5, jhLevel: 3, lastManual: 10), config, null, new AutoPlayState());

        Assert.Equal(AutoPlayTier.Off, config.Tier);
        Assert.Equal("hp", Tick(649, 399).ItemInstanceId);
        Assert.Equal("mp", Tick(200, 399, hpCd: 10).ItemInstanceId);
        Assert.Equal(AutoIntentKind.None, Tick(650, 400).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(200, 399, 10, 10).Kind);
        Assert.Equal(AutoIntentKind.None, Tick(0, 100).Kind);
        var emergency = MakeSnap(100, 1000, hpCd: 10, jhEquipped: 5, jhLevel: 3);
        Assert.Equal(AutoIntentKind.None, AutoPlayBrain.Decide(emergency, config, null, new AutoPlayState()).Kind);
    }

    [Fact]
    public void DrinksHpPotion_At64Point9Pct_DoesNotDrink_At65Pct()
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Survival, HpPotionThresholdPct = 65.0 };

        var snapBelow = MakeSnap(hp: 649, maxHp: 1000);
        var intentBelow = AutoSurvivalRules.Decide(snapBelow, cfg);
        Assert.NotNull(intentBelow);
        Assert.Equal(AutoIntentKind.UsePotion, intentBelow!.Kind);
        Assert.Equal("i1", intentBelow.ItemInstanceId);

        var snapAt = MakeSnap(hp: 650, maxHp: 1000);
        Assert.Null(AutoSurvivalRules.Decide(snapAt, cfg));

        var snapFull = MakeSnap(hp: 1000, maxHp: 1000);
        Assert.Null(AutoSurvivalRules.Decide(snapFull, cfg));
    }

    [Fact]
    public void DoesNotDrink_WhenOnCooldown_OrPendingAlreadyCoversMissing()
    {
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Survival, HpPotionThresholdPct = 65.0 };

        var snapCd = MakeSnap(hp: 500, maxHp: 1000, hpCd: 3.5);
        Assert.Null(AutoSurvivalRules.Decide(snapCd, cfg));

        var snapPending = MakeSnap(hp: 600, maxHp: 1000, hpCd: 0, hpPending: 400);
        Assert.Null(AutoSurvivalRules.Decide(snapPending, cfg));
    }

    [Fact]
    public void PicksPotionByLevelCs_AndRespectsStrongestVsEconomical()
    {
        var bag = new List<AutoBagItem>
        {
            HpPot("small", "pot_s", level: 1, cs: 0, amount: 30),    // 10 ticks = 300
            HpPot("mid", "pot_m", level: 20, cs: 0, amount: 50),     // 10 ticks = 500
            HpPot("big", "pot_b", level: 40, cs: 0, amount: 200),    // 10 ticks = 2000
            HpPot("locked", "pot_cs", level: 1, cs: 2, amount: 500), // requires CS 2
        };

        // Missing 400 HP, level 50, CS 0 -> locked is ineligible
        var snap = MakeSnap(hp: 600, maxHp: 1000, level: 50, cs: 0, bag: bag);

        var strongest = AutoSurvivalRules.Decide(snap, new AutoPlayConfig
        {
            Tier = AutoPlayTier.Survival,
            PotionMode = PotionPickMode.Strongest
        });
        Assert.Equal("big", strongest?.ItemInstanceId);

        var economical = AutoSurvivalRules.Decide(snap, new AutoPlayConfig
        {
            Tier = AutoPlayTier.Survival,
            PotionMode = PotionPickMode.Economical
        });
        // mid restores 500 >= 400, small restores 300 < 400
        Assert.Equal("mid", economical?.ItemInstanceId);
    }

    [Fact]
    public void EmergencyRescue_RunsOnlyWhenHpPotionOnCooldown_OrMissing()
    {
        var healSkill = new SkillDefinition
        {
            Id = "heal_1",
            Name = "Hồi Xuân",
            ManaCost = 20,
            Cooldown = 10,
            Effects = new List<SkillEffectDef>
            {
                new() { Kind = SkillEffectKind.Heal, TargetTeam = TargetTeam.Self, HealPctMaxHp = 0.25 }
            }
        };
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Survival, EmergencyHpThresholdPct = 30.0 };

        // Potion ready -> drinks potion first, does NOT cast emergency skill
        var snapReady = MakeSnap(
            hp: 250, maxHp: 1000, hpCd: 0,
            skills: new[] { healSkill },
            skillLevels: new Dictionary<string, int> { ["heal_1"] = 1 });
        var i1 = AutoSurvivalRules.Decide(snapReady, cfg);
        Assert.Equal(AutoIntentKind.UsePotion, i1?.Kind);

        // Potion on CD -> casts emergency self heal
        var snapCd = MakeSnap(
            hp: 250, maxHp: 1000, hpCd: 8.0,
            skills: new[] { healSkill },
            skillLevels: new Dictionary<string, int> { ["heal_1"] = 1 });
        var i2 = AutoSurvivalRules.Decide(snapCd, cfg);
        Assert.Equal(AutoIntentKind.CastSkill, i2?.Kind);
        Assert.Equal("heal_1", i2?.SkillId);

        // Potion on CD, no heal skill -> uses Jianghu Tome 5 (Khí Liệu Thuật)
        var snapTome = MakeSnap(
            hp: 250, maxHp: 1000, hpCd: 8.0,
            jhEquipped: 5, jhLevel: 3);
        var i3 = AutoSurvivalRules.Decide(snapTome, cfg);
        Assert.Equal(AutoIntentKind.PressTomeV, i3?.Kind);
    }

    [Fact]
    public void DrinksMpPotion_WhenBelowThreshold()
    {
        var bag = new List<AutoBagItem> { MpPot("m1", "pot_mp_1", 1, 0, 80) };
        var snap = MakeSnap(hp: 1000, maxHp: 1000, mp: 390, maxMp: 1000, bag: bag);
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Survival, MpPotionThresholdPct = 40.0 };
        var intent = AutoSurvivalRules.Decide(snap, cfg);
        Assert.Equal(AutoIntentKind.UsePotion, intent?.Kind);
        Assert.Equal("m1", intent?.ItemInstanceId);
    }

    [Fact]
    public void OldSaveWithoutAutoPlay_DeserializesWithDefaultOff()
    {
        string oldJson = """
        {
          "SaveVersion": 2,
          "PlayerId": "hero1",
          "CharacterName": "Hero",
          "SectId": "thieu_lam",
          "Branch": "tuc_gia",
          "ZoneId": "bien_kinh",
          "Level": 10,
          "Potentials": {},
          "SkillLevels": {},
          "Inventory": { "Bag": [], "Equipped": {} },
          "Progression": {},
          "Quests": []
        }
        """;
        var save = SaveSystem.DeserializeAndMigrate(oldJson);
        Assert.NotNull(save.AutoPlay);
        Assert.Equal(AutoPlayTier.Off, save.AutoPlay.Tier);
        Assert.Equal(65.0, save.AutoPlay.HpPotionThresholdPct);
        Assert.Equal(40.0, save.AutoPlay.MpPotionThresholdPct);
    }
}
