using Xunit;
namespace VLKT.Core.Tests;

public class ResourceChestTests
{
    [Fact]
    public void WaveUsesFourDifferentAreasAndThreeChestsEach()
    {
        var rng=new Random(91);
        var areas=new HashSet<string>();
        for(int i=0;i<50;i++)
        {
            var wave=ResourceChests.Wave(rng).GroupBy(x=>x.Region).ToArray();
            Assert.Equal(4,wave.Length);
            foreach(var region in wave)
            {
                areas.Add(region.Key);
                Assert.Equal(3,region.Count());
                Assert.InRange(region.Max(x=>x.X)-region.Min(x=>x.X),0,12);
                Assert.InRange(region.Max(x=>x.Z)-region.Min(x=>x.Z),0,11);
            }
        }
        Assert.Equal(9,areas.Count);
    }

    [Fact]
    public void ChestStockCanActuallyBeExchangedForHerbs()
    {
        var db=ContentDatabase.LoadFromDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content")));
        var p=new ProgressionState();
        var rng=new Random(52);
        for(int i=0;i<100;i++) Assert.True(ResourceChests.TryReward(p,rng,out _));
        Assert.Equal(100,p.MilitarySupplies.Values.Sum());
        Assert.Equal(100,p.HoatBat);
        Assert.InRange(p.CongTrang,32000,60000);
        Assert.InRange(p.CraftResources.Values.Sum(),100,200);
        Assert.Equal(5,p.GatherLevels.Count);
        int herbs=p.MilitarySupplies[3], before=p.CraftResources.GetValueOrDefault("KjFc:1");
        var inv=new Inventory { Silver=500 };
        Assert.True(NpcShopLogic.TryPurchaseOrCraft(db.NpcCatalog.GetShopSlot(684)!,new CombatEntity(),inv,p,db,1,out _));
        Assert.Equal(herbs-1,p.MilitarySupplies[3]);
        Assert.Equal(before+1,p.CraftResources["KjFc:1"]);
    }

    [Fact]
    public void FullStockRejectsWholeRewardAndOnlyFirstFourSkillsReduceDuration()
    {
        var p=new ProgressionState();
        Assert.Equal(6,ResourceChests.Seconds(p));
        foreach(var skill in new[]{"Eitn","KW7k","Hz6S","D2NK"}) p.GatherLevels[skill]=10;
        Assert.Equal(4,ResourceChests.Seconds(p));
        p.GatherLevels["Hz6S"]=5;
        Assert.Equal(5.5,ResourceChests.Seconds(p));
        for(int i=1;i<=3;i++) p.MilitarySupplies[i]=int.MaxValue;
        Assert.False(ResourceChests.TryReward(p,new Random(1),out _));
        Assert.Empty(p.CraftResources);
        Assert.Equal(0,p.HoatBat);
        Assert.Equal(0,p.CongTrang);
    }

    [Theory]
    [InlineData(9999,0)] [InlineData(10000,1)] [InlineData(20000,2)] [InlineData(50000,3)]
    [InlineData(150000,4)] [InlineData(300000,5)] [InlineData(int.MaxValue,6)]
    public void MeritUpdatesMilitaryRankAndCaps(int gain,int rank)
    {
        var p=new ProgressionState();
        p.AddPoint("cong_trang",gain);
        Assert.Equal(rank,p.MilitaryRank);
        Assert.Equal(Math.Min(gain,450000),p.CongTrang);
    }
}
