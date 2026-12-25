using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

public class CombatMechanicsTests
{
    private static SkillCastResult Cast(CombatWorld w, CombatEntity hero, SkillDefinition sk, double tx, double tz, CombatEntity? target = null)
    {
        Assert.True(w.TryCast(hero, sk, target, tx, tz, out var r, out var err), err);
        return r!;
    }

    [Fact]
    public void TargetCircle_HitsOnlyVictimsAroundTargetPoint()
    {
        var sk = Skill("c", Dmg(SkillShape.TargetCircle, 4.5));
        var (w, hero, _) = Setup(sk);
        var hit = HitIds(Cast(w, hero, sk, 4, 0));
        Assert.Equal(new HashSet<string> { "front", "diag" }, hit);
        Assert.DoesNotContain("back", hit);
        Assert.DoesNotContain("far", hit);
        Assert.DoesNotContain("front_far", hit);
    }

    [Fact]
    public void SelfCircle_HitsAllAroundCasterNotFar()
    {
        var sk = Skill("s", Dmg(SkillShape.SelfCircle, 5));
        var (w, hero, _) = Setup(sk);
        var hit = HitIds(Cast(w, hero, sk, 4, 0));
        Assert.Contains("front", hit); Assert.Contains("back", hit); Assert.Contains("left", hit); Assert.Contains("right", hit);
        Assert.DoesNotContain("front_far", hit); Assert.DoesNotContain("far", hit);
    }

    [Fact]
    public void Cone_HitsFrontOnly()
    {
        var e = Dmg(SkillShape.Cone); e.ConeAngleDeg = 90; e.Length = 8;
        var sk = Skill("cone", e);
        var (w, hero, _) = Setup(sk);
        var hit = HitIds(Cast(w, hero, sk, 4, 0));
        Assert.Contains("front", hit);
        Assert.DoesNotContain("back", hit); Assert.DoesNotContain("left", hit); Assert.DoesNotContain("front_far", hit);
    }

    [Fact]
    public void Line_HitsAlongDirectionWithinWidthAndLength()
    {
        var e = Dmg(SkillShape.Line); e.Length = 14; e.LineWidth = 2;
        var sk = Skill("line", e);
        var (w, hero, _) = Setup(sk);
        var hit = HitIds(Cast(w, hero, sk, 4, 0));
        Assert.Contains("front", hit); Assert.Contains("front_far", hit);
        Assert.DoesNotContain("diag", hit); Assert.DoesNotContain("back", hit); Assert.DoesNotContain("far", hit);
    }

    [Fact]
    public void Single_HitsOnlyTarget()
    {
        var e = Dmg(SkillShape.Single);
        var sk = Skill("one", e);
        var (w, hero, dummies) = Setup(sk);
        var hit = HitIds(Cast(w, hero, sk, 4, 0, dummies[0]));
        Assert.Equal(new HashSet<string> { "front" }, hit);
    }

    [Fact]
    public void MultiHit_ProducesOneStrikeWithRepeatedEntries()
    {
        var e = Dmg(SkillShape.SelfCircle, 5); e.Hits = 3;
        var sk = Skill("multi", e);
        var (w, hero, _) = Setup(sk);
        var r = Cast(w, hero, sk, 4, 0);
        Assert.Single(r.ImmediateStrikes);
        Assert.Equal(3, r.ImmediateStrikes[0].Hits.Count(h => h.VictimId == "front"));
    }

    [Fact]
    public void Waves_ArriveOverTimeViaTick()
    {
        var e = Dmg(SkillShape.TargetCircle, 3); e.Waves = 4; e.WaveInterval = 0.5;
        var sk = Skill("waves", e);
        var (w, hero, dummies) = Setup(sk);
        var strikes = new List<StrikeRecord>();
        w.OnStrike += strikes.Add;
        var r = Cast(w, hero, sk, 4, 0);
        Assert.Single(r.ImmediateStrikes);
        Assert.Equal(3, r.ScheduledStrikes);
        Run(w, hero, dummies, 0.6);
        Assert.Equal(2, strikes.Count);
        Run(w, hero, dummies, 2.0);
        Assert.Equal(4, strikes.Count);
        Assert.Equal(new[] { 0, 1, 2, 3 }, strikes.Select(s => s.Wave));
    }

    [Fact]
    public void Delay_DefersFirstStrike()
    {
        var e = Dmg(SkillShape.TargetCircle, 3); e.Delay = 0.5;
        var sk = Skill("delay", e);
        var (w, hero, dummies) = Setup(sk);
        var r = Cast(w, hero, sk, 4, 0);
        Assert.Empty(r.ImmediateStrikes);
        double before = dummies[0].CurrentHp;
        Run(w, hero, dummies, 0.4);
        Assert.Equal(before, dummies[0].CurrentHp);
        Run(w, hero, dummies, 0.3);
        Assert.True(dummies[0].CurrentHp < before);
    }

    [Fact]
    public void ScatterWaves_FallWithinScatterRadius()
    {
        var e = Dmg(SkillShape.TargetCircle, 2); e.Waves = 9; e.ScatterRadius = 5;
        var sk = Skill("scatter", e);
        var (w, hero, dummies) = Setup(sk);
        var strikes = new List<StrikeRecord>(); w.OnStrike += strikes.Add;
        Cast(w, hero, sk, 10, 0);
        Run(w, hero, dummies, 0.1);
        Assert.Equal(9, strikes.Count);
        Assert.All(strikes, s => Assert.True(double.Hypot(s.X - 10, s.Z) <= 5.0001));
        Assert.True(strikes.Select(s => (s.X, s.Z)).Distinct().Count() > 1);
    }

    [Fact]
    public void Passive_CannotBeCast_AndRaisesStats()
    {
        var sk = Skill("pas");
        sk.IsPassive = true;
        sk.PassiveMods.Add(new PassiveModDef { Stat = StatKey.MaxHp, Base = 100, PerLevel = 50 });
        var (w, hero, _) = Setup(sk, level: 3);
        double before = new CombatEntity { BaseStats = hero.BaseStats, IsPlayer = hero.IsPlayer }.GetEffectiveStats().MaxHp;
        Assert.False(w.TryCast(hero, sk, null, 1, 0, out _, out var err));
        Assert.Contains("bị động", err);
        Assert.Equal(before + 250, hero.GetEffectiveStats().MaxHp);
    }

    [Fact]
    public void TagBonusPassive_MultipliesTaggedSkillDamage()
    {
        var atk = Skill("loi", Dmg(SkillShape.Single)); atk.Tags.Add("loi");
        var pas = Skill("te"); pas.IsPassive = true; pas.TagDamageBonus = new TagDamageBonusDef { Tag = "loi", Base = 0.15, PerLevel = 0.02 };
        var catalog = new Dictionary<string, SkillDefinition> { [atk.Id] = atk, [pas.Id] = pas };
        var hero = Caster(); hero.SkillLevels[atk.Id] = 1; hero.SkillLevels[pas.Id] = 1;
        var d1 = Dummy("d1", 3, 0); var d2 = Dummy("d2", 3, 0);
        var world = new CombatWorld(catalog, new Random(1)) { EntitySource = () => new[] { hero, d1, d2 }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        Assert.True(world.TryCast(hero, atk, d1, 3, 0, out var r1, out _));
        double withBonus = 1_000_000 - d1.CurrentHp;
        hero.SkillLevels[pas.Id] = 0; hero.SkillCooldowns.Clear();
        Assert.True(world.TryCast(hero, atk, d2, 3, 0, out _, out _));
        double without = 1_000_000 - d2.CurrentHp;
        Assert.Equal(1.17, withBonus / without, 3);
    }

    [Fact]
    public void Cooldown_FollowsSkillData_NotFixed180()
    {
        var sk = Skill("tp", Dmg(SkillShape.SelfCircle, 5)); sk.IsTranPhai = true; sk.Cooldown = 120;
        var (w, hero, _) = Setup(sk);
        Cast(w, hero, sk, 4, 0);
        Assert.Equal(120, hero.SkillCooldowns[sk.Id]);
        sk.Cooldown = 7; hero.SkillCooldowns.Clear();
        Cast(w, hero, sk, 4, 0);
        Assert.Equal(7, hero.SkillCooldowns[sk.Id]);
    }

    [Fact]
    public void Mana_ScalesPerLevel()
    {
        var sk = Skill("m", Dmg(SkillShape.SelfCircle, 5)); sk.ManaCost = 30; sk.ManaCostPerLevel = 10;
        var (w, hero, _) = Setup(sk, level: 3);
        double mp = hero.CurrentMp;
        Cast(w, hero, sk, 4, 0);
        Assert.Equal(mp - 50, hero.CurrentMp);
    }

    [Fact]
    public void Proc_StunAndMultiplier_Apply()
    {
        var e = Dmg(SkillShape.Single);
        e.Procs.Add(new ProcDef { Name = "p", ChanceBase = 100, DamageMultiplier = 1.7, StunSeconds = 1 });
        var sk = Skill("proc", e);
        var (w, hero, dummies) = Setup(sk);
        Cast(w, hero, sk, 4, 0, dummies[0]);
        Assert.False(dummies[0].Buffs.CanAttack);
        double plain = 1_000_000 - dummies[0].CurrentHp;
        var e2 = Dmg(SkillShape.Single); var sk2 = Skill("plain", e2);
        var (w2, hero2, d2) = Setup(sk2);
        Cast(w2, hero2, sk2, 4, 0, d2[0]);
        Assert.Equal(1.7, plain / (1_000_000 - d2[0].CurrentHp), 3);
    }

    [Fact]
    public void Dash_DamagesAlongPathAndStopsAtDistance()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Dash, DashDistance = 10, DashDamages = true, LineWidth = 2, DamageKind = DamageKind.Physical, StatScale = 1, TargetTeam = TargetTeam.Enemy };
        var sk = Skill("dash", e);
        var (w, hero, _) = Setup(sk);
        var r = Cast(w, hero, sk, 30, 0);
        Assert.Equal(10, hero.X, 3);
        var hit = HitIds(r);
        Assert.Contains("front", hit); Assert.DoesNotContain("front_far", hit); Assert.DoesNotContain("back", hit);
    }

    [Fact]
    public void Dash_WithoutDamage_DoesNotHurtAnyone()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Dash, DashDistance = 8, DashDamages = false };
        var sk = Skill("kc", e);
        var (w, hero, dummies) = Setup(sk);
        var r = Cast(w, hero, sk, 20, 0);
        Assert.Empty(r.ImmediateStrikes);
        Assert.All(dummies, d => Assert.Equal(1_000_000, d.CurrentHp));
        Assert.True(r.Dashed);
    }

    [Fact]
    public void Heal_RestoresAlliesInRadius()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Heal, Shape = SkillShape.SelfCircle, TargetTeam = TargetTeam.Ally, Radius = 6, FlatBase = 500 };
        var sk = Skill("heal", e);
        var (w, hero, _) = Setup(sk);
        var ally = Dummy("ally", 3, 0, team: 0, hp: 5000); ally.CurrentHp = 1000;
        var far = Dummy("allyfar", 30, 0, team: 0, hp: 5000); far.CurrentHp = 1000;
        var all = w.EntitySource().Concat(new[] { ally, far }).ToList();
        w.EntitySource = () => all;
        hero.CurrentHp = 50000;
        var r = Cast(w, hero, sk, 0, 0);
        Assert.Equal(1500, ally.CurrentHp);
        Assert.Equal(1000, far.CurrentHp);
        Assert.Contains(r.Heals, h => h.EntityId == "ally");
    }

    [Fact]
    public void Debuff_AppliedToEnemiesInShape_AndTicksDamage()
    {
        var poison = new BuffDefinition { Id = "poison", IsDebuff = true, Duration = 3, TickInterval = 1, TickDamage = 100 };
        var e = new SkillEffectDef { Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.TargetCircle, Radius = 3, TargetTeam = TargetTeam.Enemy, Buff = poison };
        var sk = Skill("deb", e);
        var (w, hero, dummies) = Setup(sk);
        var r = Cast(w, hero, sk, 4, 0);
        Assert.Contains(r.Buffs, b => b.EntityId == "front");
        Assert.Empty(dummies[2].Buffs.ActiveBuffs);
        Run(w, hero, dummies, 3.2);
        Assert.Equal(1_000_000 - 300, dummies[0].CurrentHp, 3);
        Assert.Empty(dummies[0].Buffs.ActiveBuffs);
    }

    [Fact]
    public void Trap_TriggersWhenEnemyEntersRadius_AndExpiresOtherwise()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Trap, DamageKind = DamageKind.Physical, Shape = SkillShape.TargetCircle, Radius = 3, StatScale = 1, Trap = new TrapDef { Lifetime = 5, TriggerRadius = 2 } };
        var sk = Skill("trap", e);
        var (w, hero, dummies) = Setup(sk);
        var events = new List<string>(); w.OnTrap += (r, k) => events.Add(k);
        var r = Cast(w, hero, sk, 20, 20);
        Assert.Single(r.Traps);
        Run(w, hero, dummies, 1.0);
        Assert.Single(w.Traps);
        var victim = Dummy("walker", 20, 20);
        var list = w.EntitySource().Append(victim).ToList(); w.EntitySource = () => list;
        Run(w, hero, list, 0.2);
        Assert.Empty(w.Traps);
        Assert.Contains("triggered", events);
        Assert.True(victim.CurrentHp < 1_000_000);
        // bẫy khác hết hạn
        list.Remove(victim);
        hero.SkillCooldowns.Clear();
        Cast(w, hero, sk, 50, 50);
        Run(w, hero, list, 5.5);
        Assert.Contains("expired", events);
    }

    [Fact]
    public void ClearTraps_RemovesOwnTrapsOnly()
    {
        var trap = new SkillEffectDef { Kind = SkillEffectKind.Trap, Trap = new TrapDef { Lifetime = 60, TriggerRadius = 1 } };
        var clear = new SkillEffectDef { Kind = SkillEffectKind.ClearTraps, Radius = 5 };
        var sk = Skill("trap", trap); var sk2 = Skill("clear", clear);
        var (w, hero, _) = Setup(sk);
        hero.SkillLevels[sk2.Id] = 1;
        Cast(w, hero, sk, 30, 30);
        Assert.Single(w.Traps);
        Cast(w, hero, sk2, 30, 30);
        Assert.Empty(w.Traps);
    }

    [Fact]
    public void Summon_SpawnsAlliedEntitiesThatExpire()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Summon, Summon = new SummonDef { UnitId = "n0zz", Count = 2, Lifetime = 3 } };
        var sk = Skill("sum", e);
        var (w, hero, dummies) = Setup(sk);
        var r = Cast(w, hero, sk, 5, 5);
        Assert.Equal(2, r.Summons.Count);
        Assert.Equal(2, w.Summons.Count);
        Assert.All(w.Summons, s => { Assert.Equal(hero.Team, s.Team); Assert.Equal("hero", s.OwnerId); });
        Run(w, hero, dummies, 3.2);
        Assert.Empty(w.Summons);
    }

    [Fact]
    public void Kills_ByDelayedWave_CreditCaster_ThroughSink()
    {
        var e = Dmg(SkillShape.TargetCircle, 3, scale: 50); e.Waves = 2; e.WaveInterval = 0.5;
        var sk = Skill("kill", e);
        var (w, hero, dummies) = Setup(sk);
        var weak = Dummy("weak", 4, 0, hp: 1); weak.IsStaticDummy = false;
        var list = w.EntitySource().Append(weak).ToList(); w.EntitySource = () => list;
        var kills = new List<(string killer, string victim)>();
        w.Sink.OnKilled += (k, v, s) => kills.Add((k!.Id, v.Id));
        Cast(w, hero, sk, 4, 0);
        Assert.Contains(("hero", "weak"), kills);
    }

    [Fact]
    public void Kills_ByPoisonTick_CreditSourceOwner()
    {
        var poison = new BuffDefinition { Id = "p", IsDebuff = true, Duration = 5, TickInterval = 1, TickDamage = 100 };
        var e = new SkillEffectDef { Kind = SkillEffectKind.ApplyBuff, Shape = SkillShape.TargetCircle, Radius = 3, Buff = poison };
        var sk = Skill("pois", e);
        var (w, hero, _) = Setup(sk);
        var weak = Dummy("weak", 4, 0, hp: 150);
        var list = w.EntitySource().Append(weak).ToList(); w.EntitySource = () => list;
        var kills = new List<(string killer, string victim)>();
        w.Sink.OnKilled += (k, v, s) => kills.Add((k!.Id, v.Id));
        Cast(w, hero, sk, 4, 0);
        Run(w, hero, list, 2.5);
        Assert.Contains(("hero", "weak"), kills);
    }

    [Fact]
    public void Kills_ByTrap_CreditOwner()
    {
        var e = new SkillEffectDef { Kind = SkillEffectKind.Trap, DamageKind = DamageKind.Physical, Shape = SkillShape.TargetCircle, Radius = 3, StatScale = 5, Trap = new TrapDef { Lifetime = 60, TriggerRadius = 2 } };
        var sk = Skill("trap", e);
        var (w, hero, _) = Setup(sk);
        var weak = Dummy("weak", 30, 30, hp: 10);
        var list = w.EntitySource().Append(weak).ToList(); w.EntitySource = () => list;
        var kills = new List<string>();
        w.Sink.OnKilled += (k, v, s) => kills.Add(k!.Id + ">" + v.Id);
        Cast(w, hero, sk, 30, 30);
        Run(w, hero, list, 0.2);
        Assert.Contains("hero>weak", kills);
    }

    [Fact]
    public void Learning_RequiresLevelChuyenSinhAndPrereq()
    {
        var a = Skill("a"); a.SkillPointCost = 2;
        var b = Skill("b"); b.PrereqSkillId = "a"; b.PrereqLevel = 3; b.RequiredLevelBase = 40; b.RequiredLevelStep = 5; b.RequiredChuyenSinh = 1; b.SkillPointCost = 4;
        var hero = new CombatEntity { SkillPoints = 100, Level = 30 };
        Assert.True(hero.TryLearnSkill(a, out _)); Assert.Equal(98, hero.SkillPoints);
        hero.SkillLevels["a"] = 3;
        Assert.False(hero.TryLearnSkill(b, out var why1)); Assert.Contains("Chuyển Sinh", why1);
        hero.ChuyenSinh = 1;
        Assert.False(hero.TryLearnSkill(b, out var why2)); Assert.Contains("40", why2);
        hero.Level = 40;
        Assert.True(hero.TryLearnSkill(b, out _));
        Assert.False(hero.TryLearnSkill(b, out var why3)); Assert.Contains("45", why3);
    }
}
