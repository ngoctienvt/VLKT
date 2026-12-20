using Xunit;
namespace VLKT.Core.Tests;

public class HeroRecoveryTests
{
    private static readonly ContentDatabase Db=ContentDatabase.LoadFromDirectory(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Content")));
    private readonly HeroRecovery clock=new();
    private readonly CombatEntity hero=new() { Level=100, ChuyenSinh=2,SectId="thieu_lam",Branch="vo_tong",CurrentHp=1,CurrentMp=0 };
    private readonly CombatStats stats=new(){MaxHp=5000,MaxMp=5000};

    [Fact]
    public void EachBranchMatchesSourceAndPulsesOnlyEveryFiveSeconds()
    {
        int[] hp={4,4,8,7,5,3,3,6,6,7,7,5,5,7,3,5,5,3,7};
        Assert.Equal(hp.Select(x=>x/10.0),Db.Sandbox!.Recovery.Select(x=>x.Hp));
        for(int i=0;i<299;i++) clock.Tick(hero,stats,Db.Sandbox!,1.0/60);
        Assert.Equal(1,hero.CurrentHp);
        clock.Tick(hero,stats,Db.Sandbox!,1.0/60);
        Assert.Equal(121,hero.CurrentHp);
        Assert.Equal(180,hero.CurrentMp);
        clock.Tick(hero,stats,Db.Sandbox!,10);
        Assert.Equal(361,hero.CurrentHp);
        Assert.Equal(540,hero.CurrentMp);
    }

    [Fact]
    public void CraftedRegenMultipliesFlatBonusesUntilRemoved()
    {
        var inv=new Inventory();
        foreach(var id in new[]{"map_equip_3003","map_equip_3106"})
        {
            Assert.True(inv.AddItem(id,1,false));
            Assert.True(inv.TryEquip(inv.Bag[0].InstanceId,hero,Db.Items,out _));
        }
        stats.HpRegenPer5s=20;
        stats.MpRegenPer5s=10;
        var with=CombatStats.Compute(stats,new PotentialStats(),inv.CollectEquipmentModifiers(Db.Items));
        clock.Tick(hero,with,Db.Sandbox!,5);
        Assert.Equal(1+140*1.24,hero.CurrentHp,6);
        Assert.Equal(190*1.26,hero.CurrentMp,6);
        inv.Equipped.Clear();
        var without=CombatStats.Compute(stats,new PotentialStats(),inv.CollectEquipmentModifiers(Db.Items));
        clock.Tick(hero,without,Db.Sandbox!,5);
        Assert.Equal(1+140*1.24+140,hero.CurrentHp,6);
        Assert.Equal(190*1.26+190,hero.CurrentMp,6);
    }

    [Fact]
    public void DeathDiscardsPulsesAndRecoveryNeverOverfills()
    {
        hero.CurrentHp=0;
        clock.Tick(hero,stats,Db.Sandbox!,10);
        Assert.Equal(0,hero.CurrentHp);
        Assert.Equal(0,hero.CurrentMp);
        hero.CurrentHp=hero.CurrentMp=4999;
        clock.Tick(hero,stats,Db.Sandbox!,4);
        Assert.Equal(4999,hero.CurrentHp);
        clock.Tick(hero,stats,Db.Sandbox!,1);
        Assert.Equal(5000,hero.CurrentHp);
        Assert.Equal(5000,hero.CurrentMp);
    }
}
