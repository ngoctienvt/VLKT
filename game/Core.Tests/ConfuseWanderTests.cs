using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// Hỗn loạn theo JASS zzs → zze/qOjw8: "stop", rồi mỗi 0,3s ra lệnh "move" tới điểm ngẫu nhiên
/// trong ±400 (wc3) quanh vị trí hiện tại, R2I(giây/0,3) lần (tối thiểu một nhịp).
/// </summary>
public class ConfuseWanderTests
{
    private static BuffDefinition Confuse(double sec) =>
        new() { Id = "confuse", IsDebuff = true, Duration = sec, Control = ControlStatus.Confuse };

    [Theory]
    [InlineData(3.0, 0, 0, 3.0)]    // 10 nhịp × 0,3s
    [InlineData(2.0, 0, 0, 1.8)]    // R2I(6,67) = 6 nhịp
    [InlineData(30.0, 0, 0.5, 19.8)] // 20s → R2I(66,67) = 66 nhịp
    [InlineData(0.1, 0, 0, 0.3)]    // R2I = 0 vẫn chạy một nhịp rồi gỡ
    [InlineData(3.0, 0.2, 0, 2.4)]  // 3/1,2 = 2,5 → 8 nhịp
    public void ConfuseDuration_QuantizedToJassTicks(double seconds, double own, double oh, double expected)
    {
        var st = new CombatStats { ConfuseDurationReducePct = own, ControlDurationReducePct = oh };
        Assert.Equal(expected, ControlResistRules.Duration(seconds, ControlStatus.Confuse, st), 6);
    }

    [Fact]
    public void ConfuseDoesNotBlockAttackCastOrMovement()
    {
        // zze chỉ ép lệnh "move"; ability W2xb là spellbook rỗng, không cấm đánh hay ra chiêu.
        var e = new CombatEntity { Id = "p", BaseStats = new CombatStats() };
        e.Buffs.Apply(Confuse(3), "src");
        Assert.True(e.Buffs.IsConfused);
        Assert.True(e.Buffs.CanAttack);
        Assert.True(e.Buffs.CanCast);
        Assert.True(e.Buffs.CanMove);
    }

    [Fact]
    public void WanderIssuesRandomPointEveryPointThreeSecondsWithinRadius()
    {
        var e = new CombatEntity { Id = "p", X = 10, Z = -5, BaseStats = new CombatStats() };
        e.Buffs.Apply(Confuse(3), "src");
        var rng = new Random(7);

        // Nhịp đầu: bắt đầu hỗn loạn (JASS "stop"), chưa có điểm đi.
        Assert.Equal(ConfuseWanderStep.Started, ConfuseWander.Tick(e, 0.1, rng, out _, out _));
        Assert.Equal(ConfuseWanderStep.Waiting, ConfuseWander.Tick(e, 0.1, rng, out _, out _));

        var points = new List<(double x, double z)>();
        for (int i = 0; i < 40; i++)
        {
            if (ConfuseWander.Tick(e, 0.1, rng, out double x, out double z) == ConfuseWanderStep.NewPoint)
                points.Add((x, z));
        }
        // 0,2s đã trôi + 4,0s → nhịp tại 0,3/0,6/.../4,2 = 14 điểm (buff chưa tick nên vẫn hỗn loạn).
        Assert.Equal(14, points.Count);
        foreach (var (x, z) in points)
        {
            Assert.InRange(x, 10 - ConfuseWander.RadiusUnits, 10 + ConfuseWander.RadiusUnits);
            Assert.InRange(z, -5 - ConfuseWander.RadiusUnits, -5 + ConfuseWander.RadiusUnits);
        }
        Assert.Equal(400.0 / 64, ConfuseWander.RadiusUnits, 9);
        Assert.Equal(0.3, ConfuseWander.TickSeconds, 9);
    }

    [Fact]
    public void WanderResetsWhenConfuseEnds()
    {
        var e = new CombatEntity { Id = "p", BaseStats = new CombatStats() };
        e.Buffs.Apply(Confuse(0.3), "src");
        var rng = new Random(1);
        Assert.Equal(ConfuseWanderStep.Started, ConfuseWander.Tick(e, 0.2, rng, out _, out _));
        e.Buffs.Tick(0.31);
        Assert.False(e.Buffs.IsConfused);
        Assert.Equal(ConfuseWanderStep.None, ConfuseWander.Tick(e, 0.2, rng, out _, out _));
        // Lần hỗn loạn mới bắt đầu lại từ đầu.
        e.Buffs.Apply(Confuse(3), "src");
        Assert.Equal(ConfuseWanderStep.Started, ConfuseWander.Tick(e, 0.2, rng, out _, out _));
        Assert.Equal(ConfuseWanderStep.NewPoint, ConfuseWander.Tick(e, 0.1, rng, out _, out _));
    }

    /// <summary>zzT bắn dummy Aslo 'Tc5i' (effect_cham): −90% tốc chạy, −75% tốc đánh. Buff chậm không mang chỉ số thì vô tác dụng.</summary>
    [Theory]
    [InlineData("n04W", "slow_boss_z2D")]
    [InlineData("n0BP", "slow_boss_z2D")]
    [InlineData("n054", "slow_boss_ziF")]
    [InlineData("n08G", "slow_boss_zlJ")]
    [InlineData("n0DT", "slow_boss_zlJ")]
    public void ZzTSlowCarriesAsloSpeedPenalties(string unitId, string buffId)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var kit = MobSkillCatalog.For(unitId)!;
        var buffs = new[] { kit.Instant, kit.Line, kit.Point, kit.Attack }
            .Where(s => s != null)
            .SelectMany(s => s!.Effects)
            .SelectMany(e => e.HitBuffs.Concat(e.PreDamageDebuffs))
            .Where(b => b.Id == buffId)
            .ToList();
        Assert.NotEmpty(buffs);
        foreach (var b in buffs)
        {
            Assert.Equal(-0.9, b.Modifiers.Single(m => m.Stat == StatKey.TocChayPct).Value, 6);
            Assert.Equal(-0.75, b.Modifiers.Single(m => m.Stat == StatKey.TocDanhPct).Value, 6);
        }
    }

    [Fact]
    public void ConfusedMobWandersInsteadOfChasingOrAttacking()
    {
        var mob = new CombatEntity
        {
            Id = "m", Team = 1, X = 0, Z = 0, HomeX = 0, HomeZ = 0, CurrentHp = 100,
            BaseStats = new CombatStats { MaxHp = 100, TocChay = 300, BaseAttackCooldown = 1 }
        };
        var hero = new CombatEntity { Id = "h", Team = 0, X = 1, Z = 0, CurrentHp = 100, BaseStats = new CombatStats { MaxHp = 100 } };
        mob.Buffs.Apply(Confuse(3), "h");
        var ai = new MobAiController { AttackRange = 3 };
        var rng = new Random(3);
        bool hitHero = false;
        for (int i = 0; i < 20; i++)
            ai.Update(mob, new[] { hero }, 0.1, rng, onHit: (_, _) => hitHero = true);
        Assert.False(hitHero);
        Assert.False(ai.Swing.IsBusy);
        Assert.InRange(Math.Abs(mob.X) + Math.Abs(mob.Z), 0.05, 2 * ConfuseWander.RadiusUnits + 1);
    }
}
