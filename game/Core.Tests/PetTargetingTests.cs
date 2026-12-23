using System.Collections.Generic;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class PetTargetingTests
{
    private readonly CombatEntity _owner = new() { Id = "owner", IsPlayer = true };
    private readonly CombatEntity _pet = new() { Id = "pet", X = 1 };

    private static PetTargeting.Candidate Mob(string id, double x, string target = "", bool invulnerable = false) => new(new CombatEntity
    {
        Id = id, Team = 1, X = x, CurrentHp = 10, BaseStats = new CombatStats { MaxHp = 10 }, Invulnerable = invulnerable,
    }, target);

    private string? Pick(IEnumerable<PetTargeting.Candidate> mobs, string ownerTarget = "", string current = "", bool moving = false)
        => PetTargeting.Pick(_pet, _owner, mobs, ownerTarget, current, moving, 14, 7.8125)?.Id;

    [Fact]
    public void Order_IsOwnersTarget_ThenOwnersAttacker_ThenAlliesAttacker_ThenIdle()
    {
        var idle = Mob("idle", 2);
        var onAlly = Mob("onAlly", 3, "pet");
        var onOwner = Mob("onOwner", 4, "owner");
        var focus = Mob("focus", 9);
        Assert.Equal("focus", Pick(new[] { idle, onAlly, onOwner, focus }, "focus"));
        Assert.Equal("onOwner", Pick(new[] { idle, onAlly, onOwner, focus }));
        Assert.Equal("onAlly", Pick(new[] { idle, onAlly, focus }));
        Assert.Equal("idle", Pick(new[] { idle, focus }));
    }

    [Fact]
    public void RunningOwner_DoesNotPullIdleMobs()
    {
        Assert.Null(Pick(new[] { Mob("idle", 2) }, moving: true));
        Assert.Equal("onOwner", Pick(new[] { Mob("idle", 2), Mob("onOwner", 5, "owner") }, moving: true));
    }

    [Fact]
    public void FightingABoss_KeepsIt_UntilTheOwnerPicksAnotherTarget()
    {
        var boss = Mob("boss", 8, "ally");
        boss.Mob.IsBoss = true;
        var add = Mob("add", 2, "owner");
        Assert.Equal("boss", Pick(new[] { add, boss }, current: "boss", moving: true));
        Assert.Equal("add", Pick(new[] { add, boss }, "add", current: "boss"));
        Assert.Equal("add", Pick(new[] { add, boss }));
    }

    [Fact]
    public void KeepsCurrentTargetWithinTheSameRank_AndSkipsInvalidOnes()
    {
        var mobs = new[] { Mob("a", 2, "owner"), Mob("b", 6, "owner"), Mob("safe", 1, "owner", true), Mob("far", 14.1, "owner") };
        Assert.Equal("a", Pick(mobs));
        Assert.Equal("b", Pick(mobs, current: "b"));
        Assert.Null(Pick(new[] { mobs[2], mobs[3] }, "far"));
    }
}
