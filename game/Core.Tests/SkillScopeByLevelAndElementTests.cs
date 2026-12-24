using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Cự li lướt theo cấp, sát thương chỉ lên hệ Âm và phụ hiệu hồi theo nhịp của chiêu hồi phục.</summary>
public class SkillScopeByLevelAndElementTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
        protected override double Sample() => value;
    }

    private static CombatWorld World(double roll, params CombatEntity[] all)
    {
        var w = new CombatWorld(Db.Skills, new FixedRandom(roll)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return w;
    }

    [Theory]
    [InlineData(1, 300)]
    [InlineData(5, 500)]
    [InlineData(10, 750)]
    public void Dap_van_xao_bo_reaches_250_plus_50_per_level(int level, double wc3)
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6;
        hero.SkillLevels["thuy_yen_12"] = level;
        var w = World(0.999, hero);
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_12"], null, 40, 0, out var res, out var err), err);
        Assert.Equal(wc3 / 64.0, res!.DashEndX, 6);
    }

    private static (CombatEntity hero, CombatEntity ally, CombatEntity ghost, CombatEntity beast) HealScene(double roll, double seconds)
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6;
        hero.SkillLevels["nga_my_03"] = 1;
        var ally = CombatTestKit.Dummy("ally", 5, 1, team: 0, hp: 1_000_000);
        ally.CurrentHp = 1;
        var ghost = CombatTestKit.Dummy("ghost", 5, -1);
        ghost.BaseStats.Element = ElementType.AmHe;
        var beast = CombatTestKit.Dummy("beast", 6, 0);
        beast.BaseStats.Element = ElementType.Moc;
        var w = World(roll, hero, ally, ghost, beast);
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_03"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, [ally, ghost, beast], seconds);
        return (hero, ally, ghost, beast);
    }

    [Fact]
    public void Pho_te_chung_sinh_only_hurts_dark_enemies()
    {
        var (_, _, ghost, beast) = HealScene(0.999, 3);
        Assert.True(ghost.CurrentHp < 1_000_000);
        Assert.Equal(1_000_000, beast.CurrentHp);
    }

    [Theory]
    [InlineData(0.999, 0)]
    [InlineData(0.0, 10)]
    public void Thien_giang_cam_lam_heals_a_tenth_of_the_receivers_life_ten_times(double roll, int ticks)
    {
        var (hero, ally, _, _) = HealScene(roll, 8);
        double direct = 2000 + 0.15 * hero.GetEffectiveStats().MaxHp;
        Assert.Equal(Math.Min(1_000_000, 1 + direct + ticks * 100_000), ally.CurrentHp, 3);
    }

    [Theory]
    [InlineData("thieu_lam_09")]
    [InlineData("thieu_lam_vt_09")]
    public void La_han_tran_raises_proc_chance_in_uneven_steps(string id)
    {
        var mod = Db.Skills[id].PassiveMods.Single(m => m.Stat == StatKey.TiLePhatDongPhuPct);
        Assert.Equal([0.01, 0.01, 0.02, 0.02, 0.03, 0.03, 0.04, 0.04, 0.05, 0.06], Enumerable.Range(1, 10).Select(mod.At));
    }
}
