using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Nâng cấp kỹ năng phải đổi cả hiệu lực lẫn số ghi trong mô tả, theo công thức map gốc.</summary>
public class SkillLevelScalingContentTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    private static BuffInstance CastAndFindBuff(string skillId, int level, string buffId)
    {
        for (int seed = 0; seed < 40; seed++)
        {
            var (world, hero, dummies) = CombatTestKit.Setup(Db.Skills[skillId], level, seed);
            hero.BaseStats.IsMounted = skillId.StartsWith("duong_gia");
            var front = dummies.Single(d => d.Id == "front");
            Assert.True(world.TryCast(hero, Db.Skills[skillId], front, front.X, front.Z, out _, out var error), error);
            for (double t = 0; t < 6; t += 0.05)
            {
                CombatTestKit.Run(world, hero, dummies, 0.05);
                var hit = dummies.SelectMany(d => d.Buffs.ActiveBuffs).FirstOrDefault(b => b.Def.Id == buffId);
                if (hit != null) return hit;
            }
        }
        throw new InvalidOperationException($"{skillId}: không gắn được {buffId}");
    }

    private static double Mod(BuffInstance b, StatKey stat) => b.Def.Modifiers.Single(m => m.Stat == stat).Value;

    [Theory]
    [InlineData("cai_bang_04", 1, -0.09, -0.15)]
    [InlineData("cai_bang_04", 10, -0.18, -0.33)]
    [InlineData("cai_bang_ty_04", 1, -0.09, -0.15)]
    [InlineData("cai_bang_ty_04", 10, -0.18, -0.33)]
    public void DieuThuQuyet_WeakensMorePerLevelButSlowsTheSame(string id, int level, double damage, double dodge)
    {
        var buff = CastAndFindBuff(id, level, "dieu_thu_quyet");
        Assert.Equal(damage, Mod(buff, StatKey.TangStNgoaiPct), 6);
        Assert.Equal(dodge, Mod(buff, StatKey.NeTranhPct), 6);
        Assert.Equal(-0.15, Mod(buff, StatKey.TocChayPct), 6);
    }

    [Theory]
    [InlineData(1, -0.12)]
    [InlineData(10, -0.30)]
    public void TrienVanTien_LowersDodgeByTenPlusTwoPercentPerLevel(int level, double dodge)
    {
        var buff = CastAndFindBuff("duong_gia_ck_06", level, "debuff_dgc_trien_van");
        Assert.Equal(dodge, Mod(buff, StatKey.NeTranhPct), 6);
        Assert.Equal(-0.3, Mod(buff, StatKey.TocChayPct), 6);
    }

    [Theory]
    [InlineData(1, 0.10)]
    [InlineData(10, 0.28)]
    public void ThuNguyetPhu_ExtraDamageTakenScales(int level, double extra)
        => Assert.Equal(extra, Mod(CastAndFindBuff("thuy_yen_07", level, "thu_nguyet_phu"), StatKey.TakeExtraNgoaiPct), 6);

    [Theory]
    [InlineData("thieu_lam_tt_10", "stun_tltt_su_tu_hong", 1, 40)]
    [InlineData("thieu_lam_tt_10", "stun_tltt_su_tu_hong", 10, 76)]
    [InlineData("duong_gia_11", "slow_dgt_ngu_ma_thuong", 1, 20)]
    [InlineData("duong_gia_11", "slow_dgt_ngu_ma_thuong", 10, 47)]
    public void ControlChanceScales(string id, string buffId, int level, double chance)
        => Assert.Equal(chance, CastAndFindBuff(id, level, buffId).Def.ControlRatePct, 6);

    [Theory]
    [InlineData("thuy_yen_06", 1, 14)]
    [InlineData("thuy_yen_06", 10, 5)]
    [InlineData("minh_giao_tb_12", 1, 38)]
    [InlineData("minh_giao_tb_12", 10, 20)]
    public void CooldownDropsPerLevel(string id, int level, double seconds)
        => Assert.Equal(seconds, Db.Skills[id].CooldownAtLevel(level), 6);

    [Theory]
    [InlineData(1, 0.23, "duong_mon_10", StatKey.TrapSpeedPct)]
    [InlineData(10, 0.50, "duong_mon_10", StatKey.TrapSpeedPct)]
    [InlineData(1, 1, "vo_dang_tg_07", StatKey.DodgeCapBonus)]
    [InlineData(10, 10, "vo_dang_tg_07", StatKey.DodgeCapBonus)]
    public void PassiveBonusesScale(int level, double expected, string id, StatKey stat)
        => Assert.Equal(expected, Db.Skills[id].PassiveMods.Single(m => m.Stat == stat).At(level), 6);

    [Theory]
    [InlineData(1, 1.15)]
    [InlineData(10, 1.42)]
    public void CauHonTinh_RaisesDocThichCotTicksOnMarkedVictims(int level, double expected)
    {
        var mob = CombatTestKit.Dummy("m", 1.5, 0);
        var hero = CombatTestKit.Caster();
        hero.SkillCatalog = Db.Skills;
        hero.SkillLevels["duong_mon_03"] = 1; hero.SkillLevels["duong_mon_05"] = level;
        var world = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => new[] { hero, mob }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        world.Register(hero); world.Register(mob);
        hero.FreeCasting = true;
        Assert.True(world.TryCast(hero, Db.Skills["duong_mon_03"], null, 5, 0, out _, out var error), error);
        var mobs = new[] { mob };
        BuffInstance? dot = null;
        for (int i = 0; i < 80 && dot == null; i++)
        {
            CombatTestKit.Run(world, hero, mobs, 0.05);
            dot = mob.Buffs.ActiveBuffs.FirstOrDefault(b => b.Def.Id == "dot_dmak_doc_thich_cot");
        }
        Assert.NotNull(dot);
        Assert.Equal(expected, dot!.Def.TickBonusMult, 9);
        double hp = mob.CurrentHp;
        mob.Buffs.Apply(Db.Skills["duong_mon_05"].Effects[0].Buff!.CloneDefinition(), hero.Id);
        CombatTestKit.Run(world, hero, mobs, 1.1);
        Assert.Equal(dot.Def.TickDamage * expected, hp - mob.CurrentHp, 3);
    }

    [Theory]
    [InlineData(1, "3.2")]
    [InlineData(4, "3.8")]
    [InlineData(5, "4.0")]
    [InlineData(10, "5.0")]
    public void PhongBinhLenh_DescriptionMatchesSealSeconds(int level, string seconds)
    {
        var skill = Db.Skills["minh_giao_tb_06"];
        Assert.Contains($"kéo dài {seconds} giây", skill.DescriptionAt(level));
        var seal = skill.Effects[0].HitBuffs[0];
        Assert.Equal(seconds, FormattableString.Invariant($"{seal.Duration + seal.DurationPerLevel * level:0.0}"));
    }

    [Fact]
    public void NoLearnableSkillShowsRawPlaceholders()
    {
        var placeholder = new Regex(@"[@#$]|\{\d|![%.]|! (?:giây|x|lần)|&$", RegexOptions.Multiline);
        var bad = Db.Skills.Values.SelectMany(k => Enumerable.Range(1, k.MaxLevel)
            .Where(l => placeholder.IsMatch(k.DescriptionAt(l))).Select(l => $"{k.Name} cấp {l}"));
        Assert.Empty(bad);
    }

    [Fact]
    public void CompareShowsOnlyTheNumbersThatChange()
    {
        Assert.Equal("Gây 350% → 440% sát thương trong 5 giây",
            SkillDescriptionLevels.Compare("Gây 350% sát thương trong 5 giây", "Gây 440% sát thương trong 5 giây"));
        Assert.Equal("kéo dài 3.8 → 4.0 giây", SkillDescriptionLevels.Compare("kéo dài 3.8 giây", "kéo dài 4.0 giây"));
        Assert.Equal("Tên: 8% → 9% phát động", SkillDescriptionLevels.Compare("Tên: 8% phát động", "Tên: 9% phát động"));
        Assert.Equal("9% → 10%", Assert.Single(SkillDescriptionLayout.Parse("a - b\nTên: 9% → 10% phát động\n- x").Blocks).Chance);
    }
}
