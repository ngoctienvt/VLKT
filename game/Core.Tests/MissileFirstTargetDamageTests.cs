using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// FirstTargetDamageMult on a travelling missile: JASS vGk6 keeps one flag per missile
/// (DXZ), so only the first unit the missile hits takes ×1.5, even when later victims
/// are reached on later flight steps.
/// </summary>
public sealed class MissileFirstTargetDamageTests
{
    /// <summary>Ngọc Long Xuyên Nguyệt Quyết (SssG → zm8/vGk6): z8y(9.1+3.9L), first unit hit ×1.5.</summary>
    [Fact]
    public void NgocLongXuyenNguyetQuyetFirstTargetTakesOneAndAHalf()
    {
        var db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var eff = db.Skills["thuy_yen_ln_10"].Effects.Single(e => e.Kind == SkillEffectKind.Projectile);
        Assert.Equal(1.5, eff.FirstTargetDamageMult);
        Assert.Equal(13.0, eff.ScaleAt(1), 6);
        Assert.Equal(28.6, eff.ScaleAt(5), 6);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyTheMissilesFirstVictimTakesTheMultiplier(bool sampleDisc)
    {
        var e = new SkillEffectDef
        {
            Kind = SkillEffectKind.Projectile, DamageKind = DamageKind.Internal, Shape = SkillShape.Line,
            StatScale = 1, LineWidth = 2, Length = 15, TravelSpeed = 10, SampleMissileDisc = sampleDisc,
            FirstTargetDamageMult = 1.5, IgnoreDodge = true
        };
        var skill = CombatTestKit.Skill("first_target", e);
        var (world, caster, targets) = CombatTestKit.Setup(skill);
        var hits = new Dictionary<string, double>();
        var steps = new Dictionary<string, int>();
        int step = 0;
        world.OnStrike += r => { step++; foreach (var h in r.Hits) { hits[h.VictimId] = h.Damage; steps[h.VictimId] = step; } };

        Assert.True(world.TryCast(caster, skill, targets[0], 4, 0, out var res, out _));
        foreach (var s in res!.ImmediateStrikes) foreach (var h in s.Hits) hits[h.VictimId] = h.Damage;
        for (int i = 0; i < 64; i++) world.Tick(1.0 / 32);

        Assert.Equal(new[] { "front", "front_far" }, hits.Keys.OrderBy(k => k).ToArray());
        Assert.Equal(hits["front_far"] * 1.5, hits["front"], 1);
    }
}
