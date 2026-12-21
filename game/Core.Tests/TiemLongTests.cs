using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>TLVT Ea5F (Tiềm Long Túc Diệt Công làm các chiêu khác miễn khống chế) và TLTT Phá Ma Chú lấy cấp ô 4.</summary>
public class TiemLongTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, CombatEntity mob, List<CombatEntity> all) World(string sect, string branch)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = sect; hero.Branch = branch; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        var mob = CombatTestKit.Dummy("m", 2, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        w.Register(hero); w.Register(mob);
        return (w, hero, mob, all);
    }

    [Fact]
    public void LaHanQuyen_ControlImmune_OnlyUnderTiemLong()
    {
        var (w, hero, mob, all) = World("thieu_lam", "vo_tong");
        hero.SkillLevels["thieu_lam_vt_03"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_03"], mob, mob.X, mob.Z, out _, out var err), err);
        Assert.Equal(0, hero.GetEffectiveStats().ControlImmunePct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 3);

        hero.Buffs.Apply(new BuffDefinition { Id = "buff_tlvt_tiem_long", Duration = 30 }, hero.Id);
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_03"], mob, mob.X, mob.Z, out _, out err), err);
        Assert.Equal(100, hero.GetEffectiveStats().ControlImmunePct, 6);
        var stun = new BuffDefinition { Id = "s", IsDebuff = true, Duration = 1, Control = ControlStatus.Stun };
        Assert.Null(ControlResistRules.Resolve(hero, stun, new Random(1)));
        CombatTestKit.Run(w, hero, all.Skip(1), 5);
        Assert.Equal(0, hero.GetEffectiveStats().ControlImmunePct, 6);
    }

    [Fact]
    public void ThatBaoThanChieu_FifteenSecondsImmune_UnderTiemLong()
    {
        var (w, hero, mob, all) = World("thieu_lam", "vo_tong");
        hero.SkillLevels["thieu_lam_vt_02"] = 1;
        hero.Buffs.Apply(new BuffDefinition { Id = "buff_tlvt_tiem_long", Duration = 30 }, hero.Id);
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_vt_02"], null, hero.X, hero.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 14.5);
        Assert.Equal(100, hero.GetEffectiveStats().ControlImmunePct, 6);
        CombatTestKit.Run(w, hero, all.Skip(1), 1);
        Assert.Equal(0, hero.GetEffectiveStats().ControlImmunePct, 6);
    }

    [Theory]
    [InlineData(0, 18)]
    [InlineData(5, 28)]
    public void PhaMaChu_DurationFromNguChuyenChiLevel(int slot4Level, double seconds)
    {
        var (w, hero, mob, all) = World("thieu_lam", "thien_tong");
        hero.SkillLevels["thieu_lam_tt_06"] = 10;
        if (slot4Level > 0) hero.SkillLevels["thieu_lam_tt_04"] = slot4Level;
        mob.BaseStats.Element = ElementType.AmHe;
        Assert.True(w.TryCast(hero, Db.Skills["thieu_lam_tt_06"], mob, mob.X, mob.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 0.5);
        var b = mob.Buffs.ActiveBuffs.Single(x => x.Def.Id == "debuff_tltt_pha_ma_chu");
        // Kim Chử Trấn Ma (7 + cấp ô 4)% đẩy lên 60s; hạt giống 5 không phát động ở cả hai cấp.
        Assert.Equal(seconds, b.Def.Duration, 6);
    }
}
