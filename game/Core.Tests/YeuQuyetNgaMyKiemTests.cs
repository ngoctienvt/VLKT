using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Nga My Kiếm (B2 = 5): yếu quyết trong hàm chiêu và phần dựng lại theo JASS (cao cấp: c2 = 5).</summary>
public class YeuQuyetNgaMyKiemTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Equip(params (int idx, bool cc)[] eq)
    {
        var p = new ProgressionState { MatTichTier = 2, MatTichLevel = 100 };
        foreach (var (idx, cc) in eq)
        {
            p.Repeatable.YeuQuyet.Add(idx);
            if (cc) p.YeuQuyetCaoCap.Add(idx);
            Assert.Equal("", YeuQuyetRules.Equip(p, idx));
        }
        return YeuQuyetRules.Compute(p, 5);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "nga_my"; hero.Branch = "kiem"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void PhoTe_HealUsesCasterMaxHp_W9Multiplies()
    {
        var ally = CombatTestKit.Dummy("ally", 5, 0, team: 0, hp: 50_000);
        ally.CurrentHp = 1;
        var (w, hero, all) = World(ally);
        hero.SkillLevels["nga_my_03"] = 1;
        hero.MatTich = Equip((2, false));           // qd = 12 + 4 × 5 = 32
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_03"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.0);
        double expect = (2000 + 0.15 * hero.GetEffectiveStats().MaxHp) * 1.32;
        Assert.Equal(Math.Min(50_000, 1 + expect), ally.CurrentHp, 3);
    }

    [Fact]
    public void ThanhAm_HitsOnceThenFivePinnedTicks_UoWeakens()
    {
        var mob = CombatTestKit.Dummy("m", 5, 0);
        var (w, hero, all) = World(mob);
        hero.SkillLevels["nga_my_09"] = 1;
        hero.MatTich = Equip((8, true));            // qo = 30
        var hits = new List<double>();
        w.OnStrike += r => hits.AddRange(r.Hits.Where(h => h.VictimId == "m").Select(h => h.Damage));
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_09"], null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.7);
        Assert.Single(hits);
        Assert.Equal(0.30, mob.GetEffectiveStats().ReduceNoiDmgOutPct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 6.0);
        Assert.Equal(6, hits.Count);
    }

    [Fact]
    public void LuuThuy_W9AddsOwnDodgeAndCap()
    {
        var (w, hero, all) = World();
        hero.SkillLevels["nga_my_08"] = 1;
        hero.BaseStats.NeTranh = 101;
        hero.MatTich = Equip((7, true));            // qd = 20, qo = 35
        double before = hero.GetEffectiveStats().NeTranh;
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_08"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.5);
        var s = hero.GetEffectiveStats();
        Assert.Equal(before + Math.Floor(0.2 * before), s.NeTranh, 6);   // ED += R2I(.2 × ED)
        Assert.Equal(10, s.DodgeCapBonus, 6);
        Assert.Equal(0.35, s.SlowRateReducePct, 6);
    }

    [Fact]
    public void VanTuong_AlliesHealEverySecond_W9Cleanse()
    {
        var ally = CombatTestKit.Dummy("ally", 5, 0, team: 0, hp: 100_000);
        ally.CurrentHp = 10_000;
        var (w, hero, all) = World(ally);
        hero.SkillLevels["nga_my_13"] = 1;
        hero.MatTich = Equip((12, false));          // qd = 100
        Assert.True(w.TryCast(hero, Db.Skills["nga_my_13"], null, 0, 0, out _, out var err), err);
        var b = ally.Buffs.ActiveBuffs.Single(x => x.Def.Id == "buff_nmk_van_tuong_ho");
        Assert.Equal(7, b.Def.Duration, 6);
        Assert.Equal(100, b.Def.CleanseChancePct, 6);
        Assert.Equal(0.14, ally.GetEffectiveStats().MienDichPct, 6);
        ally.Buffs.Apply(new BuffDefinition { Id = "x_slow", IsDebuff = true, Duration = 10, Control = ControlStatus.Slow }, "z");
        CombatTestKit.Run(w, hero, all.Skip(1), 1.05);
        Assert.Equal(10_000 + 0.55 * 100_000, ally.CurrentHp, 3);
        Assert.DoesNotContain(ally.Buffs.ActiveBuffs, x => x.Def.Id == "x_slow");
    }

    [Fact]
    public void DaiBi_UoShieldsRevivedHero()
    {
        var d = new DeathState { IsDead = true };
        var e = CombatTestKit.Caster();
        Assert.True(DeathRules.OfferRevive(d, 44, 1.0));
        Assert.True(DeathRules.AcceptReviveOffer(e, d, 1000, 1000));
        Assert.Equal(1.0, e.GetEffectiveStats().MienDichPct, 6);
        var s = MatTichSkillMods.Apply(Db.Skills["nga_my_12"], Equip((11, true)), () => 0);   // qo = 25 + 15 × 5 = 100
        Assert.Equal(1.0, s.Effects[0].ReviveAlly!.ShieldPct, 6);
        Assert.True(s.CastImmunity!.Enabled);
    }

    [Fact]
    public void NgocNu_W9Pierces()
    {
        var s = MatTichSkillMods.Apply(Db.Skills["nga_my_02"], Equip((1, false)), () => 0);   // qd = 32
        Assert.Equal(0, s.Effects[0].BurstRadius);
        Assert.Equal(32, s.Effects[0].HitMultChancePct, 6);
    }
}
