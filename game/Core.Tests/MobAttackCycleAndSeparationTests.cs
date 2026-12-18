using System;
using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Nhịp đánh thường WC3 của quái (damage point, backswing, đệm tầm) và va chạm unit không chồng nhau.</summary>
public class MobAttackCycleAndSeparationTests
{
    private static CombatEntity Hero(double x = 0, double z = 0) => new()
    {
        Id = "hero", Name = "Hero", IsPlayer = true, Team = 0, X = x, Z = z, CurrentHp = 1000,
        BaseStats = new CombatStats { MaxHp = 1000 }
    };

    private static CombatEntity Mob(string id = "m", double x = 0, double z = 2.0) => new()
    {
        Id = id, Name = "Sơn Tặc", Team = 1, X = x, Z = z, HomeX = x, HomeZ = z, CurrentHp = 500,
        CollisionRadius = 0.5,
        BaseStats = new CombatStats { MaxHp = 500, NgoaiCong = 80, TocChay = 240, BaseAttackCooldown = 1.35, ChinhXac = 1000 }
    };

    private static void Step(MobAiController ai, CombatEntity mob, CombatEntity hero, double dt, Action? onHit = null)
    {
        mob.Tick(dt);
        ai.Update(mob, new List<CombatEntity> { hero }, dt, new Random(7), onHit: (_, _) => onHit?.Invoke());
    }

    [Fact]
    public void Damage_Lands_At_Damage_Point_Not_At_Swing_Start()
    {
        var hero = Hero(); var mob = Mob();
        var ai = new MobAiController { AggroRange = 10, AttackRange = 1.0 };
        int hits = 0;
        double t = 0;
        while (hits == 0 && t < 1.0) { Step(ai, mob, hero, 0.02, () => hits++); t += 0.02; }
        Assert.Equal(1, hits);
        Assert.InRange(t, 0.28, 0.34);
        Assert.True(hero.CurrentHp < 1000);
    }

    [Fact]
    public void Mob_Stands_Still_While_Swinging()
    {
        var hero = Hero(); var mob = Mob();
        var ai = new MobAiController { AggroRange = 10, AttackRange = 1.0 };
        Step(ai, mob, hero, 0.02);
        Assert.True(ai.Swing.IsBusy);
        hero.Z = -0.5; // lùi nhẹ ra ngoài tầm nhưng trong đệm: quái vẫn đứng vung tới damage point
        for (int i = 0; i < 12; i++) Step(ai, mob, hero, 0.02);
        Assert.Equal(2.0, mob.Z, 6);

        // Mục tiêu đứng trong tầm: quái đứng yên suốt backswing tới khi hồi đòn xong.
        hero.Z = 0;
        for (int i = 0; i < 20; i++) Step(ai, mob, hero, 0.02);
        Assert.Equal(2.0, mob.Z, 6);
    }

    [Fact]
    public void Target_Leaving_Range_Plus_Buffer_Cancels_Swing_Without_Damage()
    {
        var hero = Hero(); var mob = Mob();
        var ai = new MobAiController { AggroRange = 30, AttackRange = 1.0 };
        int hits = 0;
        Step(ai, mob, hero, 0.02, () => hits++);
        Assert.True(ai.Swing.IsWindingUp);
        hero.Z = -10; // ra ngoài tầm (1 + 0,5 + 0,5) + đệm 3,9 m
        Step(ai, mob, hero, 0.02, () => hits++);
        Assert.False(ai.Swing.IsWindingUp);
        Assert.Equal(0, hits);
        Assert.Equal(1000, hero.CurrentHp);
        Step(ai, mob, hero, 0.02);
        Assert.Equal(MobAiState.Chase, ai.State);
    }

    [Fact]
    public void Target_Moving_Within_Buffer_Still_Gets_Hit()
    {
        var hero = Hero(); var mob = Mob();
        var ai = new MobAiController { AggroRange = 30, AttackRange = 1.0 };
        int hits = 0;
        Step(ai, mob, hero, 0.02, () => hits++);
        hero.Z = -3.0; // cách 5 m: ngoài tầm 2 m nhưng trong tầm + đệm 5,9 m
        for (int i = 0; i < 20; i++) Step(ai, mob, hero, 0.02, () => hits++);
        Assert.Equal(1, hits);
    }

    [Fact]
    public void Stun_During_Windup_Cancels_Swing()
    {
        var hero = Hero(); var mob = Mob();
        var ai = new MobAiController { AggroRange = 10, AttackRange = 1.0 };
        int hits = 0;
        Step(ai, mob, hero, 0.02, () => hits++);
        mob.Buffs.Apply(new BuffDefinition { Id = "stun", Name = "Choáng", IsDebuff = true, Duration = 2, Control = ControlStatus.Stun }, "hero");
        for (int i = 0; i < 20; i++) Step(ai, mob, hero, 0.02, () => hits++);
        Assert.Equal(0, hits);
    }

    [Fact]
    public void Attack_Range_Is_Edge_To_Edge()
    {
        var hero = Hero();
        var mob = Mob(z: 2.9); // tâm cách 2,9 m; tầm vũ khí 2 m + bán kính 0,5 + 0,5 = 3 m
        var ai = new MobAiController { AggroRange = 10, AttackRange = 2.0 };
        Step(ai, mob, hero, 0.02);
        Assert.Equal(MobAiState.Attack, ai.State);
        Assert.Equal(2.9, mob.Z, 6);
    }

    [Fact]
    public void Separation_Pushes_Stacked_Mobs_Apart()
    {
        var a = Mob("a", 0, 0); var b = Mob("b", 0.1, 0); var c = Mob("c", 0, 0);
        var mobs = new List<CombatEntity> { a, b, c };
        for (int i = 0; i < 10; i++) UnitSeparation.Resolve(mobs, Array.Empty<CombatEntity>(), null);
        for (int i = 0; i < mobs.Count; i++)
        for (int j = i + 1; j < mobs.Count; j++)
            Assert.True(double.Hypot(mobs[i].X - mobs[j].X, mobs[i].Z - mobs[j].Z) > 0.9,
                $"{mobs[i].Id}-{mobs[j].Id} vẫn chồng nhau");
    }

    [Fact]
    public void Separation_Never_Moves_Hero_Or_Rooted_Mob()
    {
        var hero = Hero(0, 0);
        var mob = Mob("m", 0.2, 0);
        var rooted = Mob("r", 5, 0);
        var pusher = Mob("p", 5.2, 0);
        rooted.Buffs.Apply(new BuffDefinition { Id = "root", Name = "Trói", IsDebuff = true, Duration = 5, Control = ControlStatus.Root }, "hero");
        UnitSeparation.Resolve(new List<CombatEntity> { mob, rooted, pusher }, new List<CombatEntity> { hero }, null);
        Assert.Equal(0, hero.X, 9);
        Assert.Equal(5, rooted.X, 9);
        Assert.True(mob.X >= 1.0 - 1e-6);
        Assert.True(pusher.X >= 6.0 - 1e-6);
    }

    [Fact]
    public void Mobs_Sharing_One_Home_All_Settle_Idle_After_Leash()
    {
        var mobs = new List<CombatEntity>();
        var ais = new List<MobAiController>();
        for (int i = 0; i < 6; i++)
        {
            var m = Mob("m" + i, 0, 0);
            m.X = 15 + i * 0.3; m.Z = 15;
            mobs.Add(m);
            ais.Add(new MobAiController { AggroRange = 10, LeashRange = 5, AttackRange = 1.0 });
        }
        var none = new List<CombatEntity>();
        for (int t = 0; t < 600; t++)
        {
            for (int i = 0; i < mobs.Count; i++) { mobs[i].Tick(0.05); ais[i].Update(mobs[i], none, 0.05, new Random(i)); }
            UnitSeparation.Resolve(mobs, none, null);
        }
        Assert.All(ais, ai => Assert.Equal(MobAiState.Idle, ai.State));
    }
}
