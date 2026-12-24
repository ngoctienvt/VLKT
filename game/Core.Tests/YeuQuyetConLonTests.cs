using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Côn Lôn Thiên Sư (B2 = 15): yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetConLonTests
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
        return YeuQuyetRules.Compute(p, 15);
    }

    private static SkillDefinition Mod(string id, MatTichMods m) => MatTichSkillMods.Apply(Db.Skills[id], m, () => 0);

    private static CombatEntity Hero(MatTichMods m)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "con_lon"; hero.SkillCatalog = Db.Skills; hero.MatTich = m; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        return hero;
    }

    [Fact]
    public void ClonedValues_MatchJass()
    {
        var m = Equip((2, true), (4, true), (7, true), (9, true), (10, true));   // ô 3, 5, 8, 10, 11 cao cấp
        var s3 = Mod("con_lon_03", m);
        Assert.Equal(2.1 * 1.35, s3.Effects[0].StatScale, 9);
        Assert.Equal(25, s3.Effects[0].HitBuffs.Last().ControlRatePct, 9);       // zz5(qd3)
        Assert.Equal(ControlStatus.Root, s3.Effects[0].HitBuffs.Last().Control);
        var s5 = Mod("con_lon_05", m);
        Assert.Equal(4.2 * 1.35, s5.Effects[0].StatScale, 9);
        Assert.Equal(Db.Skills["con_lon_05"].Effects[0].Radius * 1.6, s5.Effects[0].Radius, 9);
        var s8 = Mod("con_lon_08", m);
        Assert.Equal(2.8 * 1.35, s8.Effects[0].StatScale, 9);
        Assert.Equal(0.5, s8.Effects[0].WaveInterval, 9);
        Assert.Equal(14, s8.Effects[0].Waves);
        Assert.Equal(6, s8.Effects[0].Procs[0].ExtraWaves);
        var s10 = Mod("con_lon_10", m);
        Assert.Equal(7 + 16, s10.Effects[0].Procs[0].ChanceBase, 9);
        Assert.True(s10.Effects[0].Procs[0].NoCap);
        Assert.Equal(3.5 * 1.35, Mod("con_lon_11", m).Effects[0].StatScale, 9);
    }

    [Fact]
    public void LoiTe_UoAddsOnePercentPerQo()
    {
        var hero = Hero(Equip((1, true)));                                         // ô 2: qo 30
        hero.SkillLevels["con_lon_02"] = 1;
        Assert.Equal(1 + 0.15 + 0.02 + 0.30, hero.GetTagDamageMultiplier(new[] { "loi" }), 9);
        var plain = Hero(Equip());
        plain.SkillLevels["con_lon_02"] = 1;
        Assert.Equal(1.17, plain.GetTagDamageMultiplier(new[] { "loi" }), 9);
    }

    [Fact]
    public void NguPhong_W9AddsProcChance()
    {
        var m = Equip((5, false));
        var hero = Hero(m);
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all };
        w.Register(hero);
        double kp = hero.GetEffectiveStats().TiLePhatDongPhuPct;
        hero.SkillLevels["con_lon_06"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["con_lon_06"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 1.2);
        Assert.Equal(kp + m.Qd(6) * 0.01, hero.GetEffectiveStats().TiLePhatDongPhuPct, 9);
    }

    [Fact]
    public void HuyenPhong_UoTienPhongLuuTan_LowHpWhenAttacked_Cooldown60()
    {
        var m = Equip((11, true));                                                 // ô 12: qo 10
        var hero = Hero(m);
        var mob = CombatTestKit.Dummy("m", 1, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all };
        w.Register(hero); w.Register(mob);
        hero.SkillLevels["con_lon_12"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["con_lon_12"], null, 0, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, new[] { mob }, 2.2);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "buff_con_lon_huyen_phong");
        const string tp = "buff_con_lon_tien_phong_luu_tan";
        w.ReactToBasicAttack(mob, hero);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == tp);       // máu đầy
        double max = hero.GetEffectiveStats().MaxHp;
        hero.CurrentHp = 0.3 * max;
        double armor = hero.GetEffectiveStats().NgoaiPhong;
        w.ReactToBasicAttack(mob, hero);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == tp);
        Assert.Equal(10, b.Def.Duration, 9);
        Assert.Equal(armor + 30, hero.GetEffectiveStats().NgoaiPhong, 6);
        Assert.Equal(60, hero.SkillCooldowns["con_lon_12_tien_phong"], 6);
        Assert.False(hero.SkillCooldowns.ContainsKey("con_lon_12") && hero.SkillCooldowns["con_lon_12"] > 60);
    }
}
