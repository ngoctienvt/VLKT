using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class SkillPointResetTests
{
    private static readonly Lazy<ContentDatabase> Db = new(() => ContentDatabase.LoadFromDirectory(TestPaths.ContentDir));
    private static SkillDefinition Skill(int slot) => Db.Value.Skills[$"cai_bang_ty_{slot:00}"];
    private const string Free = "cai_bang_ty_01";

    private static CombatEntity Hero(int level, int cs, int points) => new()
    {
        Id = "h", IsPlayer = true, SectId = "cai_bang", Branch = "tinh_y", Level = level, ChuyenSinh = cs, SkillPoints = points,
        SkillLevels = new() { [Free] = 1 },
    };

    [Fact]
    public void Reset_ReturnsTheRealCostOfEverySlot()
    {
        var hero = Hero(100, 4, SkillPointRules.Budget(100, 4));
        void Learn(int slot, int times) { for (int i = 0; i < times; i++) Assert.True(hero.TryLearnSkill(Skill(slot), out string why, tranPhaiBook: 2), why); }
        Learn(1, 9); Learn(2, 10); Learn(3, 3); Learn(7, 3); Learn(11, 4); Learn(13, 2);
        // 9×1 + 10×2 + 3×2 + 3×2 + 4×5 + 2×8 (ô 1 có sẵn cấp 1)
        Assert.Equal(344 - 77, hero.SkillPoints);
        hero.SkillLevels["cai_bang_ty_14"] = 6;
        Assert.Equal(77, SkillPointRules.Reset(hero, Db.Value.Skills, Free));
        Assert.Equal(344, hero.SkillPoints);
        Assert.Equal(new Dictionary<string, int> { [Free] = 1, ["cai_bang_ty_14"] = 6 }, hero.SkillLevels);
        Assert.Equal(0, SkillPointRules.Reset(hero, Db.Value.Skills, Free));
        Assert.Equal(344, hero.SkillPoints);
    }

    [Fact]
    public void RestoreMissing_TopsUpOnlyToWhatLevelsGave()
    {
        var hero = Hero(50, 1, 20);
        hero.SkillLevels["cai_bang_ty_02"] = 5;                           // 10 điểm
        Assert.Equal(114 - 30, SkillPointRules.RestoreMissing(hero, Db.Value.Skills, Free));
        Assert.Equal(104, hero.SkillPoints);
        Assert.Equal(0, SkillPointRules.RestoreMissing(hero, Db.Value.Skills, Free));
        Assert.Equal(0, SkillPointRules.RestoreMissing(Hero(1, 0, 5), Db.Value.Skills, Free));
    }

    [Fact]
    public void TranPhaiSkill_NeverPassesTheBookLevel()
    {
        var hero = Hero(100, 4, 100);
        Assert.False(hero.TryLearnSkill(Skill(13), out string why));
        Assert.Contains("Bảo Điển cấp 1", why);
        Assert.True(hero.TryLearnSkill(Skill(13), out why, 1), why);
        Assert.False(hero.TryLearnSkill(Skill(13), out why, 1));
        Assert.Contains("Bảo Điển cấp 2", why);
        Assert.Equal((92, 1), (hero.SkillPoints, hero.SkillLevels["cai_bang_ty_13"]));   // 8 điểm một cấp
        hero.SkillLevels["cai_bang_ty_13"] = 5;                                          // học từ trước khi có điều kiện sách: giữ nguyên
        Assert.False(hero.CanLearnSkill(Skill(13), out _, 5));
        Assert.True(hero.CanLearnSkill(Skill(13), out why, 6), why);
    }

    [Fact]
    public void RebornHero_RelearnsOldSkillsWithoutTheLevelGate()
    {
        var hero = Hero(40, 1, 100);
        hero.SkillLevels["cai_bang_ty_08"] = 3;
        Assert.True(hero.CanLearnSkill(Skill(10), out string why), why);  // cần cấp 80 khi chưa chuyển sinh
        hero.ChuyenSinh = 0;
        Assert.False(hero.CanLearnSkill(Skill(10), out _));
        hero.ChuyenSinh = 1;
        hero.SkillLevels["cai_bang_ty_07"] = 3;
        hero.SkillLevels["cai_bang_ty_11"] = 1;
        Assert.False(hero.CanLearnSkill(Skill(11), out _));               // đúng chuyển sinh của chiêu: vẫn cần cấp 44
    }
}
