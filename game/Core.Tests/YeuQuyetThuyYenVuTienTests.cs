using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Thúy Yên Vũ Tiên (B2 = 16): yếu quyết trong hàm chiêu và trạng thái múa YeC2 (cao cấp: c2 = 5).</summary>
public class YeuQuyetThuyYenVuTienTests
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
        return YeuQuyetRules.Compute(p, 16);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(MatTichMods m, params CombatEntity[] foes)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "thuy_yen"; hero.SkillCatalog = Db.Skills; hero.MatTich = m; hero.FreeCasting = true;
        var all = new List<CombatEntity> { hero };
        all.AddRange(foes);
        var w = new CombatWorld(Db.Skills, new Random(3)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((2, true), (4, true), (6, true), (7, true), (12, true));    // ô 3, 5, 7, 8, 13 cao cấp
        Assert.Equal(150, m.Qd(3));
        var s3 = Mod("thuy_yen_03", m);
        Assert.Equal(1.6 + 1.5, s3.Effects[0].NonBossDamageMult, 9);              // OV = 1 + qd% + .6
        Assert.Equal(5 + 0.5 * 7, s3.Effects[0].Radius, 9);                       // 320 + 32×qo wc3
        Assert.Equal(1 + 0.35, Mod("thuy_yen_05", m).Effects[0].FlatBase, 9);     // S4I += 1 + qo%
        var s7 = Mod("thuy_yen_07", m);
        Assert.Equal(0.30, s7.Effects[0].HitBuffs[0].Modifiers.Single(x => x.Stat == StatKey.TakeExtraNoiPct).Value, 9);
        Assert.Equal(18, s7.Effects[0].CasterBuffPerHitChancePct, 9);
        var s8 = Mod("thuy_yen_08", m);
        Assert.Equal(5.625 + 0.5 * 7, s8.Effects[0].Radius, 9);
        Assert.Equal(4.9 * 1.35, s8.Effects[0].StatScale, 9);
        var s13 = Mod("thuy_yen_13", m);
        Assert.Equal(0.15 + 0.14, s13.Dance!.PulseHealPctMaxHp, 9);
        Assert.Equal(7 * 1.5, s13.Effects[0].StatScale, 9);
    }

    [Fact]
    public void OtherSlots_BuffValues()
    {
        var m = Equip((9, true), (10, true), (11, true));                           // ô 10, 11, 12 cao cấp
        var s10 = Mod("thuy_yen_10", m);
        Assert.Equal(0.07, s10.Effects[0].WaveGrowthPct, 9);
        var vd = s10.Effects.Last();
        Assert.True(vd.Enabled);
        Assert.Equal(0.25, vd.Buff!.ScaledMods[0].Base, 9);                         // z8M(R2I(qd% × công gốc))
        var b11 = Mod("thuy_yen_11", m).Effects[0].Buff!;
        Assert.Equal(15, b11.Modifiers.Single(x => x.Stat == StatKey.BoQuaNeTranhPct).Value, 9);
        Assert.Equal(0.25, b11.Modifiers.Single(x => x.Stat == StatKey.VoCuPct).Value, 9);
        var b12 = Mod("thuy_yen_12", m).Effects[1].Buff!;
        Assert.Equal(0.25, b12.Modifiers.Single(x => x.Stat == StatKey.DamageAmplificationPct).Value, 9);
        Assert.False(Mod("thuy_yen_03", Equip()).Effects.Last().Enabled);
    }

    [Fact]
    public void DanceTime_Di9ShortensPulsesKeepsDuration()
    {
        var s = MatTichSkillMods.WithDanceTime(Db.Skills["thuy_yen_03"], 0.6);
        Assert.Equal(12, s.Effects[0].Waves);                                       // R2I(5 / .4)
        Assert.Equal(0.4, s.Effects[0].WaveInterval, 9);
        Assert.Equal(0.4, s.Effects[0].Delay, 9);
        Assert.Equal(5, Db.Skills["thuy_yen_03"].Effects[0].Waves);
        Assert.Equal(5, MatTichSkillMods.WithDanceTime(Db.Skills["thuy_yen_03"], 0.12).Effects[0].Waves);   // R2I(5/.88)

        var (w, hero, _) = World(Equip());
        hero.BaseStats.DanceTimeReducePct = 0.6;
        hero.SkillLevels["thuy_yen_03"] = 1;
        double mp = hero.CurrentMp;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_03"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 6);
        Assert.Equal(mp - 12 * 15, hero.CurrentMp, 6);                                 // 12 nhịp × 15 nội lực
        Assert.False(hero.IsDancing);
    }

    [Fact]
    public void DanceState_AbAndNegatesEndWithDance()
    {
        var m = Equip((1, false), (3, false), (8, true));                            // W9 ô 2, ô 4; uO ô 9
        var (w, hero, _) = World(m);
        hero.SkillLevels["thuy_yen_03"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thuy_yen_03"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 0.5);
        Assert.True(hero.IsDancing);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "thuy_yen_vu_dao").Def;
        Assert.Equal(m.Qo(9) * 0.01, hero.GetEffectiveStats().MienDichPct, 9);
        Assert.Equal(100, b.NegateControlsChancePct, 9);                              // qd2 = 20 × 5
        Assert.Equal(100, b.NegateKnockbackChancePct, 9);
        var stun = new BuffDefinition { Id = "st", IsDebuff = true, Duration = 2, Control = ControlStatus.Stun, ControlRatePct = 100 };
        Assert.Null(ControlResistRules.Resolve(hero, stun, new Random(1)));
        var slow = new BuffDefinition { Id = "sl", IsDebuff = true, Duration = 2, Control = ControlStatus.Root, ControlRatePct = 100 };
        Assert.NotNull(ControlResistRules.Resolve(hero, slow, new Random(1)));
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 6);
        Assert.False(hero.IsDancing);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, x => x.Def.Id == "thuy_yen_vu_dao");
        Assert.Equal(0, hero.GetEffectiveStats().MienDichPct, 9);
    }

    [Fact]
    public void ThuNguyet_HitGivesStrengthOnceUntilExpired()
    {
        var sk = Mod("thuy_yen_07", Equip((6, true)));
        sk.Effects[0].CasterBuffPerHitChancePct = 100;
        var foe = CombatTestKit.Dummy("d", 2, 0);
        var (w, hero, _) = World(Equip(), foe);
        hero.Potentials.ThanPhap = 1001;
        hero.SkillLevels["thuy_yen_07"] = 1;
        double str = hero.GetEffectiveStats().SucManhTotal;
        Assert.True(w.TryCast(hero, sk, null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { foe }, 1.5);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "thu_nguyet_yeu_quyet");
        Assert.Equal(6, b.Def.Duration, 9);
        Assert.True(b.Remaining < 6 && b.Remaining > 5);
        Assert.True(hero.GetEffectiveStats().SucManhTotal >= str + 300);                    // R2I(.3 × Thân pháp)
    }
}
