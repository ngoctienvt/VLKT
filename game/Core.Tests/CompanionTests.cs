using Xunit;

namespace VLKT.Core.Tests;

public class CompanionTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../Content")));

    private static RepeatableQuestEnv Env() => new()
    {
        Prog = new ProgressionState(), Inv = new Inventory(), Hero = new CombatEntity { Id = "h", IsPlayer = true, Level = 50 }, Rng = new Random(1),
        ResolveItem = id => Db.Sandbox!.Links.FirstOrDefault(l => l.ItemId == id)?.RuntimeId,
    };

    [Fact]
    public void ForgettingReturnsTheBookAndUnlocksRecall()
    {
        var env = Env();
        var t = env.Prog.CompanionTraining;
        t.Deploy([new CompanionEssence(20, 95)], 0);
        t.Level = 5;
        Assert.Equal(2, t.SkillSlots);
        Assert.True(t.Use(105).used);
        Assert.True(t.Use(112).used);
        Assert.Equal(400 * 5 + 300 * 2, t.Power);
        var bag = new List<CompanionEssence>();
        t.Recall(bag);
        Assert.NotNull(t.Active);
        t.Forget(env, 1);
        Assert.Equal(1, env.CountItem(112));
        t.Forget(env, 0);
        Assert.Equal(1, env.CountItem(105));
        Assert.Equal(2, env.Inv.Bag.Sum(i => i.Quantity));
        t.Recall(bag);
        Assert.Null(t.Active);
        Assert.Equal(new CompanionEssence(20, 95), Assert.Single(bag));
        Assert.Equal((5, 0), (t.Level, t.Power));
    }

    [Fact]
    public void RecallAndRedeployRestoresTheSpeciesAttribute()
    {
        var t = new CompanionTraining();
        var bag = new List<CompanionEssence> { new(20, 60) };
        t.Deploy(bag, 0);
        Assert.Equal(1, t.Attribute);
        Assert.True(t.Use(249).used);
        Assert.Equal(4, t.Attribute);
        t.Recall(bag);
        t.Deploy(bag, 0);
        Assert.Equal(1, t.Attribute);
    }

    [Fact]
    public void DissolvingRemovesOnlyTheChosenEssence()
    {
        var bag = new List<CompanionEssence> { new(1, 10), new(2, 20) };
        CompanionTraining.Dissolve(bag, 5);
        Assert.Equal(2, bag.Count);
        CompanionTraining.Dissolve(bag, 0);
        Assert.Equal(2, Assert.Single(bag).Type);
    }

    [Fact]
    public void LevelTwoCompanionCutsGatheringOnlyWhileDeployed()
    {
        var p = new ProgressionState();
        var bag = new List<CompanionEssence> { new(1, 10) };
        p.CompanionTraining.Deploy(bag, 0);
        Assert.Equal(3.5, GatherNodes.Seconds(p));
        p.CompanionTraining.Level = 2;
        Assert.Equal(2.8, GatherNodes.Seconds(p), 6);
        p.CompanionTraining.Recall(bag);
        Assert.Equal(3.5, GatherNodes.Seconds(p));
    }

    [Fact]
    public void EggGiftNeedsTenThousandFameAndIsGivenOnce()
    {
        var env = Env();
        env.Prog.DanhVong = 9999;
        Assert.False(NpcServiceExchange.ClaimCompanionEgg(env).Ok);
        env.Prog.DanhVong = 10000;
        Assert.True(NpcServiceExchange.ClaimCompanionEgg(env).Ok);
        Assert.Equal(1, env.CountItem(194));
        Assert.Equal(10000, env.Prog.DanhVong);
        Assert.False(NpcServiceExchange.ClaimCompanionEgg(env).Ok);
        Assert.Equal(1, env.CountItem(194));
    }

    [Fact]
    public void SpeciesTableMatchesTheOriginalAttributeList()
    {
        Assert.Equal([4, 1, 3, 3, 1, 4, 2, 3, 2, 4, 1, 3, 1, 2, 4, 1, 3, 4, 2, 1, 4, 2, 3], CompanionSpecies.All.Select(s => s.Attribute));
        Assert.Equal(20, CompanionSpecies.FromLook("look_20")!.Type);
        Assert.Null(CompanionSpecies.FromLook("look_24"));
        Assert.Equal(14, CompanionSpecies.Skills.Count);
    }
}
