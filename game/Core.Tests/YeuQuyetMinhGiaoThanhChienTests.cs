using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Minh Giáo Thánh Chiến (B2 = 19): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetMinhGiaoThanhChienTests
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
        return YeuQuyetRules.Compute(p, 19);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((2, true), (4, true), (6, true), (7, true), (8, true));       // ô 3, 5, 7, 8, 9 cao cấp
        var s3 = Mod("minh_giao_03", m);
        Assert.Equal(2.8 * 1.40, s3.Effects[0].StatScale, 9);
        Assert.Equal(0.20, s3.Effects[0].ArmorCompensationFactor, 9);
        Assert.Equal(2, s3.Effects[0].ArmorCompensationCap, 9);
        var s5 = Mod("minh_giao_05", m);
        Assert.Equal(4.2 * 1.80, s5.Effects[0].StatScale, 9);
        Assert.Equal(10, s5.Effects[0].Waves);
        var s7 = Mod("minh_giao_07", m);
        Assert.Equal(4.375 * 1.5, s7.Effects[0].Radius, 9);
        Assert.Equal(6.3 * 1.4, s7.Effects[0].StatScale, 9);
        var s8 = Mod("minh_giao_08", m);
        Assert.Equal(27, s8.Effects[0].Procs[0].ChanceBase, 9);
        Assert.Equal(8.4 * 1.4, s8.Effects[0].StatScale, 9);
        var s9 = Mod("minh_giao_09", m);
        Assert.Equal(0.5, s9.Effects[0].LifeStealPct, 9);
        Assert.True(s9.Effects[1].Enabled);
        Assert.Equal(100, s9.Effects[1].Buff!.Modifiers[0].Value, 9);

        var m2 = Equip((3, true), (5, true), (9, true), (10, true), (12, true));    // ô 4, 6, 10, 11, 13
        Assert.Equal(0.3 + 5.0, Mod("minh_giao_04", m2).Effects[0].Buff!.AttackedNoKhiChance, 9);
        Assert.Equal(50, Mod("minh_giao_06", m2).Effects[0].Buff!.Modifiers.Single(x => x.Stat == StatKey.SlowImmunePct).Value, 9);
        var s10 = Mod("minh_giao_10", m2);
        Assert.Equal(70, s10.Effects[0].CritChanceBonusPct, 9);
        Assert.Equal(0.18 + 0.20, s10.Effects[0].HitBuffs[0].Modifiers[0].Value, 9);
        Assert.Equal(0.20, s10.Effects[0].HitBuffs[0].Modifiers.Single(x => x.Stat == StatKey.TakeExtraNoiPct).Value, 9);
        Assert.True(s10.Effects.Last().Enabled);
        var s11 = Mod("minh_giao_11", m2);
        Assert.Equal(27, s11.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(s11.Effects[0].Procs[0].NoCap);
        Assert.Equal(0.5, s11.Effects[0].MissingHpBonusMult, 9);
        Assert.Equal(28 * 1.45, s11.Effects[0].StatScale, 9);
        var s13 = Mod("minh_giao_13", m2);
        Assert.Equal(17, s13.Effects[0].BuffDurationBase, 9);                       // 10 + qo (+L)
        Assert.Equal(100, s13.Effects[0].Buff!.Modifiers.Single(x => x.Stat == StatKey.ControlImmunePct).Value, 9);
    }

    [Fact]
    public void MissingHpBonus_ScalesWithLostHealth()
    {
        var eff = new SkillEffectDef { Kind = SkillEffectKind.AoE, Shape = SkillShape.SelfCircle, Radius = 50, StatScale = 1, IgnoreDodge = true, MissingHpBonusMult = 0.5 };
        var (w, hero, d) = CombatTestKit.Setup(CombatTestKit.Skill("mh", eff));
        var full = d[0]; var half = d[1];
        half.CurrentHp = 500_000;
        double f0 = full.CurrentHp, h0 = half.CurrentHp;
        Assert.True(w.TryCast(hero, w.Catalog["mh"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, d, 0.2);
        Assert.Equal((f0 - full.CurrentHp) * 1.25, h0 - half.CurrentHp, 3);
    }

    [Fact]
    public void KimLo_W9AttackedGivesNgoaiCongBuff()
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "minh_giao"; hero.SkillCatalog = Db.Skills; hero.MatTich = Equip((3, false));   // ô 4: qd 100
        hero.SkillLevels["minh_giao_04"] = 1;
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_mg_kim_lo_ngoai_cong");   // cần Kim Lô Hộ Thể
        hero.Buffs.Apply(Db.Skills["minh_giao_04"].Effects[0].Buff!, hero.Id);
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.Equal(0.3, hero.GetEffectiveStats().TangStNgoaiPct, 9);
    }
}
