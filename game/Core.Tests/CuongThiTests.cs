using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class CuongThiTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all, List<string> notes) World(int thanPhap, int l1 = 1, int l2 = 1, int l6 = 0)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "ngu_doc"; hero.Branch = "thi_hon";
        hero.SkillLevels["ngu_doc_01"] = l1;
        hero.SkillLevels["ngu_doc_02"] = l2;
        if (l6 > 0) hero.SkillLevels["ngu_doc_06"] = l6;
        hero.Potentials.ThanPhap = thanPhap;
        hero.CurrentMp = 1e6;
        var all = new List<CombatEntity> { hero };
        var w = new CombatWorld(Db.Skills, new Random(3)) { EntitySource = () => all };
        w.Register(hero);
        var notes = new List<string>();
        w.OnNotice += (_, m) => notes.Add(m);
        return (w, hero, all, notes);
    }

    private static void Raise(CombatWorld w, CombatEntity hero, List<CombatEntity> all, double x, double z)
    {
        Assert.True(w.TryCast(hero, Db.Skills["ngu_doc_02"], null, x, z, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 2.0);
    }

    [Fact]
    public void Build_ScalesByNguThiThuatLevel()
    {
        var t = CuongThiData.ByTier(1)!;
        Assert.Equal("n002", t.UnitId);
        var owner = new CombatEntity { Id = "o" };
        var p1 = CuongThiRules.Build(t, owner, 1, "p1");
        Assert.Equal(50000, p1.BaseStats.MaxHp);
        Assert.Equal(300, p1.BaseStats.NgoaiCong);
        Assert.Equal(30, p1.BaseStats.NgoaiPhong, 6);
        var p10 = CuongThiRules.Build(t, owner, 10, "p10");
        Assert.Equal(95000, p10.BaseStats.MaxHp);
        Assert.Equal(570, p10.BaseStats.NgoaiCong);
        Assert.Equal(19, CuongThiData.Types.Length);
        Assert.Equal(225, CuongThiData.ByTier(19)!.ThiPhuItem);
        Assert.Equal(78, CuongThiData.ByTier(14)!.ThiPhuItem);
    }

    [Fact]
    public void NguThiThuat_RaisesOwnCorpse_WhenTaLinhEnough_OnlyOne()
    {
        var (w, hero, all, notes) = World(thanPhap: 500, l6: 1);
        double taLinh = CuongThiRules.TaLinh(hero);
        Assert.Equal(Math.Floor(6 * hero.GetEffectiveStats().ThanPhapTotal), taLinh);
        w.AddCorpse(hero, CuongThiData.ByTier(1)!, 2, 0);
        Raise(w, hero, all, 2.5, 0);
        var pet = w.PetOf(hero, "cuong_thi");
        Assert.NotNull(pet);
        Assert.Empty(w.Corpses);
        Assert.Equal(50000, pet!.GetEffectiveStats().MaxHp);
        Assert.Equal(0.10, pet.GetEffectiveStats().MienDichPct, 6);   // Tạp Thi Tà Khí cấp 1
        Assert.Equal(hero.Id, pet.OwnerId);

        w.AddCorpse(hero, CuongThiData.ByTier(1)!, 2, 0);
        hero.SkillCooldowns.Clear();
        Raise(w, hero, all, 2, 0);
        Assert.Contains("Cương thi đang được triệu hồi!", notes);
        Assert.Single(w.Corpses);
    }

    [Fact]
    public void NguThiThuat_NeedsTaLinh_AndOwnCorpseInRange()
    {
        var (w, hero, all, _) = World(thanPhap: 0);
        w.AddCorpse(hero, CuongThiData.ByTier(19)!, 2, 0);       // cần 30000 Tà Linh
        Raise(w, hero, all, 2, 0);
        Assert.Null(w.PetOf(hero, "cuong_thi"));
        Assert.Single(w.Corpses);

        var other = new CombatEntity { Id = "other" };
        var (w2, h2, all2, _) = World(thanPhap: 500);
        w2.AddCorpse(other, CuongThiData.ByTier(1)!, 2, 0);
        w2.AddCorpse(h2, CuongThiData.ByTier(1)!, 9, 0);          // ngoài 200 wc3
        Raise(w2, h2, all2, 2, 0);
        Assert.Null(w2.PetOf(h2, "cuong_thi"));
    }

    [Fact]
    public void Corpse_DecaysAfter90s()
    {
        var (w, hero, all, _) = World(thanPhap: 500);
        w.AddCorpse(hero, CuongThiData.ByTier(1)!, 2, 0);
        CombatTestKit.Run(w, hero, all.Skip(1), 89.5, 0.5);
        Assert.Single(w.Corpses);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.0, 0.5);
        Assert.Empty(w.Corpses);
    }

    [Fact]
    public void OwnPetRequirement_OnlyOwnCuongThi()
    {
        var req = new TargetRequirementDef { OwnPetKind = "cuong_thi" };
        var owner = new CombatEntity { Id = "a" };
        var pet = new CombatEntity { Id = "p", OwnerId = "a", PetKind = "cuong_thi" };
        Assert.True(req.IsMet(pet, owner));
        Assert.False(req.IsMet(pet, new CombatEntity { Id = "b" }));
        Assert.False(req.IsMet(new CombatEntity { Id = "m" }, owner));
    }

    [Fact]
    public void ForcedTarget_ChasedBeyondAggro_NoHealOnReturn()
    {
        var pet = new CombatEntity { Id = "p", Team = 0, X = 0, Z = 0, HomeX = 0, HomeZ = 0, BaseStats = new CombatStats { MaxHp = 100, TocChay = 320, NgoaiCong = 10 } };
        pet.CurrentHp = 50;
        var mob = new CombatEntity { Id = "m", Team = 1, X = 15, Z = 0, BaseStats = new CombatStats { MaxHp = 100 } };
        mob.CurrentHp = 100;
        var ai = new MobAiController { AggroRange = 7.8, LeashRange = 7.8, HealOnReturnHome = false };
        ai.Update(pet, new[] { mob }, 0.1, new Random(1));
        Assert.Equal(0, pet.X, 6);                      // ngoài tầm phát hiện: không đuổi
        ai.ForcedTarget = mob;
        for (int i = 0; i < 10; i++) ai.Update(pet, new[] { mob }, 0.1, new Random(1));
        Assert.True(pet.X > 1);
        ai.ForcedTarget = null; mob.X = 100;
        for (int i = 0; i < 100; i++) ai.Update(pet, new[] { mob }, 0.1, new Random(1));
        Assert.Equal(50, pet.CurrentHp);
    }
}
