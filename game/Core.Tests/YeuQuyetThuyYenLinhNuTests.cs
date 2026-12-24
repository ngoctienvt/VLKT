using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Thúy Yên Linh Nữ (B2 = 17): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetThuyYenLinhNuTests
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
        return YeuQuyetRules.Compute(p, 17);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(MatTichMods m, params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thuy_yen"; hero.SkillCatalog = Db.Skills; hero.MatTich = m; hero.FreeCasting = true;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((1, true), (2, true), (6, true), (9, true), (10, true));     // ô 2, 3, 7, 10, 11 cao cấp
        Assert.Equal(15, Mod("thuy_yen_ln_02", m).Effects[0].Waves);               // Sqe = 10 + qo
        var s3 = Mod("thuy_yen_ln_03", m);
        Assert.Equal(1.4 * 1.35, s3.Effects[0].StatScale, 9);
        Assert.True(s3.Effects[1].Enabled);
        Assert.Equal(100, s3.Effects[1].StatScale, 9);                               // qd3 × Int
        Assert.Equal(1.8, s3.Effects[1].Delay, 9);
        var s7 = Mod("thuy_yen_ln_07", m);
        Assert.Equal(0.25, s7.Effects[0].HitBuffs.Last().Modifiers[0].Value, 9);
        Assert.Equal(35 * 1.35, s7.Effects[0].OnHit[0].StatScale, 9);
        Assert.Equal(7, s7.Effects[0].StatScale, 9);                                  // uv không nhân qo
        var s10 = Mod("thuy_yen_ln_10", m);
        Assert.Equal(7 + 15, s10.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(s10.Effects[0].Procs[0].NoCap);
        Assert.Equal(9.1 * 1.35, s10.Effects[0].StatScale, 9);
        var s11 = Mod("thuy_yen_ln_11", m);
        Assert.Equal(3.28 + 5 * 30 / 64.0, s11.Effects[0].Radius, 9);               // QZ = 210 + 30qd
        Assert.Equal(0.20, s11.Effects[0].WaveLinearGrowthPct, 9);
        Assert.False(Mod("thuy_yen_ln_03", Equip()).Effects[1].Enabled);
    }

    [Fact]
    public void LinearWaveGrowth_IsNotCompounded()
    {
        var eff = new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.SelfCircle, Radius = 5, StatScale = 1, Waves = 3, WaveInterval = 0.5, IgnoreDodge = true, WaveLinearGrowthPct = 0.2 };
        var (w, hero, dummies) = CombatTestKit.Setup(CombatTestKit.Skill("lin", eff));
        double hp0 = dummies[0].CurrentHp;
        Assert.True(w.TryCast(hero, w.Catalog["lin"], null, 0, 0, out var res, out var err), err);
        double d0 = hp0 - dummies[0].CurrentHp;
        CombatTestKit.Run(w, hero, dummies, 2);
        double total = hp0 - dummies[0].CurrentHp;
        Assert.True(d0 > 0);
        Assert.Equal(d0 * 3.6, total, 3);                                               // 1 + 1.2 + 1.4
    }

    [Fact]
    public void TienLuHuong_UoAddsNoiKichPct()
    {
        var (w, hero, _) = World(Equip((4, true)));                                  // ô 5: qo 25
        hero.SkillLevels["thuy_yen_ln_05"] = 1;
        double nk = hero.GetEffectiveStats().NoiKich;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_ln_05"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 0.2);
        Assert.Equal(nk + Math.Floor(0.25 * nk), hero.GetEffectiveStats().NoiKich, 6);
    }

    [Fact]
    public void HoanThan_W9HotAndUoReachesAllies()
    {
        var ally = CombatTestKit.Dummy("ally", 3, 0, team: 0, hp: 100000);
        ally.IsStaticDummy = false;
        var far = CombatTestKit.Dummy("far", 20, 0, team: 0, hp: 100000);
        far.IsStaticDummy = false;
        ally.CurrentHp = far.CurrentHp = 1000;
        var (w, hero, all) = World(Equip((7, true)), ally, far);                       // ô 8: qd 5, qo 25 → 750 wc3
        hero.SkillLevels["thuy_yen_ln_08"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_ln_08"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { ally, far }, 1.3);
        Assert.Equal(1000, far.CurrentHp, 6);
        Assert.Contains(ally.Buffs.ActiveBuffs, b => b.Def.Id == "hoan_than_hoi_phuc");
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "hoan_than_hoi_phuc");
        Assert.True(ally.CurrentHp >= 1000 + 0.15 * 100000);
        Assert.Equal(0.05, hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "hoan_than_hoi_phuc").Def.TickHealPctMaxHp, 9);
    }

    [Fact]
    public void DiepLuyen_UoRestoresMana()
    {
        var (w, hero, _) = World(Equip((11, true)));                                 // ô 12: qo 5
        hero.SkillLevels["thuy_yen_ln_12"] = 1;
        hero.CurrentMp = 0;
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 10.6);                 // 22 − L nhịp × .5s = 10.5s
        Assert.Equal(0.05 * hero.GetEffectiveStats().MaxMp, hero.CurrentMp, 6);
    }

    [Fact]
    public void HoaTien_W9DrainsNonBossAndUoExtends()
    {
        var foe = CombatTestKit.Dummy("d", 3, 0, hp: 10000);
        var (w, hero, _) = World(Equip((12, true)), foe);                             // ô 13: qd 50, qo 5
        hero.SkillLevels["thuy_yen_ln_13"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_ln_13"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { foe }, 3.5);
        Assert.Equal(5000, foe.CurrentHp, 0);
        Assert.Equal(20, hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == "cuu_vy_hoa_tien_quyet").Def.Duration, 9);
    }
}
