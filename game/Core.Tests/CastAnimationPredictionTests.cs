using Xunit;
namespace VLKT.Core.Tests;

public class CastAnimationPredictionTests
{
    private static (SkillDefinition, CombatEntity) Setup()
    {
        var sk = new SkillDefinition { Id = "s1", ManaCost = 40 };
        var hero = new CombatEntity { IsPlayer = true, CurrentHp = 100, CurrentMp = 100, BaseStats = new CombatStats { MaxHp = 100 } };
        hero.SkillLevels["s1"] = 1;
        return (sk, hero);
    }

    [Fact]
    public void PlainSkillPredictsSpell()
    {
        var (sk, hero) = Setup();
        Assert.Equal("Spell", CastAnimationPrediction.PredictAnimState(sk, hero, false));
    }

    [Fact]
    public void SkillWithOwnClipPredictsClipState()
    {
        var (sk, hero) = Setup();
        sk.Cast = new SkillCastSpec { Anim = "Spell Slam", AnimSpeed = 1.5 };
        Assert.Equal("Clip:Spell Slam*1.5", CastAnimationPrediction.PredictAnimState(sk, hero, false));
    }

    [Fact]
    public void NoPredictionWhenHostWouldReject()
    {
        var (sk, hero) = Setup();
        hero.SkillCooldowns["s1"] = 0.3;
        Assert.Null(CastAnimationPrediction.PredictAnimState(sk, hero, false));
        hero.SkillCooldowns.Clear();
        hero.CurrentMp = 39;
        Assert.Null(CastAnimationPrediction.PredictAnimState(sk, hero, false));
        hero.CurrentMp = 100;
        sk.Cast = new SkillCastSpec { Targeting = SkillTargeting.Unit };
        Assert.Null(CastAnimationPrediction.PredictAnimState(sk, hero, false));
        hero.SkillLevels["s1"] = 0;
        Assert.Null(CastAnimationPrediction.PredictAnimState(sk, hero, true));
    }

    [Fact]
    public void SameActionIgnoresClipSpeed()
    {
        Assert.True(CastAnimationPrediction.SameAction("Clip:Spell Slam*1.5", "Clip:Spell Slam*1.62"));
        Assert.False(CastAnimationPrediction.SameAction("Spell", "Attack"));
    }
}
