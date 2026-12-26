using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Cuồng Bạo của boss và luồng AI thật: bị đánh → hẹn 0,5 s → CombatWorld.TryMobCast.</summary>
public sealed class BossRageAndMobAiTests
{
    private static CombatEntity Boss(double hpRatio) => new()
    {
        Id = "boss", Name = "boss", Team = 1, IsBoss = true, CurrentHp = 1000 * hpRatio,
        BaseStats = new CombatStats { MaxHp = 1000, NgoaiCong = 500, TocChay = 3, TocDanh = 100 }
    };

    [Theory]
    [InlineData(62.5, 1, false)]
    [InlineData(62.51, 1, true)]
    [InlineData(62.51, 0, false)]
    public void BossReturnRequiresBothDistanceAndDamageRoll(double distance, int seed, bool returns)
    {
        var boss = Boss(0.4);
        boss.HomeX = boss.X = 10;
        boss.HomeZ = -3;
        boss.Z = boss.HomeZ + distance;
        var ai = new MobAiController();
        Assert.Equal(!returns, ai.OnDamagedBy(boss, null, new Random(seed), null));
        Assert.Equal(returns ? boss.HomeZ : boss.HomeZ + distance, boss.Z);
        Assert.Equal(returns ? 1000 : 400, boss.CurrentHp);
        Assert.Equal(!returns, boss.Enraged);
    }

    [Fact]
    public void WorldBossKeepsItsWoundsWhenPulledBackOrWalkingHome()
    {
        var boss = Boss(0.4);
        boss.HomeX = boss.X = 10;
        boss.Z = 62.51;
        boss.KeepsWounds = true;
        var ai = new MobAiController();
        ai.OnDamagedBy(boss, null, new Random(1), null); // z84: kéo về chỗ
        Assert.Equal((0, 400), (boss.Z, boss.CurrentHp));
        Assert.True(boss.Enraged);

        boss.Z = 6; // mất mục tiêu: tự đi bộ về
        for (int i = 0; i < 200; i++) ai.Update(boss, Array.Empty<CombatEntity>(), 0.05, new Random(1));
        Assert.InRange(boss.Z, -1.5, 1.5);
        Assert.Equal(400, boss.CurrentHp);
        Assert.True(boss.Enraged);

        BossRageRules.OnKilledHero(boss); // hạ người chơi cũng không được hồi 15%
        Assert.Equal(400, boss.CurrentHp);
    }

    [Fact]
    public void BossEnragesAtHalfHealthAndBoostsAllies()
    {
        var boss = Boss(0.6);
        Assert.False(BossRageRules.OnBossDamaged(boss));
        boss.CurrentHp = 450;
        Assert.True(BossRageRules.OnBossDamaged(boss));
        Assert.False(BossRageRules.OnBossDamaged(boss)); // chỉ bật một lần
        var near = new CombatEntity { Id = "near", Team = 1, X = 14, CurrentHp = 1, BaseStats = new CombatStats { MaxHp = 1, TocChay = 2, TocDanh = 100 } };
        var far = new CombatEntity { Id = "far", Team = 1, X = 15, CurrentHp = 1, BaseStats = new CombatStats { MaxHp = 1, TocChay = 2, TocDanh = 100 } };
        BossRageRules.ApplyAura(new[] { boss, near, far });
        Assert.Equal(3.0, near.GetEffectiveStats().TocChay, 6);
        Assert.Equal(150, near.GetEffectiveStats().TocDanh, 6);
        Assert.Equal(2.0, far.GetEffectiveStats().TocChay, 6);
        Assert.Equal(1.5, BossRageRules.SkillDamageMult(boss));
        BossRageRules.OnLeashReset(boss);
        BossRageRules.ApplyAura(new[] { boss, near, far });
        Assert.Equal(2.0, near.GetEffectiveStats().TocChay, 6);
    }

    [Fact]
    public void KillingHeroHealsFifteenPercentAndMayEndRage()
    {
        var boss = Boss(0.4);
        BossRageRules.OnBossDamaged(boss);
        BossRageRules.OnKilledHero(boss);
        Assert.Equal(550, boss.CurrentHp, 6);
        Assert.False(boss.Enraged);
    }

    [Fact]
    public void AttackedBossCastsThroughCombatWorldEvenWhenRooted()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For("n050")!;
        var boss = Boss(1.0);
        boss.Buffs.Apply(new BuffDefinition { Id = "root", IsDebuff = true, Duration = 10, Control = ControlStatus.Root }, "x");
        var hero = CombatTestKit.Caster(5, 0);
        var all = new List<CombatEntity> { boss, hero };
        var world = new CombatWorld(kit.All().ToDictionary(s => s.Id), new Random(3)) { EntitySource = () => all };
        var casts = new List<string>();
        world.OnCast += r => casts.Add(r.SkillId);
        var ai = new MobAiController { AttackRange = 3, Skills = new MobSkillBrain(kit) };
        ai.OnAttackedBy(hero);
        for (int i = 0; i < 40; i++)
        {
            ai.Update(boss, new[] { hero }, 0.05, new Random(1), tryCast: (m, s, t) => world.TryMobCast(m, s, t));
            world.Tick(0.05);
        }
        Assert.Equal(kit.Instant!.Id, casts.First());
    }
}
