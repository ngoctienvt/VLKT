using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Dương Gia Cung (B2 = 4): mũi tên dựng lại theo JASS và yếu quyết trong hàm chiêu (cao cấp: c2 = 5).</summary>
public class YeuQuyetDuongGiaCungTests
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
        return YeuQuyetRules.Compute(p, 4);
    }

    private static (CombatWorld w, CombatEntity hero, List<CombatEntity> all) World(params CombatEntity[] mobs)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "duong_gia"; hero.Branch = "cung"; hero.CurrentMp = 1e6; hero.FreeCasting = true;
        hero.BaseStats.IsMounted = true;
        hero.BaseStats.TiLePhatDongPhuPct = -1;     // không phát động phụ hiệu: kiểm tra nhánh thường
        hero.SkillCatalog = Db.Skills;
        var all = new List<CombatEntity> { hero };
        all.AddRange(mobs);
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        return (w, hero, all);
    }

    private static bool Hurt(CombatEntity e) => e.CurrentHp < 1_000_000;

    [Fact]
    public void LienXa_StopsAtFirstAndBursts_UoPierces()
    {
        CombatEntity[] Mobs() => new[] { CombatTestKit.Dummy("a", 5, 0), CombatTestKit.Dummy("near", 6, 0.5), CombatTestKit.Dummy("far", 10, 0) };
        var m = Mobs();
        var (w, hero, all) = World(m);
        hero.SkillLevels["duong_gia_ck_03"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_03"], null, 10, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.5);
        Assert.True(Hurt(m[0]) && Hurt(m[1]));      // zEw r=100 quanh địch đầu
        Assert.False(Hurt(m[2]));                  // mũi tên dừng, không tới địch sau

        var m2 = Mobs();
        var (w2, hero2, all2) = World(m2);
        hero2.SkillLevels["duong_gia_ck_03"] = 1;
        hero2.MatTich = Equip((2, true));          // qo = 25 + 15 × 5 = 100: luôn xuyên
        Assert.True(w2.TryCast(hero2, Db.Skills["duong_gia_ck_03"], null, 10, 0, out _, out err), err);
        CombatTestKit.Run(w2, hero2, all2.Skip(1), 1.5);
        Assert.True(Hurt(m2[0]) && Hurt(m2[2]));
    }

    [Fact]
    public void ToaiKim_HoiLongWindow_TenTimesFasterAndDoubleDamage()
    {
        var (w, hero, all) = World(CombatTestKit.Dummy("m", 30, 30));
        hero.SkillLevels["duong_gia_ck_04"] = 1;
        hero.SkillLevels["duong_gia_ck_08"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_08"], null, 5, 0, out _, out var err), err);
        Assert.Equal(2.0, w.ChannelOf(hero)!.Hold, 6);
        w.InterruptChannel(hero);
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_04"], null, 5, 0, out _, out err), err);
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_08"], null, 5, 0, out _, out err), err);
        Assert.Equal(0.2, w.ChannelOf(hero)!.Hold, 6);
        // W9 Hồi Long: cửa sổ 64 nhịp = 2s.
        var mods = Equip((3, false));
        var s4 = MatTichSkillMods.Apply(Db.Skills["duong_gia_ck_04"], mods, () => 0);
        Assert.Equal(2.0, s4.Effects[1].Buff!.Duration, 6);
    }

    [Fact]
    public void ToaiKim_NoProc_StopsAndExplodes_W9Weakens()
    {
        var m = new[] { CombatTestKit.Dummy("a", 5, 0), CombatTestKit.Dummy("side", 5, 3), CombatTestKit.Dummy("behind", 12, 0) };
        var (w, hero, all) = World(m);
        hero.SkillLevels["duong_gia_ck_08"] = 1;
        hero.MatTich = Equip((7, false));          // qd = 7 + 3 × 5 = 22
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_08"], null, 12, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 3.0);
        Assert.True(Hurt(m[0]) && Hurt(m[1]));
        Assert.False(Hurt(m[2]));
        Assert.Equal(0.22, m[1].GetEffectiveStats().TakeExtraNgoaiPct, 6);
        Assert.Equal(0.22, m[1].GetEffectiveStats().TakeExtraNoiPct, 6);
    }

    [Fact]
    public void KyMonThuan_BlocksBowSkills_AndMountRequired()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_ck_06"] = 1;
        hero.SkillLevels["duong_gia_ck_10"] = 1;
        hero.BaseStats.IsMounted = false;
        Assert.False(w.TryCast(hero, Db.Skills["duong_gia_ck_06"], null, 5, 0, out _, out _));
        hero.BaseStats.IsMounted = true;
        Assert.True(w.TryCast(hero, Db.Skills["duong_gia_ck_10"], null, 0, 0, out _, out var err), err);
        Assert.False(w.TryCast(hero, Db.Skills["duong_gia_ck_06"], null, 5, 0, out _, out _));
    }

    [Fact]
    public void LuuQuang_TwentySixArrows_UoAddsQo_AndCastImmunity()
    {
        var s = Db.Skills["duong_gia_ck_11"];
        Assert.Equal(26, s.Effects[0].Waves);
        var s2 = MatTichSkillMods.Apply(s, Equip((10, true)), () => 0);   // qo = 0 + 2 × 5 = 10
        Assert.Equal(36, s2.Effects[0].Waves);
        Assert.Equal(2 + 10 * 0.0625, s2.Cast!.ChannelSeconds, 6);
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_ck_11"] = 1;
        Assert.True(w.TryCast(hero, s, null, 5, 0, out _, out var err), err);
        var b = hero.Buffs.ActiveBuffs.Single(x => x.Def.Id == "cast_immunity_duong_gia_ck_11");
        Assert.Equal(ControlStatus.Root | ControlStatus.Stun | ControlStatus.Seal, b.Def.ImmuneControls);
        Assert.Equal(1, hero.GetEffectiveStats().KnockbackResistPct, 6);
        w.InterruptChannel(hero);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, x => x.Def.Id == "cast_immunity_duong_gia_ck_11");
    }

    [Fact]
    public void TranLieu_W9DividesDamage_UoHealsAtOnce()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_ck_05"] = 1;
        hero.MatTich = Equip((4, true));           // qd = 70, qo = 60
        hero.CurrentHp = 30_000;
        ReactiveBuffRules.OnAttacked(hero, new Random(1));
        Assert.Equal(30_000 + 0.6 * hero.GetEffectiveStats().MaxHp, hero.CurrentHp, 6);
        Assert.Equal(0.70, hero.GetEffectiveStats().DamageTakenDivPct, 6);
    }

    [Fact]
    public void TucMenh_W9ShortensCooldown()
    {
        var (w, hero, _) = World();
        hero.SkillLevels["duong_gia_ck_12"] = 1;
        hero.MatTich = Equip((11, false));         // qd = 15 + 5 × 5 = 40
        hero.CurrentHp = 10_000;
        ReactiveBuffRules.OnDamaged(hero);
        Assert.Equal(185 - 5 - 40, hero.SkillCooldowns["duong_gia_ck_12"], 6);
    }

    [Fact]
    public void BaVuong_UoBurnsTenPercentHp_NotBoss()
    {
        var mob = CombatTestKit.Dummy("m", 4, 0);
        var boss = CombatTestKit.Dummy("b", 4, 1);
        boss.IsBoss = true;
        var (w, hero, all) = World(mob, boss);
        hero.SkillLevels["duong_gia_ck_13"] = 1;
        var mods = Equip((12, true));              // qo = 30
        var s = MatTichSkillMods.Apply(Db.Skills["duong_gia_ck_13"], mods, () => 0);
        Assert.Equal(0.1, s.Effects[0].OnHit[0].TargetHpLossPct, 6);
        Assert.Equal(30, s.Effects[0].OnHit[0].TargetHpLossChancePct, 6);
        Assert.Equal(23.4375 + 7 * 0.46875, MatTichSkillMods.Apply(Db.Skills["duong_gia_ck_13"], mods, () => 0).Effects[0].Length, 6);
    }
}
