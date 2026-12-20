using Xunit;
namespace VLKT.Core.Tests;

public class PotionBrewingTests
{
    private static readonly SandboxData Data = ContentDatabase.LoadFromDirectory(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content"))).Sandbox!;

    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void AllTiersSpendOnlyTheirPairAndDeliverCorrectBatch(bool hp)
    {
        for (int tier=1;tier<=10;tier++)
        {
            int first=Math.Min(9,tier), cost=tier==10?6:4;
            int id=(tier<=5 ? (hp?0:5) : (hp?264:269))+tier;
            var state=new ProgressionState();
            var inv=new Inventory { MaxBagSlots=0 };
            string a=$"KjFc:{first}", b=$"KjFc:{first+1}";
            var herbs=state.CraftResources;
            herbs[a]=cost; herbs[b]=cost;
            bool Make()=>Data.TryBrew(state,inv,hp,tier,out _);
            Assert.False(Make());
            Assert.Equal(2*cost,herbs.Values.Sum());
            inv.MaxBagSlots=1;
            foreach (var key in new[]{a,b})
            {
                herbs[key]--;
                Assert.False(Make());
                Assert.Empty(inv.Bag);
                Assert.Equal(2*cost-1,herbs.Values.Sum());
                herbs[key]++;
            }
            Assert.True(Make());
            Assert.Equal(0,herbs.Values.Sum());
            var stack=Assert.Single(inv.Bag);
            Assert.Equal(Data.Links.Single(x=>x.ItemId==id).RuntimeId,stack.ItemId);
            Assert.Equal(20,stack.Quantity);
            herbs[a]=herbs[b]=cost;
            Assert.True(Make());
            Assert.Equal(40,stack.Quantity);
            stack.Quantity=int.MaxValue-19;
            herbs[a]=herbs[b]=cost;
            Assert.False(Make());
            Assert.Equal(2*cost,herbs.Values.Sum());
        }
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(11)] [InlineData(int.MaxValue)]
    public void InvalidTierDoesNotGrantItems(int tier)
    {
        var inv=new Inventory();
        Assert.False(Data.TryBrew(new(),inv,true,tier,out _));
        Assert.Empty(inv.Bag);
    }
}
