using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Diệu Thủ Quyết trộm đồ (z1H) và Thâu Long Chuyển Phụng học trộm buff (zB0/zBw/zw2).</summary>
public class CaiBangSkillTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void DieuThuQuyet_Steals_25Pct_FromGatherMobs_Only()
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e9;
        var rabbit = CombatTestKit.Dummy("tho", 2, 0); rabbit.UnitTypeId = "n00I"; rabbit.Name = "Thỏ Xám";
        var boss = CombatTestKit.Dummy("khac", 2, 0.5); boss.UnitTypeId = "n0ZZ";
        var all = new List<CombatEntity> { hero, rabbit, boss };
        var w = new CombatWorld(Db.Skills, new Random(11)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        var given = new List<int>();
        var notes = new List<string>();
        w.GiveJassItem = (_, item) => { given.Add(item); return "Đuôi Thỏ"; };
        w.OnNotice += (_, m) => notes.Add(m);
        hero.SkillLevels["cai_bang_04"] = 1;
        const int casts = 400;
        for (int i = 0; i < casts; i++)
        {
            hero.SkillCooldowns.Clear();
            Assert.True(w.TryCast(hero, Db.Skills["cai_bang_04"], rabbit, rabbit.X, rabbit.Z, out _, out var err), err);
            CombatTestKit.Run(w, hero, all.Skip(1), 1.1, 0.1);
        }
        Assert.All(given, g => Assert.Equal(12, g));
        Assert.InRange(given.Count, casts * 0.25 - 40, casts * 0.25 + 40);
        Assert.Contains("Từ trên người Thỏ Xám trộm được Đuôi Thỏ", notes);

        given.Clear();
        hero.SkillCooldowns.Clear();
        for (int i = 0; i < 20; i++)
        {
            hero.SkillCooldowns.Clear();
            Assert.True(w.TryCast(hero, Db.Skills["cai_bang_04"], boss, boss.X, boss.Z, out _, out _));
            CombatTestKit.Run(w, hero, all.Skip(1), 1.1, 0.1);
        }
        Assert.Empty(given);
    }

    [Fact]
    public void ThauLong_CopiesNearbyAllyBranchBuff_CappedLevel_Duration()
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e9;
        var ally = CombatTestKit.Caster(3, 0); ally.Id = "ally"; ally.SectId = "duong_gia"; ally.Branch = "thuong_ky";
        var all = new List<CombatEntity> { hero, ally };
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        hero.SkillLevels["cai_bang_07"] = 10;
        Assert.True(w.TryCast(hero, Db.Skills["cai_bang_07"], null, hero.X, hero.Z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.1);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "buff_dgt_chien_dinh_quyet");
        Assert.Equal(10 + 2 * 10, b.Def.Duration, 6);
        // zEm c2 = min(10, 8): Ngoại phòng 18 + 2×8.
        Assert.Equal(18 + 2 * 8, b.Def.Modifiers.Single(m => m.Stat == StatKey.NgoaiPhong).Value, 6);
        Assert.Empty(ally.Buffs.ActiveBuffs.Where(x => x.Def.Id == "buff_dgt_chien_dinh_quyet"));
    }

    [Fact]
    public void ThauLong_NoAlly_RandomOneOfNine()
    {
        var copied = new HashSet<string>();
        for (int seed = 0; seed < 60; seed++)
        {
            var hero = CombatTestKit.Caster();
            hero.CurrentMp = 1e9;
            var all = new List<CombatEntity> { hero };
            var w = new CombatWorld(Db.Skills, new Random(seed)) { EntitySource = () => all };
            w.Register(hero);
            hero.SkillLevels["cai_bang_07"] = 1;
            Assert.True(w.TryCast(hero, Db.Skills["cai_bang_07"], null, 0, 0, out _, out _));
            CombatTestKit.Run(w, hero, Array.Empty<CombatEntity>(), 2.1);
            foreach (var b in hero.Buffs.ActiveBuffs) copied.Add(b.Def.Id);
        }
        Assert.Contains("buff_dgt_chien_dinh_quyet", copied);
        Assert.Contains("buff_vdb_bac_dau", copied);
        Assert.Contains("thien_hoa_diem_huong", copied);
        Assert.True(copied.Count >= 8, string.Join(",", copied));
    }
}
