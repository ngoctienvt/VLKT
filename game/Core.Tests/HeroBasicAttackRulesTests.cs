using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Kỹ năng chính bật tự động khi đánh thường (Cold Arrows của map gốc) và tầm vũ khí anh hùng.</summary>
public class HeroBasicAttackRulesTests
{
    private static readonly ContentDatabase Content = ContentDatabase.LoadFromDirectory(@"E:\VoLamKyTruyen\game\Content");

    private static CombatEntity HeroWith(SkillDefinition skill, int level = 1) => new()
    {
        Id = "p", IsPlayer = true, SectId = skill.SectId, Branch = skill.Branch, CurrentMp = 10000,
        SkillLevels = { [skill.Id] = level }
    };

    [Fact]
    public void Every_Auto_Attack_Skill_Exists_Is_Active_And_Belongs_To_A_Branch()
    {
        foreach (var id in HeroBasicAttackRules.AutoAttackSkillIds)
        {
            Assert.True(Content.Skills.TryGetValue(id, out var sk), id);
            Assert.False(sk!.IsPassive, id);
            var sect = Content.Sects[sk.SectId];
            Assert.Contains(sect.Branches, b => b.Id == sk.Branch && b.SkillIds.Contains(id));
        }
        Assert.Equal(15, HeroBasicAttackRules.AutoAttackSkillIds.Count);
    }

    [Fact]
    public void Right_Click_Toggles_On_Then_Off()
    {
        var sk = Content.Skills["thieu_lam_tt_02"];
        var hero = HeroWith(sk);
        var (on, _) = HeroBasicAttackRules.Toggle("", sk, hero);
        Assert.Equal(sk.Id, on);
        var (off, _) = HeroBasicAttackRules.Toggle(on, sk, hero);
        Assert.Equal("", off);
    }

    [Fact]
    public void Enabling_Another_Skill_Replaces_The_Current_One()
    {
        var a = Content.Skills["thieu_lam_03"];
        var b = Content.Skills["thieu_lam_08"]; // Thiếu Lâm Tục Gia có hai kỹ năng tự động
        var hero = HeroWith(a);
        hero.SkillLevels[b.Id] = 1;
        var (active, _) = HeroBasicAttackRules.Toggle(a.Id, b, hero);
        Assert.Equal(b.Id, active);
    }

    [Fact]
    public void Cannot_Enable_Unlearned_Foreign_Or_Non_Auto_Skill()
    {
        var sk = Content.Skills["vo_dang_02"];
        var unlearned = HeroWith(sk, level: 0);
        Assert.Equal("", HeroBasicAttackRules.Toggle("", sk, unlearned).activeSkillId);

        var foreign = HeroWith(Content.Skills["nga_my_02"]);
        Assert.Equal("", HeroBasicAttackRules.Toggle("", sk, foreign).activeSkillId);

        var notAuto = Content.Skills.Values.First(s => s.SectId == "vo_dang" && !s.IsPassive && !HeroBasicAttackRules.IsAutoAttackSkill(s.Id));
        var hero = HeroWith(notAuto);
        Assert.Equal("", HeroBasicAttackRules.Toggle("", notAuto, hero).activeSkillId);
    }

    [Fact]
    public void Auto_Skill_Needs_Mana_And_Not_Silenced()
    {
        var sk = Content.Skills["duong_mon_04"];
        var hero = HeroWith(sk, 3);
        Assert.True(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
        // Cold Arrows gốc tốn 10 nội lực mỗi phát, không theo chi phí bấm phím thủ công.
        hero.CurrentMp = HeroBasicAttackRules.AutoCastManaPerShot;
        Assert.True(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
        HeroBasicAttackRules.PayAutoCast(hero);
        Assert.Equal(0, hero.CurrentMp);
        Assert.False(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
        hero.CurrentMp = 10000;
        hero.Buffs.Apply(new BuffDefinition { Id = "seal", Name = "Phong ấn", IsDebuff = true, Duration = 3, Control = ControlStatus.Seal }, "m");
        Assert.False(HeroBasicAttackRules.CanFireAutoSkill(hero, sk));
    }

    [Theory]
    [InlineData("thieu_lam", "vo_tong", 100)]
    [InlineData("nga_my", "phat_gia", 500)]
    [InlineData("ngu_doc", "co_su", 300)]
    [InlineData("con_lon", "kiem_ton", 150)] // nhánh không có unit riêng: cận chiến mặc định
    public void Weapon_Range_Comes_From_Hero_Unit(string sect, string branch, double wc3)
        => Assert.Equal(wc3 / 64.0, HeroBasicAttackRules.WeaponRangeMeters(sect, branch), 9);
}
