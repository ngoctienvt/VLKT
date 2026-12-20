using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Thưởng sát thương theo chỉ số của bị động phái (zVD, zVS, zxZ) và phụ hiệu Thiên Hạ Vô Cẩu (zc1).</summary>
public class SkillStatScalingTests
{
    private static CombatStats Stats(double thanPhap = 0, double maxMp = 0)
        => new() { ThanPhapTotal = thanPhap, MaxMp = maxMp };

    [Theory]
    // zVD: mỗi (50 − 2L) Thân pháp +1%, không trần.
    [InlineData(1, 480, 0.10)]   // 480 / 48 = 10
    [InlineData(1, 479, 0.09)]
    [InlineData(10, 600, 0.20)]  // 600 / 30 = 20
    public void VoDangButPhap_PerThanPhap(int level, double tp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "vdb_but_phap", PerStat = StatKey.ThanPhap, StepBase = 50, StepPerLevel = -2 };
        Assert.Equal(expected, def.ValueFor(level, Stats(thanPhap: tp)), 6);
    }

    [Theory]
    // zVS: mỗi 30 Thân pháp +1%, trần .24 + .02L.
    [InlineData(1, 600, 0.20)]
    [InlineData(1, 3000, 0.26)]
    [InlineData(10, 3000, 0.44)]
    public void HuyetDinhCong_CappedPerThanPhap(int level, double tp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "ndcs_huyet_dinh", PerStat = StatKey.ThanPhap, StepBase = 30, CapBase = 0.24, CapPerLevel = 0.02 };
        Assert.Equal(expected, def.ValueFor(level, Stats(thanPhap: tp)), 6);
    }

    [Theory]
    // zxZ: mỗi 700 nội lực tối đa +1%, trần .2 + .04L.
    [InlineData(1, 6999, 0.09)]
    [InlineData(1, 70000, 0.24)]
    [InlineData(10, 70000, 0.60)]
    public void ChanVuThatTiet_PerMaxMp(int level, double maxMp, double expected)
    {
        var def = new TagDamageBonusDef { Tag = "vdk_chan_vu", PerStat = StatKey.MaxMp, StepBase = 700, CapBase = 0.2, CapPerLevel = 0.04 };
        Assert.Equal(expected, def.ValueFor(level, Stats(maxMp: maxMp)), 6);
    }

    [Fact]
    public void FlatTagBonus_Unchanged()
    {
        var def = new TagDamageBonusDef { Tag = "loi", Base = 0.15, PerLevel = 0.02 };
        Assert.Equal(0.17, def.ValueFor(1, Stats(thanPhap: 9999)), 6);
    }

    [Theory]
    // zc1: ×(1 + floor(Thân pháp / 15) × 0.01), trần ×2.5. Anh hùng có sẵn 10 điểm mỗi tiềm năng.
    [InlineData(140, 2.0, 1.10)]   // 150 / 15 = 10
    [InlineData(5000, 1.0, 2.5)]
    public void ThienHaVoCau_ProcScalesWithThanPhap(int allocated, double baseMult, double expected)
    {
        var hero = new CombatEntity { IsPlayer = true };
        hero.Potentials.ThanPhap = allocated;
        var proc = new ProcDef { DamageMultiplier = baseMult, DamageStat = StatKey.ThanPhap, DamageStatStep = 15, DamageStatMultCap = 2.5 };
        Assert.Equal(baseMult * expected, proc.DamageMultFor(hero), 6);
    }

    [Fact]
    public void Content_PassivesCarryJassScaling()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var but = db.Skills["vo_dang_tg_03"].TagDamageBonus!;
        Assert.Equal(StatKey.ThanPhap, but.PerStat);
        Assert.Equal(50, but.StepBase); Assert.Equal(-2, but.StepPerLevel);
        foreach (var id in new[] { "vo_dang_tg_04", "vo_dang_tg_09", "vo_dang_tg_10", "vo_dang_tg_12", "vo_dang_tg_13" })
            Assert.Contains("vdb_but_phap", db.Skills[id].Tags);
        Assert.Equal(StatKey.MaxMp, db.Skills["vo_dang_12"].TagDamageBonus!.PerStat);
        Assert.Equal(0.24, db.Skills["ngu_doc_cs_12"].TagDamageBonus!.CapBase, 6);
        var proc = db.Skills["cai_bang_11"].Effects[0].Procs.Single(p => p.Name == "Thiên Hạ Vô Cẩu");
        Assert.Equal(15, proc.DamageStatStep); Assert.Equal(2.5, proc.DamageStatMultCap, 6);
    }
}

/// <summary>Chỉ số buff/bị động cộng theo tiềm năng: Vô Tướng Thần Công (znK), Nê Thu Công (zde).</summary>
public class PassiveModPerStatTests
{
    [Theory]
    // znK: Ngoại phòng = 7+3L + min(floor(Gân cốt/12), 30+5L).
    [InlineData(1, 240, 30)]   // 10 + 20
    [InlineData(1, 1200, 45)]  // 10 + trần 35
    [InlineData(10, 1200, 117)] // 37 + 80 (trần 80 → floor 100 bị chặn)
    public void VoTuong_NgoaiPhongPerGanCot(int level, double ganCot, double expected)
    {
        var m = new PassiveModDef { Stat = StatKey.NgoaiPhong, Base = 7, PerLevel = 3, PerStat = StatKey.GanCot, StepBase = 12, CapBase = 30, CapPerLevel = 5 };
        Assert.Equal(expected, m.ValueFor(level, new CombatStats { GanCotTotal = ganCot }), 6);
    }

    [Fact]
    public void NeThuCong_AddsThanPhapAsNeTranh()
    {
        var m = new PassiveModDef { Stat = StatKey.NeTranh, PerStat = StatKey.ThanPhap, StepBase = 1 };
        Assert.Equal(357, m.ValueFor(3, new CombatStats { ThanPhapTotal = 357 }), 6);
    }

    [Fact]
    public void LearnedPassive_PerStatModAppliesThroughEffectiveStats()
    {
        var sk = new SkillDefinition { Id = "p", IsPassive = true };
        sk.PassiveMods.Add(new PassiveModDef { Stat = StatKey.NgoaiPhong, PerStat = StatKey.GanCot, StepBase = 12, CapBase = 30, CapPerLevel = 5 });
        var hero = new CombatEntity { IsPlayer = true, SkillCatalog = new Dictionary<string, SkillDefinition> { ["p"] = sk } };
        hero.Potentials.GanCot = 230; // + 10 khởi đầu = 240 → 20
        double before = hero.GetEffectiveStats().NgoaiPhong;
        hero.SkillLevels["p"] = 1;
        Assert.Equal(before + 20, hero.GetEffectiveStats().NgoaiPhong, 6);
    }
}
