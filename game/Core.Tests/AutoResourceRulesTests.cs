using System.Collections.Generic;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoResourceRulesTests
{
    private static SkillDefinition Builder(string id, int gain = 1) => new()
    {
        Id = id, Name = id, Cooldown = 3, ManaCost = 10, Range = 6, NoKhiGain = gain,
        Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit },
        Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Damage } }
    };

    private static SkillDefinition Spender(string id, int cost, int gain = 0) => new()
    {
        Id = id, Name = id, Cooldown = 4, ManaCost = 15, Range = 6, NoKhiCost = cost, NoKhiGain = gain,
        Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit },
        Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Damage, StatScale = 3.0 } }
    };

    private static AutoEntityInfo Mob(string id, bool boss = false, bool elite = false, IReadOnlyList<AutoBuffSnapshot>? buffs = null)
        => new(id, id, 50, 0, 1000, 1000, boss, elite, true, 2, 0, Buffs: buffs);

    [Fact]
    public void ThanhChien_HoldsNoKhiForCanKhon_WhenFightingBoss_BlocksBaoSatKinh_AllowsDuongViemBaoRefund()
    {
        var tich = Builder("thien_kiep_phan", gain: 1);
        var duongViemBao = Spender("duong_viem_bao", cost: 3, gain: 3); // hoàn 3 ô -> net cost 0
        var baoSatKinh = Spender("bao_sat_kinh", cost: 3, gain: 0);     // net cost 3
        var canKhon = Spender("can_khon_dai_na_di", cost: 10, gain: 0);

        Assert.Equal(0, AutoResourceRules.NetNoKhiCost(duongViemBao));
        Assert.Equal(3, AutoResourceRules.NetNoKhiCost(baoSatKinh));

        var preset = new AutoBranchPreset
        {
            HoldResource = new AutoHoldResourceDef { Skill = "can_khon_dai_na_di", When = "boss" },
            Priority = new List<string> { "bao_sat_kinh", "duong_viem_bao", "thien_kiep_phan" }
        };
        var cfg = new AutoPlayConfig { Tier = AutoPlayTier.Combat, HoldNoKhiForBoss = true };
        var boss = Mob("boss1", boss: true);

        // Nộ = 8, Dương Viêm Bạo đang hồi -> chặn Bạo Sát Kình, dùng Thiên Kiếp Phần để tích lên 10
        var snap8 = new AutoPlaySnapshot
        {
            NowSeconds = 10,
            CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                NoKhi = 8, MaxNoKhi = 10, IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int>
                {
                    ["thien_kiep_phan"] = 10, ["duong_viem_bao"] = 10, ["bao_sat_kinh"] = 10, ["can_khon_dai_na_di"] = 10
                },
                SkillCooldowns = new Dictionary<string, double> { ["duong_viem_bao"] = 5.0 },
            },
            BranchSkills = new[] { tich, duongViemBao, baoSatKinh, canKhon },
            SelectedTarget = boss,
            NearbyEnemies = new[] { boss },
        };

        var intent8 = AutoPlayBrain.Decide(snap8, cfg, preset, new AutoPlayState());
        Assert.Equal(AutoIntentKind.CastSkill, intent8.Kind);
        Assert.Equal("thien_kiep_phan", intent8.SkillId);
        Assert.NotEqual("bao_sat_kinh", intent8.SkillId);

        // Nộ = 8, Dương Viêm Bạo sẵn sàng -> được phép dùng vì hoàn đủ 3 ô (net = 0)!
        var snap8Refund = new AutoPlaySnapshot
        {
            NowSeconds = 10,
            CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                NoKhi = 8, MaxNoKhi = 10, IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int>
                {
                    ["thien_kiep_phan"] = 10, ["duong_viem_bao"] = 10, ["bao_sat_kinh"] = 10, ["can_khon_dai_na_di"] = 10
                },
            },
            BranchSkills = new[] { tich, duongViemBao, baoSatKinh, canKhon },
            SelectedTarget = boss,
            NearbyEnemies = new[] { boss },
        };
        var intentRefund = AutoPlayBrain.Decide(snap8Refund, cfg, preset, new AutoPlayState());
        Assert.Equal("duong_viem_bao", intentRefund.SkillId);

        // Nộ = 10 -> xả Càn Khôn Đại Na Di!
        var snap10 = new AutoPlaySnapshot
        {
            NowSeconds = 10,
            CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                NoKhi = 10, MaxNoKhi = 10, IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int>
                {
                    ["thien_kiep_phan"] = 10, ["duong_viem_bao"] = 10, ["bao_sat_kinh"] = 10, ["can_khon_dai_na_di"] = 10
                },
            },
            BranchSkills = new[] { tich, duongViemBao, baoSatKinh, canKhon },
            SelectedTarget = boss,
            NearbyEnemies = new[] { boss },
        };
        var intent10 = AutoPlayBrain.Decide(snap10, cfg, preset, new AutoPlayState());
        Assert.Equal("can_khon_dai_na_di", intent10.SkillId);
    }

    [Fact]
    public void NguDocCoSu_SpreadsDocCoToUninfectedMob()
    {
        var docCo = new SkillDefinition
        {
            Id = "doc_co", Name = "Độc Cổ", Cooldown = 2, ManaCost = 10, Range = 8,
            Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit },
            Effects = new List<SkillEffectDef>
            {
                new()
                {
                    Kind = SkillEffectKind.ApplyBuff,
                    TargetTeam = TargetTeam.Enemy,
                    Buff = new BuffDefinition { Id = "debuff_doc_co", Duration = 15, IsDebuff = true }
                },
                new() { Kind = SkillEffectKind.Damage, TargetTeam = TargetTeam.Enemy }
            }
        };

        var m1 = Mob("m1", buffs: new[] { new AutoBuffSnapshot("debuff_doc_co", 10, true) });
        var m2 = Mob("m2");
        var m3 = Mob("m3");
        var preset = new AutoBranchPreset { Spread = new List<string> { "doc_co" }, Priority = new List<string> { "doc_co" } };
        var snap = new AutoPlaySnapshot
        {
            NowSeconds = 10,
            CombatTimeSeconds = 10,
            Self = new AutoSelfState
            {
                Id = "p1", CurrentHp = 1000, MaxHp = 1000, CurrentMp = 1000, MaxMp = 1000,
                IsAlive = true, CanCast = true,
                SkillLevels = new Dictionary<string, int> { ["doc_co"] = 10 }
            },
            BranchSkills = new[] { docCo },
            SelectedTarget = m1,
            NearbyEnemies = new[] { m1, m2, m3 },
        };

        var intent = AutoPlayBrain.Decide(snap, new AutoPlayConfig { Tier = AutoPlayTier.Combat }, preset, new AutoPlayState());
        Assert.Equal(AutoIntentKind.CastSkill, intent.Kind);
        Assert.Equal("doc_co", intent.SkillId);
        Assert.Equal("m2", intent.TargetId);
    }
}
