using System;
using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Quái và boss không dí mãi một người: đổi sang kẻ gần nhất 0,75 giây sau chiêu, và quay sang người gần hơn đang đánh nó khi đuổi hụt.</summary>
public class BossRetargetTests
{
    private const double Dt = 0.05;

    private static CombatEntity Boss(bool isBoss = true) => new()
    {
        Id = "boss", Team = 1, IsBoss = isBoss, CurrentHp = 1000, BaseStats = new CombatStats { MaxHp = 1000, TocChay = 64, NgoaiCong = 1 },
    };

    private static CombatEntity Hero(string id, double x) => new()
    {
        Id = id, IsPlayer = true, X = x, CurrentHp = 1e6, BaseStats = new CombatStats { MaxHp = 1e6 },
    };

    [Fact]
    public void AfterASkill_AttacksTheNearestEnemy_ExactlyAfterTheDelay()
    {
        var kit = new MobSkillKitDef { Instant = new SkillDefinition { Id = "i" }, ReactDelay = 0.5 };
        var ai = new MobAiController { AggroRange = 30, AttackRange = 2, Skills = new MobSkillBrain(kit) };
        var (boss, a, b) = (Boss(), Hero("a", 2), Hero("b", 6));
        var players = new List<CombatEntity> { a, b };
        double castAt = -1, switchedAt = -1;
        ai.OnAttackedBy(a);
        for (int i = 1; i < 40 && switchedAt < 0; i++)
        {
            ai.Update(boss, players, Dt, new Random(1), tryCast: (_, _, _) => { if (castAt >= 0) return false; castAt = i * Dt; return true; });
            if (castAt >= 0) { a.X = 8; b.X = 1; }
            if (ai.CurrentTargetId == "b") switchedAt = i * Dt;
        }
        Assert.True(castAt > 0);
        Assert.InRange(switchedAt - castAt, MobSkillBrain.RetargetDelay - Dt - 1e-6, MobSkillBrain.RetargetDelay + Dt + 1e-6);
        Assert.Equal(31.25, MobSkillBrain.RetargetRange);
    }

    [Theory]
    [InlineData(true, 10, 3, "b")]   // đang đuổi, người đánh gần hơn: quay sang
    [InlineData(true, 10, 12, "a")]  // người đánh ở xa hơn: giữ
    [InlineData(true, 1, 0.5, "a")]  // đang đánh được mục tiêu: giữ
    [InlineData(false, 10, 3, "b")]  // quái thường theo cùng luật
    [InlineData(false, 10, 12, "a")]
    [InlineData(false, 1, 0.5, "a")]
    public void ChasingMob_TurnsOnACloserAttacker(bool isBoss, double targetX, double attackerX, string expected)
    {
        var ai = new MobAiController { AggroRange = 30, AttackRange = 2 };
        var (boss, a, b) = (Boss(isBoss), Hero("a", targetX), Hero("b", 25));
        var players = new List<CombatEntity> { a, b };
        ai.Update(boss, players, Dt, new Random(1));
        b.X = attackerX;
        ai.OnDamagedBy(boss, b, new Random(1), null);
        ai.OnAttackedBy(b, boss);
        ai.Update(boss, players, Dt, new Random(1));
        Assert.Equal(expected, ai.CurrentTargetId);
    }

    [Fact]
    public void ChasingNormalMob_TurnsOnACloserAttacker_WhoOnlyUsesSkills()
    {
        var ai = new MobAiController { AggroRange = 30, AttackRange = 2 };
        var (mob, a, b) = (Boss(isBoss: false), Hero("a", 10), Hero("b", 25));
        var players = new List<CombatEntity> { a, b };
        ai.Update(mob, players, Dt, new Random(1));
        b.X = 3;
        Assert.False(ai.OnDamagedBy(mob, b, new Random(1), null)); // chỉ nhận sát thương, không có đòn đánh thường
        ai.Update(mob, players, Dt, new Random(1));
        Assert.Equal("b", ai.CurrentTargetId);
    }
}
