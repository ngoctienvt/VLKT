using Xunit;
namespace VLKT.Core.Tests;

public class SupportDurationTests
{
    private static readonly ContentDatabase Db=ContentDatabase.LoadFromDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content")));

    [Theory]
    [InlineData("cai_bang_12", 0.5, 0.5, 30)]
    [InlineData("cai_bang_12", 0, 3, 60)]
    [InlineData("minh_giao_06", 0.5, 2, 30)]
    [InlineData("minh_giao_04", 0.2, 0.5, 270)]
    [InlineData("cai_bang_ty_05", 0.25, 0.5, 225)]
    [InlineData("nga_my_11", 0.17, 0.5, 175)]
    [InlineData("nga_my_10", 0.25, 0.5, 270)]
    public void ActualCastUsesOnlyItsOwnSupportBonus(string id,double attack,double defense,double expected)
    {
        var skill=Db.Skills[id];
        var effect=skill.Effects.First(x=>x.Buff!=null);
        var original=effect.Buff!.Duration;
        var (world,hero,_)=CombatTestKit.Setup(skill,1);
        hero.ExternalModifiers.Add(new StatModifier("gear",StatKey.AttackBuffDurationPct,attack));
        hero.ExternalModifiers.Add(new StatModifier("gear",StatKey.DefenseBuffDurationPct,defense));
        Assert.True(world.TryCast(hero,skill,null,hero.X,hero.Z,out _,out _));
        for(int i=0;i<200 && !hero.Buffs.ActiveBuffs.Any(x=>x.Def.Id==effect.Buff.Id);i++) world.Tick(0.025);
        var applied=Assert.Single(hero.Buffs.ActiveBuffs,x=>x.Def.Id==effect.Buff.Id);
        Assert.Equal(expected,applied.Def.Duration,6);
        Assert.Equal(original,effect.Buff.Duration);
    }
}
