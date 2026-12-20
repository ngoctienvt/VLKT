using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>NMK Đại Từ Đại Bi Chú hồi sinh đồng đội (zc0/zcw/yjty).</summary>
public class DaiBiChuTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void DeathRules_OfferThenAccept_RevivesWithPct()
    {
        var e = CombatTestKit.Caster();
        var d = new DeathState();
        DeathRules.MarkDead(e, d);
        Assert.True(DeathRules.OfferRevive(d, 44));
        Assert.False(DeathRules.OfferRevive(d, 100));                 // SDO != 0: không nhận lời mời thứ hai
        Assert.Equal(DeathRules.ReviveOfferDuration, d.Countdown, 6);
        Assert.True(DeathRules.AcceptReviveOffer(e, d, 1000, 500));
        Assert.False(d.IsDead);
        Assert.Equal(440, e.CurrentHp, 6);
        Assert.Equal(220, e.CurrentMp, 6);

        DeathRules.MarkDead(e, d);
        DeathRules.OfferRevive(d, 50);
        DeathRules.Tick(d, 30.01);
        Assert.Equal(0, d.ReviveOfferPct);
        Assert.False(DeathRules.AcceptReviveOffer(e, d, 1000, 500));
    }

    private static (CombatWorld w, CombatEntity hero, List<(int pct, double r)> offers, List<string> notes) World(bool hasTarget, int seed = 3)
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e9;
        hero.Inventory = new Inventory();
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(seed)) { EntitySource = () => all };
        w.Register(hero);
        var offers = new List<(int, double)>();
        var notes = new List<string>();
        w.OnNotice += (_, m) => notes.Add(m);
        w.OfferRevive = (_, x, z, r, pct, _) => { if (!hasTarget) return false; if (pct > 0) offers.Add((pct, r)); return true; };
        hero.SkillLevels["nga_my_12"] = 1;
        return (w, hero, offers, notes);
    }

    private static void Cast(CombatWorld w, CombatEntity hero)
    {
        hero.SkillCooldowns.Clear();
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_12"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 4.2);
    }

    [Fact]
    public void DaiBiChu_NeedsXaLoiKimDon_OffersRevive_44Or100Pct()
    {
        var (w, hero, offers, notes) = World(hasTarget: true);
        Cast(w, hero);
        Assert.Empty(offers);
        Assert.Contains("Cần 1 Xá Lợi Kim Đơn để hồi sinh mục tiêu!", notes);

        hero.Inventory!.AddItem("orig_391_xa_loi_kim_don", 1);
        Cast(w, hero);
        Assert.Single(offers);
        Assert.Contains(offers[0].pct, new[] { 44, 100 });
        Assert.Equal(200 / 64.0, offers[0].r, 6);
        Assert.Equal(0, hero.Inventory.CountOf("orig_391_xa_loi_kim_don"));
    }

    [Fact]
    public void DaiBiChu_NoDeadAlly_KeepsItem()
    {
        var (w, hero, offers, notes) = World(hasTarget: false);
        hero.Inventory!.AddItem("orig_391_xa_loi_kim_don", 1);
        Cast(w, hero);
        Assert.Empty(offers);
        Assert.Equal(1, hero.Inventory.CountOf("orig_391_xa_loi_kim_don"));
        Assert.DoesNotContain("Cần 1 Xá Lợi Kim Đơn để hồi sinh mục tiêu!", notes);
    }
}
