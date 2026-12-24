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
    public void EggGiftStatusTellsWhatIsMissing()
    {
        var env = Env();
        env.Prog.DanhVong = 6210;
        Assert.Contains($"còn thiếu {3790:N0}", NpcServiceExchange.CompanionEggStatus(env.Prog));
        env.Prog.DanhVong = 10000;
        Assert.Equal("Đủ danh vọng, bấm để nhận trứng.", NpcServiceExchange.CompanionEggStatus(env.Prog));
        NpcServiceExchange.ClaimCompanionEgg(env);
        Assert.Equal("Nhân vật này đã nhận trứng.", NpcServiceExchange.CompanionEggStatus(env.Prog));
    }

    [Fact]
    public void GiftedEggHatchesDeploysAndAdvances()
    {
        var env = Env();
        env.Prog.DanhVong = 10000;
        Assert.True(NpcServiceExchange.ClaimCompanionEgg(env).Ok);
        var egg = Db.Items[env.ResolveItem(194)!];
        Assert.True(egg.IsConsumable);
        Assert.NotEqual("", egg.IconPath);
        Assert.True(MapItemUse.Use(env, 194, egg.Name).used);
        Assert.Equal(0, env.CountItem(194));
        var essence = Assert.Single(env.Prog.CompanionEssences);
        Assert.InRange(essence.Aptitude, 10, 30);
        var t = env.Prog.CompanionTraining;
        Assert.Equal("Chưa có Đồng Hành xuất chiến.", t.AdvanceStatus());
        t.Deploy(env.Prog.CompanionEssences, 0);
        Assert.Contains($"{44000:N0} bạc, {15000:N0} chân khí, 1 Tiên Linh Quả, linh lực 0/{1000:N0}", t.AdvanceStatus());
        env.GiveBac(44000); env.Prog.ChanKhi = 15000; t.Spirit = 1000; env.GiveItem(135);
        t.Advance(env);
        Assert.Equal((2, 0, 0L), (t.Level, t.Spirit, env.Prog.ChanKhi));
        Assert.Equal(0, env.CountItem(135));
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
