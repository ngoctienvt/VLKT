using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Độc sát kèm theo của chiêu Ngũ Độc Cổ Sư (zmr, zOQ, znl).</summary>
public class CoSuPoisonTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all, List<HitEntry> hits) World(double mobX)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "co_su";
        hero.CurrentMp = 1e6; hero.Potentials.NoiCong = 90;
        hero.FacingDeg = 0;
        var mob = CombatTestKit.Dummy("m", mobX, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(2)) { EntitySource = () => all, Sink = { Difficulty = CombatTestKit.Unscaled } };
        w.Register(hero); w.Register(mob);
        var hits = new List<HitEntry>();
        w.OnStrike += r => hits.AddRange(r.Hits);
        return (w, hero, mob, all, hits);
    }

    private static double Tick(CombatEntity hero, double coef) => coef * (90 + JassCombatCurves.StartingPotential) + hero.GetEffectiveStats().DocSat;

    [Fact]
    public void VoAnhMaCo_ZoneWalksForward_PoisonOncePerTarget()
    {
        var (w, hero, mob, all, hits) = World(3);
        hero.SkillLevels["ngu_doc_cs_13"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_cs_13"], null, 10, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 25);
        double tick = Tick(hero, 110);
        Assert.Equal(10, hits.Count(h => Math.Abs(h.Damage - tick) < 1e-6));
        // Tâm vùng đi 1.5m mỗi giây: đợt w ở (w+1)×1.5m, bán kính 6.25m → trúng mục tiêu ở 3m trong 6 đợt đầu.
        Assert.Equal(6, hits.Count(h => h.Damage > 0 && Math.Abs(h.Damage - tick) > 1e-6));
    }

    [Fact]
    public void VanCoThucThien_OnePoisonTickPerWave()
    {
        var (w, hero, mob, all, hits) = World(3);
        hero.SkillLevels["ngu_doc_cs_09"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_cs_09"], null, 3, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 20);
        double tick = Tick(hero, 15);
        Assert.Equal(15, hits.Count(h => Math.Abs(h.Damage - tick) < 1e-6));
    }

    [Fact]
    public void PhongCo_FourPoisonTicks()
    {
        var (w, hero, mob, all, hits) = World(3);
        hero.SkillLevels["ngu_doc_cs_04"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_cs_04"], null, 8, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 8);
        double tick = Tick(hero, 16);
        Assert.Equal(4, hits.Count(h => Math.Abs(h.Damage - tick) < 1e-6));
    }
}
