using System;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

public class GameDifficultyTests
{
    [Theory]
    [InlineData("tan_thu", 1.3, 0.65, 1.0)]
    [InlineData("hiep_khach", 1.0, 1.0, 1.0)]
    [InlineData("anh_hung", 0.5, 1.35, 1.2)]
    [InlineData("tong_su", 0.3, 1.5, 1.3)]
    [InlineData("khong_co", 1.0, 1.0, 1.0)]
    public void ModesUseTheOriginalNumbers(string id, double dealt, double taken, double expForThree)
    {
        var d = GameDifficulty.Find(id);
        Assert.Equal((dealt, taken), (d.DealtMult, d.TakenMult));
        Assert.Equal(expForThree, d.ExpMult(3), 9);
        Assert.Equal(1.0, d.ExpMult(1), 9);
    }

    private static double HeroHit(GameDifficulty d)
    {
        var skill = Skill("hit", Dmg(SkillShape.Single));
        var (w, hero, dummies) = Setup(skill);
        w.Sink.Difficulty = d;
        double before = dummies[0].CurrentHp;
        Assert.True(w.TryCast(hero, skill, dummies[0], dummies[0].X, dummies[0].Z, out _, out _));
        Run(w, hero, dummies, 1);
        return before - dummies[0].CurrentHp;
    }

    [Fact]
    public void HeroSkillDamageIsScaledByTheDealtFactor()
    {
        double normal = HeroHit(GameDifficulty.HiepKhach);
        Assert.True(normal > 0);
        Assert.Equal(normal * 1.3, HeroHit(GameDifficulty.TanThu), 3);
        Assert.Equal(normal * 0.3, HeroHit(GameDifficulty.TongSu), 3);
    }

    private static double MobHit(GameDifficulty d)
    {
        var (w, hero, _) = Setup(Skill("noop", Dmg(SkillShape.Single)));
        w.Sink.Difficulty = d;
        var mob = new CombatEntity
        {
            Id = "mob", Team = 1, X = 1, CurrentHp = 1000,
            BaseStats = new CombatStats { MaxHp = 1000, NgoaiCong = 500, TocChay = 3, TocDanh = 100, BaseAttackCooldown = 1 }
        };
        var ai = new MobAiController { AggroRange = 10, AttackRange = 3 };
        double first = 0;
        for (int i = 0; i < 200 && first == 0; i++)
            ai.Update(mob, new[] { hero }, 0.05, new Random(3), onHit: (_, r) => first = r.FinalDamage);
        Assert.Equal(first, 100000 - hero.CurrentHp, 1e-6);
        return first;
    }

    [Fact]
    public void MobBasicAttackIsScaledByTheTakenFactor()
    {
        double normal = MobHit(GameDifficulty.HiepKhach);
        Assert.True(normal > 0);
        Assert.Equal(normal * 0.65, MobHit(GameDifficulty.TanThu), 1e-6);
        Assert.Equal(normal * 1.5, MobHit(GameDifficulty.TongSu), 1e-6);
    }

    [Fact]
    public void DotsScaleByWhoIsHit()
    {
        var (w, hero, dummies) = Setup(Skill("noop", Dmg(SkillShape.Single)));
        w.Sink.Difficulty = GameDifficulty.AnhHung;
        double foeHp = dummies[0].CurrentHp, heroHp = hero.CurrentHp;
        w.Sink.ApplyDotTick(hero.Id, dummies[0], 1000, "dot");
        w.Sink.ApplyDotTick(dummies[1].Id, hero, 1000, "dot");
        Assert.Equal(300, foeHp - dummies[0].CurrentHp, 6);
        Assert.Equal(1012.5, heroHp - hero.CurrentHp, 6);
    }

    [Fact]
    public void OnlyHeroesAreScaled()
    {
        var hero = Caster();
        var foe = Dummy("foe", 0, 0);
        var pet = new CombatEntity { Id = "pet", IsSummon = true, OwnerId = hero.Id };
        var d = GameDifficulty.TongSu;
        Assert.Equal(0.18, d.DamageMult(hero, foe), 9);
        Assert.Equal(1.125, d.DamageMult(foe, hero), 9);
        Assert.Equal(1.0, d.DamageMult(pet, foe));
        Assert.Equal(1.0, d.DamageMult(foe, pet));
        Assert.Equal(0.3, d.ReflectMult(hero));
        Assert.Equal(1.0, d.ReflectMult(foe));
    }

    [Theory]
    [InlineData(4, 0, 0.6)]
    [InlineData(4, 4, 0.6)]
    [InlineData(4, 5, 0.3)]
    [InlineData(4, 6, 0.006)]
    [InlineData(0, 8, 0.006)]
    public void HeroDamageDropsWhenTheMobHasMoreRebirths(int heroCs, int mobCs, double expected)
    {
        var hero = Caster();
        var mob = Dummy("mob", 0, 0);
        hero.ChuyenSinh = heroCs;
        mob.ChuyenSinh = mobCs;
        Assert.Equal(expected, GameDifficulty.HiepKhach.DamageMult(hero, mob), 9);
        Assert.Equal(0.75, GameDifficulty.HiepKhach.DamageMult(mob, hero), 9);
    }

    [Fact]
    public void QuestExperienceUsesTheTeammateBonus()
    {
        var env = new RepeatableQuestEnv
        {
            Prog = new ProgressionState(), Inv = new Inventory(), Hero = new CombatEntity { Level = 40 }, ResolveItem = _ => null,
            ExpMult = GameDifficulty.AnhHung.ExpMult(3)
        };
        Assert.Equal(1200, env.GiveExp(1000));
        Assert.Single(env.Lines);
    }
}
