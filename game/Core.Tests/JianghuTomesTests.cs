using Xunit;
namespace VLKT.Core.Tests;

/// <summary>Mật Tịch Giang Hồ theo JASS z0z/z07/lJ63/z08/reuy/czx32 (xem Core/JianghuTomes.cs).</summary>
public class JianghuTomesTests
{
    private static double Sum(IEnumerable<StatModifier> m, StatKey k) => m.Where(x => x.Stat == k).Sum(x => x.Value);

    [Theory]
    [InlineData(1, 1)] [InlineData(5, 1)] [InlineData(6, 2)] [InlineData(10, 2)] [InlineData(11, 3)] [InlineData(15, 3)] [InlineData(16, 4)] [InlineData(20, 4)]
    public void TierFollowsZ0V(int c8, int tier) => Assert.Equal(tier, JianghuTomeRules.Tier(c8));

    [Fact]
    public void LearnUnlocksThenGivesFragmentsAndLangBaLevelsUpToTen()
    {
        var p = new ProgressionState();
        Assert.Equal(0, JianghuTomeRules.Learn(p, 7, out var m));
        Assert.Equal("Kích hoạt mật tịch giang hồ Huyền Thạch Công Phổ!", m);
        Assert.Equal(1, JianghuTomeRules.Level(p, 7));
        Assert.Equal(2, JianghuTomeRules.Learn(p, 7, out m));
        Assert.Equal(1, JianghuTomeRules.Level(p, 7));
        for (int i = 1; i <= 10; i++) Assert.Equal(0, JianghuTomeRules.Learn(p, 20, out _));
        Assert.Equal(10, JianghuTomeRules.Level(p, 20));
        Assert.Equal(4, JianghuTomeRules.Learn(p, 20, out _));
    }

    [Fact]
    public void LegacyOwnedSetCountsAsLevelOne()
    {
        var p = new ProgressionState();
        p.JianghuTomes.Add(12);
        Assert.Equal(1, JianghuTomeRules.Level(p, 12));
        Assert.Equal(3, Sum(JianghuTomeRules.Modifiers(p), StatKey.SucManh));
    }

    [Fact]
    public void PermanentPotentialsAreTierTimesLevelPlusEquippedEffect()
    {
        var p = new ProgressionState();
        p.JianghuTomes.UnionWith(new[] { 1, 7, 20 });
        p.JianghuTomeLevels[1] = 3; p.JianghuTomeLevels[7] = 2; p.JianghuTomeLevels[20] = 1;
        var mods = JianghuTomeRules.Modifiers(p);
        foreach (var k in new[] { StatKey.SucManh, StatKey.NoiCong, StatKey.ThanPhap }) Assert.Equal(11, Sum(mods, k));
        Assert.Equal(11, Sum(mods, StatKey.GanCot));
        Assert.Equal("Đang dùng Huyền Thạch Công Phổ (cấp 2).", JianghuTomeRules.Equip(p, 7));
        mods = JianghuTomeRules.Modifiers(p);
        Assert.Equal(18, Sum(mods, StatKey.NgoaiPhong));
        Assert.Equal(11 + 60, Sum(mods, StatKey.GanCot));
        Assert.Equal("Chưa sở hữu mật tịch này!", JianghuTomeRules.Equip(p, 9));
    }

    [Fact]
    public void ProgressionModifiersIncludeJianghu()
    {
        var p = new ProgressionState();
        JianghuTomeRules.Learn(p, 16, out _);
        Assert.Equal(4, Sum(p.GetProgressionModifiers(), StatKey.ThanPhap));
    }

    [Fact]
    public void VoLamMatTichUpgradesEquippedTomeOfSameTierOnly()
    {
        var p = new ProgressionState();
        JianghuTomeRules.Learn(p, 11, out _);
        Assert.False(JianghuTomeRules.UpgradeEquipped(p, 3, out _));
        JianghuTomeRules.Equip(p, 11);
        Assert.False(JianghuTomeRules.UpgradeEquipped(p, JianghuTomeRules.UpgradeTierOfMapItem(0xF4), out _));
        Assert.True(JianghuTomeRules.UpgradeEquipped(p, JianghuTomeRules.UpgradeTierOfMapItem(0xF5), out var m));
        Assert.Equal("Mật tịch Thiên Hà Mật Tịch đã tăng đến cấp độ 2", m);
        p.JianghuTomeLevels[11] = 10;
        Assert.False(JianghuTomeRules.UpgradeEquipped(p, 3, out m));
        Assert.Equal("Mật tịch đã đạt cấp độ tối đa!", m);
        JianghuTomeRules.Learn(p, 20, out _);
        JianghuTomeRules.Equip(p, 20);
        Assert.False(JianghuTomeRules.UpgradeEquipped(p, 4, out _));
        Assert.Equal(4, JianghuTomeRules.UpgradeTierOfMapItem(0x1AB));
    }

    [Fact]
    public void EquippedEffectsMatchZ08()
    {
        var m = JianghuTomeRules.EquippedModifiers(19, 10);
        Assert.Equal(300, Sum(m, StatKey.SucManh));
        Assert.Equal(.12, Sum(m, StatKey.TrietTieuNoiPct), 9);
        Assert.Equal(.10, Sum(m, StatKey.TiLePhatDongPhuPct), 9);
        Assert.Equal(5, Sum(m, StatKey.CritCapBonus));
        m = JianghuTomeRules.EquippedModifiers(6, 1);
        Assert.Equal(1000, Sum(m, StatKey.MaxMp));
        Assert.Equal(45, Sum(m, StatKey.NoiCong));
        m = JianghuTomeRules.EquippedModifiers(14, 1);
        Assert.Equal(.2, Sum(m, StatKey.MaxHpPct), 9);
        Assert.Equal(.06, Sum(m, StatKey.VoCuPct), 9);
        m = JianghuTomeRules.EquippedModifiers(16, 10);
        Assert.Equal(47, Sum(m, StatKey.NoiPhong));
        Assert.Equal(1, Sum(m, StatKey.KnockbackResistPct));
        Assert.Equal(.25, Sum(m, StatKey.VoCuPct), 9);
        m = JianghuTomeRules.EquippedModifiers(17, 10);
        Assert.Equal(.37, Sum(m, StatKey.TocDoXuatChieuPct), 9);
        Assert.Equal(200, Sum(m, StatKey.GanCot));
        m = JianghuTomeRules.EquippedModifiers(18, 5);
        Assert.Equal(2700, Sum(m, StatKey.MaxMp));
        Assert.Equal(0, Sum(m, StatKey.PhaDichPct));
        Assert.Empty(JianghuTomeRules.EquippedModifiers(8, 5));
    }

    [Fact]
    public void BasicAttackTomesNeedMatchingRange()
    {
        var b1 = JianghuTomeRules.BasicAttackBonus(1, 3, 1)!.Value;
        Assert.Equal(DamageKind.Physical, b1.Kind);
        Assert.Equal(3.2, b1.Mult, 9);
        Assert.Null(JianghuTomeRules.BasicAttackBonus(1, 3, 2));
        Assert.Equal(DamageKind.Internal, JianghuTomeRules.BasicAttackBonus(3, 1, 2)!.Value.Kind);
        Assert.Equal(2.0, JianghuTomeRules.BasicAttackBonus(3, 1, 2)!.Value.Mult, 9);
        Assert.Equal(DamageKind.Internal, JianghuTomeRules.BasicAttackBonus(2, 1, 8)!.Value.Kind);
        Assert.Equal(DamageKind.Physical, JianghuTomeRules.BasicAttackBonus(4, 1, 13)!.Value.Kind);
        Assert.Null(JianghuTomeRules.BasicAttackBonus(4, 1, 19));
        Assert.Null(JianghuTomeRules.BasicAttackBonus(5, 1, 1));
    }

    [Fact]
    public void ActiveSkillsFollowReuy()
    {
        var st = new CombatStats { MaxHp = 1000, DefenseBuffDurationPct = .1 };
        Assert.Equal(180, JianghuTomeRules.Activate(5, 4, st, false)!.Heal, 9);
        var b = JianghuTomeRules.Activate(8, 3, st, false)!.Buff!;
        Assert.Equal(198, b.Duration, 9);
        Assert.Equal(190, Sum(b.Modifiers, StatKey.NeTranh));
        Assert.Equal(260, Sum(b.Modifiers, StatKey.ChinhXac));
        b = JianghuTomeRules.Activate(9, 2, st, false)!.Buff!;
        Assert.Equal(60, b.Duration);
        Assert.Equal(.32, Sum(b.Modifiers, StatKey.TakeExtraNoiPct), 9);
        Assert.Equal(200, Sum(b.Modifiers, StatKey.TocChay));
        Assert.Equal(.02, Sum(b.Modifiers, StatKey.TiLePhatDongPhuPct), 9);
        b = JianghuTomeRules.Activate(11, 1, st, false)!.Buff!;
        Assert.Equal(.27, Sum(b.Modifiers, StatKey.ControlDurationReducePct), 9);
        Assert.Equal(.10, Sum(b.Modifiers, StatKey.ControlRateReducePct), 9);
        Assert.Equal(300, JianghuTomeRules.Activate(12, 1, st, false)!.Buff!.Duration);
        b = JianghuTomeRules.Activate(13, 1, st, false)!.Buff!;
        Assert.Equal(66, b.Duration, 9);
        Assert.Equal(5, b.DamageNegateChancePct);
        Assert.Equal(.30, Sum(b.Modifiers, StatKey.KnockbackResistPct), 9);
        Assert.Equal(6, Sum(b.Modifiers, StatKey.ControlImmunePct));
        Assert.True(JianghuTomeRules.Activate(20, 1, st, true)!.RemoveLangBa);
        Assert.Null(JianghuTomeRules.Activate(6, 1, st, false));
        Assert.Equal(new[] { 15.0, 60, 180, 60, 60, 180, 10 }, new[] { 5, 8, 9, 11, 12, 13, 20 }.Select(JianghuTomeRules.Cooldown));
    }

    [Fact]
    public void LangBaPaysManaEverySecondForTenMoreSpeed()
    {
        var hero = new CombatEntity { Id = "h", IsPlayer = true, CurrentMp = 1000 };
        hero.BaseStats.MaxMp = 5000;
        var buff = JianghuTomeRules.Activate(20, 2, hero.GetEffectiveStats(), false)!.Buff!;
        hero.Buffs.Replace(buff, hero.Id);
        double baseSpeed = hero.GetEffectiveStats().TocChay;
        hero.Tick(1.0);
        Assert.Equal(600, hero.CurrentMp, 6);
        Assert.Equal(70, Sum(hero.Buffs.ActiveBuffs.Single().Def.Modifiers, StatKey.TocChay));
        hero.Tick(1.0);
        Assert.Equal(200, hero.CurrentMp, 6);
        hero.Tick(1.0);
        Assert.Empty(hero.Buffs.ActiveBuffs);
        Assert.Equal(60, baseSpeed - hero.GetEffectiveStats().TocChay, 6);
    }
}
