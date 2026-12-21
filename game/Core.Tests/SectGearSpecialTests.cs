using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Trang bị môn phái: Xg (Ca[B2]), XF (Cr[B2] +15%), Xl (15% ×(1+Xl)); điều kiện Gate của MatTichModDef.</summary>
public class SectGearSpecialTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static MatTichMods Gates(double xg = 0, double xf = 0, int nx15 = 0, int nx30 = 0) =>
        MatTichMods.None.WithGates(new Dictionary<string, double> { ["Xg"] = xg, ["XF"] = xf, ["Nx15"] = nx15, ["Nx30"] = nx30 });

    [Fact]
    public void JassGearCarriesSectSpecialsFromZoJ()
    {
        var items = Db.Items.Values.Where(i => i.Id.StartsWith("map_equip_")).ToList();
        double Sum(ItemDefinition i, StatKey k) => i.BaseModifiers.Where(m => m.Stat == k).Sum(m => m.Value);
        Assert.Equal(19, items.Count(i => Sum(i, StatKey.SectGearSpecial) == 1));
        Assert.Equal(19, items.Count(i => Math.Abs(Sum(i, StatKey.SectGearSkillBoost) - 0.15) < 1e-9));
        Assert.Equal(52, items.Count(i => Sum(i, StatKey.ProcDamageBonusPct) > 0));
        Assert.Equal(1, Sum(Db.Items["map_equip_7901"], StatKey.SectGearSpecial));
    }

    [Fact]
    public void GateNoneLeavesSkillUntouched()
    {
        var sk = Db.Skills["thuy_yen_ln_07"];
        Assert.Same(sk, MatTichSkillMods.Apply(sk, Gates(), () => 0));
    }

    [Fact]
    public void XgAndXfMultiplyDamage()
    {
        // zOb: uv, uP ×(1 + .3 Xg) — Tỏa Tâm Quyết; zF6: ×(1 + XF) — Bách Điệp Nghênh Hương.
        var tt = MatTichSkillMods.Apply(Db.Skills["thuy_yen_ln_07"], Gates(xg: 1), () => 0);
        Assert.All(tt.Effects, e => Assert.Equal(1.3, e.PowerMult, 9));
        var bd = MatTichSkillMods.Apply(Db.Skills["thuy_yen_ln_11"], Gates(xf: 0.15), () => 0);
        Assert.All(bd.Effects, e => Assert.Equal(1.15, e.PowerMult, 9));
    }

    [Fact]
    public void XgSkillSpecials()
    {
        var m = Gates(xg: 1);
        Assert.Equal(15, MatTichSkillMods.Apply(Db.Skills["thieu_lam_vt_10"], m, () => 0).NoKhiFreeChancePct);
        Assert.Equal(1, MatTichSkillMods.Apply(Db.Skills["ngu_doc_cs_09"], m, () => 0).EffectLevelBonus);
        Assert.Equal(4, MatTichSkillMods.Apply(Db.Skills["duong_gia_07"], m, () => 0).Effects[0].Buff!.Duration);
        Assert.Equal(40, MatTichSkillMods.Apply(Db.Skills["duong_gia_ck_09"], m, () => 0).Effects[0].Buff!.Duration);
        Assert.True(MatTichSkillMods.Apply(Db.Skills["thuy_yen_08"], m, () => 0).Effects[0].Quang);
        Assert.True(MatTichSkillMods.Apply(Db.Skills["cai_bang_04"], m, () => 0).Effects[1].Enabled);
        Assert.False(Db.Skills["cai_bang_04"].Effects[1].Enabled);
        Assert.True(MatTichSkillMods.Apply(Db.Skills["minh_giao_tb_05"], m, () => 0).CastImmunity!.Enabled);
        var mg = MatTichSkillMods.Apply(Db.Skills["minh_giao_05"], m, () => 0);
        Assert.Equal(3, mg.NoKhiGain);
        Assert.Equal(1.25, mg.Effects[0].PowerMult, 9);
        // Cầm khí Nga My: nhịp ×0.9, số nhịp R2I(10 / F9).
        var nmd = MatTichSkillMods.Apply(Db.Skills["nga_my_tg_09"], m, () => 0).Effects[0];
        Assert.Equal(1.35, nmd.WaveInterval, 9);
        Assert.Equal(7, nmd.Waves);
    }

    [Fact]
    public void CapPerSectGearRaisesKimCangAndChanVuCaps()
    {
        var pm = new PassiveModDef { Stat = StatKey.DamageTakenDivPct, PerStat = StatKey.NoiCong, StepBase = 15, PerStep = 0.01, CapBase = 0.09, CapPerLevel = 0.03, CapPerSectGear = 0.12 };
        var st = new CombatStats { NoiCongTotal = 15 * 100 };
        Assert.Equal(0.39, pm.ValueFor(10, st), 9);
        st.SectGearSpecial = 1;
        Assert.Equal(0.51, pm.ValueFor(10, st), 9);
    }

    [Fact]
    public void XlProcMultipliesDamageOn15PercentRoll()
    {
        var atk = new CombatStats { NgoaiCong = 1000, ProcDamageBonusPct = 0.22 };
        var def = new CombatStats { NgoaiPhong = 0 };
        double Hit(double roll) => DamageCalculator.Calculate(atk, def, DamageKind.Physical, 0, 1, false, 1, 1, procDamageRoll: roll).FinalDamage;
        Assert.Equal(Hit(1) * 1.22, Hit(0.15), 6);
        Assert.Equal(Hit(1), Hit(0.1501), 6);
    }

    [Fact]
    public void KinhMachNx30And15SkillHooks()
    {
        var n30 = Gates(nx30: 2);
        var tltt = MatTichSkillMods.Apply(Db.Skills["thieu_lam_tt_12"], n30, () => 0).Effects[0];
        Assert.Equal(2, tltt.Waves);
        Assert.Equal(0.4, tltt.LaterWavesMult, 9);
        Assert.Equal(0.25, MatTichSkillMods.Apply(Db.Skills["con_lon_02"], n30, () => 0).TagDamageBonus!.Base, 9);
        Assert.Equal(1.24, MatTichSkillMods.Apply(Db.Skills["thieu_lam_vt_11"], n30, () => 0).Effects[0].PowerMult, 9);
        // zm2: random ≤ 12·Nx30 thì 3 đợt.
        Assert.Equal(3, MatTichSkillMods.Apply(Db.Skills["nga_my_02"], n30, () => 24).Effects[0].Waves);
        Assert.Equal(2, MatTichSkillMods.Apply(Db.Skills["nga_my_02"], n30, () => 24.01).Effects[0].Waves);
        var tyln = MatTichSkillMods.Apply(Db.Skills["thuy_yen_ln_11"], n30, () => 0).Effects[0];
        Assert.Equal((30.0, 10.0, 6), (tyln.RepeatWaveChancePct, tyln.RepeatWaveChanceDecay, tyln.RepeatWaveMax));
        var n15 = Gates(nx15: 3);
        Assert.Equal(1.21, MatTichSkillMods.Apply(Db.Skills["minh_giao_tb_02"], n15, () => 0).Effects[0].PowerMult, 9);
        var nmk8 = MatTichSkillMods.Apply(Db.Skills["nga_my_08"], n15, () => 0).Effects[0].Procs[0];
        Assert.Equal(19, nmk8.ChanceBase, 9);
        Assert.True(nmk8.NoCap);
        var owner = new CombatEntity { MatTich = n15 };
        Assert.Equal(1.15, CombatWorld.PetNx15Mult(owner), 9);
    }
}
