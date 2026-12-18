using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class CombatNetEventsTests
{
    [Fact]
    public void CastAndHitEvents_RoundTripThroughJson()
    {
        var db = ContentDatabase.LoadFromDirectory(@"E:\VoLamKyTruyen\game\Content");
        var skill = db.Skills["con_lon_05"];
        var (world, hero, dummies) = CombatTestKit.Setup(skill, 3);
        hero.FreeCasting = true;
        SkillCastResult? cast = null; var strikes = new System.Collections.Generic.List<StrikeRecord>();
        world.OnCast += r => cast = r; world.OnStrike += s => strikes.Add(s);
        Assert.True(world.TryCast(hero, skill, dummies[0], 4, 0, out _, out var err), err);
        CombatTestKit.Run(world, hero, dummies, 2);

        var c = CombatNetEvents.Deserialize<CastEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(cast!)));
        Assert.Equal(skill.Id, c!.SkillId); Assert.Equal(3, c.Level); Assert.Equal(cast!.CastId, c.CastId);
        Assert.Equal(9, strikes.Count);
        var h = CombatNetEvents.Deserialize<HitEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(strikes[0], world.FindEntity)));
        Assert.Equal(strikes[0].Hits.Count, h!.Hits.Count);
        Assert.Equal(c.CastId, h.CastId);
    }

    [Fact]
    public void BuffTrapSummonEvents_RoundTrip()
    {
        var b = CombatNetEvents.Deserialize<BuffEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(new BuffRecord("e1", "b", 5, true))));
        Assert.Equal("b", b!.BuffId);
        var t = CombatNetEvents.Deserialize<TrapEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(new TrapRecord("t1", "o", "s", 1, 2, 3, 30), "created")));
        Assert.Equal("created", t!.Phase);
        var s = CombatNetEvents.Deserialize<SummonEventDto>(CombatNetEvents.Serialize(CombatNetEvents.ToDto(new SummonRecord("u1", "o", "s", "unit", 1, 2, 9), "expired")));
        Assert.Equal("expired", s!.Phase);
    }

    [Fact] public void ProtocolVersion_IsPositive() => Assert.True(NetProtocol.Version >= 3);
}
