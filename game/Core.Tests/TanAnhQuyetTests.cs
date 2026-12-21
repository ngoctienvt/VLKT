using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>VDB Tàn Ảnh Quyết (ngqli/zBH): ẩn thân + dấu HX6M 30s; Càn Khôn Quyết (bmlk9) gặp dấu thì gỡ và phát Vô Địch (zB2).</summary>
public class TanAnhQuyetTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private const string Mark = "vdb_tan_anh_quyet", VoDich = "buff_vdb_tan_anh";

    [Fact]
    public void Cooldown_Is52Minus2PerLevel()
    {
        var sk = Db.Skills["vo_dang_tg_08"];
        var e = new CombatEntity();
        e.SkillLevels[sk.Id] = 1;
        Assert.Equal(50, sk.CooldownFor(e), 6);
        e.SkillLevels[sk.Id] = 10;
        Assert.Equal(32, sk.CooldownFor(e), 6);
    }

    [Fact]
    public void VoDich_OnlyFromCanKhonWithMark_AndConsumesMark()
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e9;
        var mob = CombatTestKit.Dummy("m", 3, 0);
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all };
        foreach (var x in all) w.Register(x);
        hero.SkillLevels["vo_dang_tg_08"] = 5;
        hero.SkillLevels["vo_dang_tg_10"] = 1;
        hero.SkillLevels["vo_dang_tg_05"] = 1;
        bool Has(string id) => hero.Buffs.ActiveBuffs.Any(b => b.Def.Id == id);
        void Cast(string id)
        {
            hero.SkillCooldowns.Clear();
            Assert.True(w.TryCast(hero, Db.Skills[id], mob, mob.X, mob.Z, out _, out var err), err);
            CombatTestKit.Run(w, hero, all.Skip(1), 0.5, 1d / 32);
        }

        Cast("vo_dang_tg_10");
        Assert.False(Has(VoDich));

        Cast("vo_dang_tg_08");
        Assert.True(Has(Mark));
        Assert.True(Has("vdb_tan_anh_an_than"));
        Assert.False(Has(VoDich));

        Cast("vo_dang_tg_10");
        Assert.False(Has(Mark));
        Assert.False(Has("vdb_tan_anh_an_than"));
        var buff = hero.Buffs.ActiveBuffs.Single(b => b.Def.Id == VoDich);
        Assert.Equal(6, buff.Def.Duration, 6);
        // zB2 Bc +.5+.08×cấp ô 8 (cấp 5 → .9)
        Assert.Contains(buff.Def.Modifiers, m => m.Stat == StatKey.TangStNgoaiPct && Math.Abs(m.Value - 0.9) < 1e-9);

        hero.Buffs.Remove(VoDich);
        Cast("vo_dang_tg_08");
        Cast("vo_dang_tg_05");                 // hpjb gỡ dấu
        Assert.False(Has(Mark));
        Cast("vo_dang_tg_10");
        Assert.False(Has(VoDich));
    }
}
