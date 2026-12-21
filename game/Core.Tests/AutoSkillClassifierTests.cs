using System;
using System.Collections.Generic;
using System.IO;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

public class AutoSkillClassifierTests
{
    private static ContentDatabase LoadRealContent()
    {
        string dir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Content"));
        return ContentDatabase.LoadFromDirectory(dir);
    }

    [Fact]
    public void RealSkills_ClassifyIntoExpectedRoles()
    {
        var db = LoadRealContent();

        // Kim Chung Tráo -> Toggle
        var kct = db.Skills["thieu_lam_04"];
        Assert.Equal(AutoSkillRole.Toggle, AutoSkillClassifier.Classify(kct, 10));

        // Khất Thiên Thảo Địa: ở cấp 10 (180s >= 60s) -> FreeBuff
        var kttd = db.Skills["cai_bang_08"];
        Assert.Equal(AutoSkillRole.FreeBuff, AutoSkillClassifier.Classify(kttd, 10));

        // Dịch Cân Kinh -> ReserveBurst (CD 180s, dur 15s, kèm AoE)
        var dck = db.Skills["thieu_lam_13"];
        Assert.Equal(AutoSkillRole.ReserveBurst, AutoSkillClassifier.Classify(dck, 10));

        // Thâu Thiên Hoán Nhật -> ReserveDefense (CD 240s, dur 20s, phòng thủ)
        var tthn = db.Skills["cai_bang_12"];
        Assert.Equal(AutoSkillRole.ReserveDefense, AutoSkillClassifier.Classify(tthn, 10));
    }

    [Fact]
    public void ScalingBuffDuration_ChangesRoleBetweenLowAndHighLevel()
    {
        var sk = new SkillDefinition
        {
            Id = "test_scaling_buff",
            Name = "Buff theo cấp",
            Cooldown = 60,
            Effects = new List<SkillEffectDef>
            {
                new()
                {
                    Kind = SkillEffectKind.ApplyBuff,
                    TargetTeam = TargetTeam.Self,
                    BuffDurationBase = 20,
                    BuffDurationPerLevel = 5, // lv 1 = 25s (< 60), lv 10 = 70s (>= 60)
                    Buff = new BuffDefinition
                    {
                        Id = "b_scale",
                        Duration = 20,
                        Modifiers = new List<StatModifier> { new("b", StatKey.NgoaiPhong, 50) }
                    }
                }
            }
        };

        Assert.Equal(AutoSkillRole.ReserveDefense, AutoSkillClassifier.Classify(sk, level: 1));
        Assert.Equal(AutoSkillRole.FreeBuff, AutoSkillClassifier.Classify(sk, level: 10));
    }

    [Fact]
    public void PassiveDashSummonAutoAttack_ClassifyCorrectly()
    {
        Assert.Equal(AutoSkillRole.Ignore, AutoSkillClassifier.Classify(new SkillDefinition { Id = "p1", IsPassive = true }, 1));
        Assert.Equal(AutoSkillRole.AutoAttack, AutoSkillClassifier.Classify(new SkillDefinition { Id = "thieu_lam_tt_02" }, 1));
        Assert.Equal(AutoSkillRole.Mobility, AutoSkillClassifier.Classify(new SkillDefinition
        {
            Id = "dash1",
            Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Dash } }
        }, 1));
        Assert.Equal(AutoSkillRole.Summon, AutoSkillClassifier.Classify(new SkillDefinition
        {
            Id = "sum1",
            Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.SummonPet } }
        }, 1));
    }

    [Fact]
    public void PresetOverride_TakesPrecedence()
    {
        var sk = new SkillDefinition
        {
            Id = "sk_x",
            Cooldown = 10,
            Effects = new List<SkillEffectDef> { new() { Kind = SkillEffectKind.Damage } }
        };
        var preset = new AutoBranchPreset { Roles = new Dictionary<string, string> { ["sk_x"] = "burst" } };
        Assert.Equal(AutoSkillRole.ReserveBurst, AutoSkillClassifier.Classify(sk, 1, preset));
    }
}
