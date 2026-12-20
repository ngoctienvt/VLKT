using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

/// <summary>Gồng (follow-through của ability Channel) và cách chọn mục tiêu theo map gốc.</summary>
public sealed class ChannelCastTests
{
    private static SkillDefinition Gated(double seconds) =>
        WithCast(Skill("gated", Dmg(SkillShape.TargetCircle, 2)),
            new SkillCastSpec { Targeting = SkillTargeting.Point, PointRange = 9.375, ChannelSeconds = seconds, Gated = true, Anim = "Spell Six", AnimSpeed = 1.2 });

    private static SkillDefinition WithCast(SkillDefinition s, SkillCastSpec c) { s.Cast = c; return s; }

    private static List<StrikeRecord> Strikes(CombatWorld w)
    {
        var list = new List<StrikeRecord>();
        w.OnStrike += list.Add;
        return list;
    }

    [Fact]
    public void GatedSkillReleasesOnlyAfterTheFullChannel()
    {
        var skill = Gated(3);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
        Assert.True(w.IsChanneling(hero));
        Assert.Equal("Clip:Spell Six*1.2", hero.AnimState);

        Run(w, hero, d, 2.9);
        Assert.Empty(strikes);
        Run(w, hero, d, 0.2);
        Assert.Contains(strikes.SelectMany(s => s.Hits), h => h.VictimId == "front");
        Assert.False(w.IsChanneling(hero));
    }

    [Fact]
    public void InterruptingAGatedChannelCancelsTheSkill()
    {
        var skill = Gated(3);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        var phases = new List<string>();
        w.OnChannel += c => phases.Add(c.Phase);
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
        Run(w, hero, d, 1.0);
        Assert.True(w.InterruptChannel(hero));
        Run(w, hero, d, 3.0);

        Assert.Empty(strikes);
        Assert.Equal(new[] { "start", "interrupt" }, phases);
        Assert.Equal("Stand", hero.AnimState);
    }

    [Fact]
    public void ControlEffectsInterruptTheChannel()
    {
        var skill = Gated(3);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out _, out _));
        hero.Buffs.Apply(new BuffDefinition { Id = "stun", Duration = 2, Control = ControlStatus.Stun }, "x");
        Run(w, hero, d, 4);
        Assert.Empty(strikes);
        Assert.False(w.IsChanneling(hero));
    }

    [Fact]
    public void UngatedChannelStrikesImmediatelyAndHoldsThePose()
    {
        var skill = WithCast(Skill("w", Dmg(SkillShape.TargetCircle, 2)),
            new SkillCastSpec { Targeting = SkillTargeting.Point, PointRange = 9.375, ChannelSeconds = 0.6, Anim = "Spell Three", AnimSpeed = 1.5 });
        var (w, hero, d) = Setup(skill);
        Assert.True(w.TryCast(hero, skill, null, 4, 0, out var res, out _));
        Assert.Contains("front", HitIds(res!));
        Assert.True(w.IsChanneling(hero));
        Run(w, hero, d, 0.7);
        Assert.False(w.IsChanneling(hero));
    }

    [Fact]
    public void PointTargetIsPulledBackToTheMouseRadius()
    {
        var skill = Gated(1);
        var (w, hero, _) = Setup(skill);
        Assert.True(w.TryCast(hero, skill, null, 40, 0, out var res, out _));
        Assert.Equal(9.375, res!.TargetX, 3);
        Assert.Equal(0, res.TargetZ, 3);
    }

    [Fact]
    public void SelfSkillsIgnoreTheMouseAndUnitSkillsNeedATarget()
    {
        var self = WithCast(Skill("self", Dmg(SkillShape.SelfCircle, 2)), new SkillCastSpec { Targeting = SkillTargeting.Self });
        var (w, hero, d) = Setup(self);
        Assert.True(w.TryCast(hero, self, null, 30, 30, out var res, out _));
        Assert.Equal(hero.X, res!.TargetX);

        var unit = WithCast(Skill("unit", Dmg(SkillShape.TargetCircle, 1)), new SkillCastSpec { Targeting = SkillTargeting.Unit });
        var (w2, hero2, d2) = Setup(unit);
        Assert.False(w2.TryCast(hero2, unit, null, 4, 0, out _, out var err));
        Assert.Contains("mục tiêu", err);
        Assert.True(w2.TryCast(hero2, unit, d2.First(x => x.Id == "front"), 0, 0, out var r2, out _));
        Assert.Contains("front", HitIds(r2!));
    }

    [Fact]
    public void FormLocksOtherSkillsSpeedsUpAndEndsOnTime()
    {
        var form = WithCast(Skill("form", Dmg(SkillShape.SelfCircle, 2)), new SkillCastSpec
        {
            Targeting = SkillTargeting.Self, ChannelSeconds = 1, FormSeconds = 10, FlyHeight = 3.5,
            FormAnim = "Stand Walk Alternate", FormMoveSpeed = 300, FormLocksSkills = true, FormDamageImmunity = 1
        });
        var other = Skill("other", Dmg(SkillShape.SelfCircle, 2));
        var (w, hero, d) = Setup(form);
        hero.SkillLevels["other"] = 1;
        var phases = new List<string>();
        w.OnChannel += c => phases.Add(c.Phase);
        double baseSpeed = hero.GetEffectiveStats().TocChay;

        Assert.True(w.TryCast(hero, form, null, 0, 0, out _, out _));
        Assert.Equal(form, w.FormOf(hero));
        Assert.Equal(baseSpeed + 300, hero.GetEffectiveStats().TocChay);
        Assert.Equal(1, hero.GetEffectiveStats().MienDichPct);
        Run(w, hero, d, 2);
        Assert.False(w.IsChanneling(hero));
        Assert.False(w.TryCast(hero, other, null, 0, 0, out _, out var err));
        Assert.Contains("form", err);

        Run(w, hero, d, 8.5);
        Assert.Null(w.FormOf(hero));
        Assert.Contains("formend", phases);
        Assert.True(w.TryCast(hero, other, null, 0, 0, out _, out _));
    }

    [Fact]
    public void FollowCasterWavesMoveWithTheHeroAndCapTargets()
    {
        var aoe = Dmg(SkillShape.SelfCircle, 2);
        aoe.Waves = 2; aoe.WaveInterval = 1; aoe.FollowCaster = true; aoe.MaxTargets = 1;
        var skill = Skill("follow", aoe);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out _));
        hero.X += 50;
        Run(w, hero, d, 1.5);
        Assert.Equal(2, strikes.Count);
        Assert.True(strikes[0].Hits.Count <= 1);
        Assert.Equal(hero.X, strikes[1].X);
        Assert.Empty(strikes[1].Hits);
    }

    [Fact]
    public void FollowCasterPulseCentersUseCasterPositionAtEachDueTime()
    {
        var aoe = Dmg(SkillShape.SelfCircle, 1);
        aoe.Waves = 2; aoe.Delay = 0.1; aoe.WaveInterval = 1; aoe.FollowCaster = true;
        var skill = Skill("follow_pulse", aoe);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out _));
        Run(w, hero, d, 0.2);
        hero.X = 10;
        Run(w, hero, d, 1.0);
        Assert.Equal(2, strikes.Count);
        Assert.Equal(0, strikes[0].X, 6);
        Assert.Equal(10, strikes[1].X, 6);
    }

    [Fact]
    public void FollowCasterDualPulseEffectsKeepIndependentCadence()
    {
        var near = Dmg(SkillShape.SelfCircle, 300d / 64);
        near.Waves = 2; near.Delay = 1; near.WaveInterval = 1; near.FollowCaster = true;
        var far = Dmg(SkillShape.SelfCircle, 750d / 64);
        far.Waves = 3; far.Delay = .5; far.WaveInterval = 1; far.FollowCaster = true;
        var skill = Skill("dual_pulse", near, far);
        var (w, hero, d) = Setup(skill);
        var strikes = Strikes(w);
        Assert.True(w.TryCast(hero, skill, null, 0, 0, out _, out _));
        w.Tick(.5);
        Assert.Single(strikes);
        hero.X = 10;
        w.Tick(.5);
        Assert.Equal(2, strikes.Count);
        w.Tick(.5);
        Assert.Equal(3, strikes.Count);
        Assert.Equal(10, strikes[^1].X, 6);
    }

    [Fact]
    public void ChannelEventsRoundTripForClients()
    {
        var dto = CombatNetEvents.ToDto(new ChannelRecord(7, "hero", "con_lon_10", "start", 3, 3));
        var back = CombatNetEvents.Deserialize<ChannelEventDto>(CombatNetEvents.Serialize(dto));
        Assert.Equal(dto, back);
    }
}
