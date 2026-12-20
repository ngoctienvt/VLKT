using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DummyDodgeTests
{
    [Theory]
    [InlineData(DamageKind.Physical, 0, 1)]
    [InlineData(DamageKind.Physical, 100, 0)]
    [InlineData(DamageKind.Internal, 100, 0)]
    public void OnlyTrainingDummiesCannotDodge(DamageKind kind, double flat, double scale)
    {
        var victim = new CombatEntity { Id = "target", BaseStats = new CombatStats { NeTranh = 10000 } };
        var attacker = new CombatStats { NgoaiCong = 100 };
        DamageResult Hit() => DamageCalculator.Calculate(attacker, victim.GetEffectiveStats(),
            kind, flat, scale, false, 0, 1);
        Assert.True(Hit().IsDodged);
        victim.IsStaticDummy = true;
        var hit = Hit();
        Assert.False(hit.IsDodged);
        Assert.True(hit.FinalDamage > 0);
        victim.IsStaticDummy = false;
        Assert.True(Hit().IsDodged);
    }
}
