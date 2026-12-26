using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Phụ hiệu đánh lặp lên người trúng đòn: Long Hồi Đầu (zEK) và Trường Hồng Quán Nhật (zOl).</summary>
public class ProcVictimRepeatTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    /// <summary>Thi triển rồi trả về từng lần mất máu của mục tiêu: (thời điểm, lượng).</summary>
    private static List<(double At, double Loss)> Run(string skill, double aimX, double procPct, double seconds,
        Action<double, CombatEntity, CombatEntity>? each = null, MatTichMods? mods = null)
    {
        var mob = CombatTestKit.Dummy("m", 5, 0);
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6; hero.FreeCasting = true; hero.BaseStats.IsMounted = skill.StartsWith("duong_gia");
        hero.BaseStats.TiLePhatDongPhuPct = procPct; hero.BaseStats.BaoKich = 0; hero.BaseStats.ChinhXac = 1e6;
        hero.SkillCatalog = Db.Skills; hero.SkillLevels[skill] = 1;
        if (mods != null) hero.MatTich = mods;
        var all = new List<CombatEntity> { hero, mob };
        var w = new CombatWorld(Db.Skills, new Random(5)) { EntitySource = () => all };
        foreach (var e in all) w.Register(e);
        Assert.True(w.TryCast(hero, Db.Skills[skill], null, aimX, 0, out _, out var err), err);
        var hits = new List<(double, double)>();
        for (double t = 0; t < seconds; t += 1 / 32.0)
        {
            double before = mob.CurrentHp;
            CombatTestKit.Run(w, hero, new[] { mob }, 1 / 32.0, 1 / 32.0);
            if (before - mob.CurrentHp > 0.5) hits.Add((t, before - mob.CurrentHp));
            each?.Invoke(t, hero, mob);
        }
        return hits;
    }

    private static void AssertTicks(List<(double At, double Loss)> hits, int ticks, double interval, double mult)
    {
        Assert.Equal(1 + ticks, hits.Count);
        for (int i = 1; i < hits.Count; i++)
        {
            Assert.Equal(interval, hits[i].At - hits[i - 1].At, 1);
            Assert.InRange(hits[i].Loss / hits[0].Loss, mult - 0.01, mult + 0.01);
        }
    }

    [Fact]
    public void LongHoiDau_HitsTenTimesForFullDamageEveryHalfSecond() =>
        AssertTicks(Run("duong_gia_ck_04", -10, 1, 8), 10, 0.5, 1.0);

    [Fact]
    public void TruongHong_HitsFiveTimesForEightyPercentEverySecond() =>
        AssertTicks(Run("vo_dang_04", 10, 1, 11), 5, 1.0, 0.8);

    [Theory]
    [InlineData("duong_gia_ck_04", -10)]
    [InlineData("vo_dang_04", 10)]
    public void WithoutProc_OnlyTheMainHitLands(string skill, double aim) => Assert.Single(Run(skill, aim, -1, 10));

    [Fact]
    public void TruongHong_StopsAfterCasterDies_ButLongHoiDauKeepsGoing()
    {
        static Action<double, CombatEntity, CombatEntity> KillAfterFirstHit() =>
            (_, hero, mob) => { if (mob.CurrentHp < 1e6 && hero.CurrentHp > 0) hero.CurrentHp = 0; };
        Assert.Equal(2, Run("vo_dang_04", 10, 1, 11, KillAfterFirstHit()).Count);
        Assert.Equal(11, Run("duong_gia_ck_04", -10, 1, 8, KillAfterFirstHit()).Count);
    }
}
