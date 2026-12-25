using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

/// <summary>Mọi nguồn trừ máu phải báo đúng số máu mất, đúng chủ và đúng nhãn.</summary>
public class DamageReportSourceTests
{
    private static (CombatWorld w, CombatEntity hero, CombatEntity boss, List<DamageReport> seen) World(SkillDefinition skill, double hp = 1_000_000)
    {
        var (w, hero, dummies) = Setup(skill);
        var boss = dummies[0];
        boss.IsBoss = true;
        boss.BaseStats.MaxHp = boss.CurrentHp = hp;
        var seen = new List<DamageReport>();
        w.Sink.OnReported += r => { if (r.Victim == boss) seen.Add(r); };
        return (w, hero, boss, seen);
    }

    private static void Cast(CombatWorld w, CombatEntity hero, SkillDefinition skill, CombatEntity boss) =>
        Assert.True(w.TryCast(hero, skill, boss, boss.X, boss.Z, out _, out var err), err);

    [Theory]
    [InlineData(ElementType.Kim, ElementType.Moc, 1.25, ElementRelation.Advantage)]
    [InlineData(ElementType.Moc, ElementType.Kim, 0.75, ElementRelation.Disadvantage)]
    [InlineData(ElementType.Kim, ElementType.VoHe, 1.15, ElementRelation.Advantage)]
    [InlineData(ElementType.VoHe, ElementType.Kim, 0.80, ElementRelation.Disadvantage)]
    [InlineData(ElementType.Kim, ElementType.Kim, 1.0, ElementRelation.Neutral)]
    public void Skill_hit_reports_the_multiplier_that_was_applied(ElementType atk, ElementType def, double mult, ElementRelation relation)
    {
        var skill = Skill("chieu", Dmg(SkillShape.Single));
        var (w, hero, boss, seen) = World(skill);
        hero.BaseStats.Element = atk;
        boss.BaseStats.Element = def;

        Cast(w, hero, skill, boss);

        var r = Assert.Single(seen);
        Assert.Same(hero, r.Credited);
        Assert.Equal(new DamageTag(DamageOrigin.Skill, "chieu", ElementMult: mult), r.Tag);
        Assert.Equal(relation, DamageTag.RelationOf(r.Tag.ElementMult));
        Assert.Equal(1_000_000 - boss.CurrentHp, r.HpLost, 6);
    }

    [Theory]
    [InlineData(DamageKind.Poison, false)]
    [InlineData(DamageKind.Internal, true)]
    public void Poison_and_light_hits_have_no_element(DamageKind kind, bool quang)
    {
        var eff = Dmg(SkillShape.Single);
        eff.DamageKind = kind; eff.Quang = quang; eff.FlatBase = 100;
        var skill = Skill("chieu", eff);
        var (w, hero, boss, seen) = World(skill);

        Cast(w, hero, skill, boss);

        Assert.Null(Assert.Single(seen).Tag.ElementMult);
    }

    [Fact]
    public void Killing_blow_reports_only_the_hp_that_was_left_and_before_the_kill()
    {
        var (w, hero, boss, seen) = World(Skill("chieu", Dmg(SkillShape.Single)), hp: 100);
        var order = new List<string>();
        w.Sink.OnReported += _ => order.Add("report");
        w.Sink.OnKilled += (_, _, _) => order.Add("kill");

        w.Sink.Apply(hero, boss, 500, "chieu");

        Assert.Equal(100, Assert.Single(seen).HpLost);
        Assert.Equal(new[] { "report", "kill" }, order);
    }

    [Fact]
    public void Report_alone_changes_nothing_and_never_kills()
    {
        var (w, hero, boss, seen) = World(Skill("chieu", Dmg(SkillShape.Single)));
        w.Sink.OnKilled += (_, _, _) => Assert.Fail("Report không được kích hoạt chết");
        w.Sink.OnDamaged += (_, _, _, _) => Assert.Fail("Report không được kích hoạt nhận đòn");

        w.Sink.Report(hero, boss, 50, new DamageTag(DamageOrigin.BasicAttack));
        w.Sink.Report(hero, boss, 0, new DamageTag(DamageOrigin.BasicAttack));

        Assert.Single(seen);
        Assert.Equal(1_000_000, boss.CurrentHp);
    }

    [Fact]
    public void Percent_hp_loss_is_reported_apart_from_the_hit()
    {
        var eff = Dmg(SkillShape.Single);
        eff.TargetHpLossPct = 0.10;
        var skill = Skill("chieu", eff);
        var (w, hero, boss, seen) = World(skill, hp: 100_000);

        Cast(w, hero, skill, boss);

        Assert.Equal(10_000, Assert.Single(seen, r => r.Tag.IsHpLoss).HpLost, 6);
        Assert.Equal(100_000 - boss.CurrentHp, seen.Sum(r => r.HpLost), 6);
    }

    [Fact]
    public void Two_skills_with_poison_each_get_their_own_ticks()
    {
        static SkillDefinition Venom(string id, double tick)
        {
            var eff = Dmg(SkillShape.Single);
            eff.Buff = new BuffDefinition { Id = "dot_" + id, Name = "Trúng độc", IsDebuff = true, Duration = 3, TickInterval = 1, TickDamage = tick };
            return Skill(id, eff);
        }
        var (a, b) = (Venom("mot", 100), Venom("hai", 7));
        var catalog = new Dictionary<string, SkillDefinition> { ["mot"] = a, ["hai"] = b };
        var hero = Caster();
        hero.SkillLevels["mot"] = hero.SkillLevels["hai"] = 1;
        var boss = Dummy("boss", 4, 0);
        var w = new CombatWorld(catalog, new Random(7)) { EntitySource = () => new[] { hero, boss }, Sink = { Difficulty = CombatTestKit.Unscaled } };
        w.Register(hero); w.Register(boss);
        var seen = new List<DamageReport>();
        w.Sink.OnReported += seen.Add;

        Cast(w, hero, a, boss);
        hero.ActionLockTimer = 0;
        Cast(w, hero, b, boss);
        Run(w, hero, new[] { boss }, 1.5);

        Assert.Equal(new DamageTag(DamageOrigin.Skill, "mot", IsDot: true), Assert.Single(seen, r => r.Tag.IsDot && r.HpLost == 100).Tag);
        Assert.Equal(new DamageTag(DamageOrigin.Skill, "hai", IsDot: true), Assert.Single(seen, r => r.Tag.IsDot && r.HpLost == 7).Tag);
        Assert.Equal(1_000_000 - boss.CurrentHp, seen.Sum(r => r.HpLost), 6);
    }

    [Fact]
    public void Poison_without_a_known_skill_falls_back_to_the_buff_name()
    {
        var (w, hero, boss, seen) = World(Skill("chieu", Dmg(SkillShape.Single)));
        boss.Buffs.Apply(new BuffDefinition { Id = "dot_la", Name = "Thi độc", Duration = 3, TickInterval = 1, TickDamage = 5 }, hero.Id);
        Run(w, hero, new[] { boss }, 1.2);
        Assert.Equal(new DamageTag(DamageOrigin.Skill, "dot_la", Name: "Thi độc", IsDot: true), Assert.Single(seen).Tag);
    }

    [Fact]
    public void Reflected_damage_goes_to_the_one_who_reflected()
    {
        var (w, hero, boss, seen) = World(Skill("chieu", Dmg(SkillShape.Single)));
        w.Sink.Apply(hero, boss, 40, "reflect");
        Assert.Equal(new DamageTag(DamageOrigin.Reflect), Assert.Single(seen).Tag);
    }

    [Fact]
    public void Zombie_bite_and_its_own_attack_and_poison_all_credit_the_owner()
    {
        var (w, hero, boss, seen) = World(Skill("chieu", Dmg(SkillShape.Single)));
        hero.SectId = "ngu_doc"; hero.Branch = "thi_hon";
        var type = CuongThiData.Types.First(t => CuongThiAttacks.ByUnit.TryGetValue(t.UnitId, out var v) && v.Any(x => x.PoisonTicks > 0 && x.PoisonChancePct >= 100));
        var pet = CuongThiRules.Build(type, hero, 1, "pet1");
        pet.X = boss.X - 1; pet.Z = boss.Z;
        w.Register(pet);
        w.Summons.Add(pet);

        var ai = new MobAiController { AttackRange = 3, AggroRange = 20 };
        for (int i = 0; i < 200 && !seen.Any(r => r.Tag.SkillId == ""); i++) { pet.Tick(0.05); ai.Update(pet, new List<CombatEntity> { boss }, 0.05, new Random(i)); }
        w.OnPetAttack(pet, boss);
        Run(w, hero, new[] { boss }, 3);

        Assert.All(seen, r => { Assert.Same(hero, r.Credited); Assert.Equal((DamageOrigin.Pet, type.UnitId), (r.Tag.Origin, r.Tag.PetUnit)); });
        Assert.Contains(seen, r => r.Tag is { SkillId: "", IsDot: false });
        Assert.Contains(seen, r => r.Tag is { SkillId: CombatWorld.PetAttackSkillId, IsDot: true });
        Assert.Equal(1_000_000 - boss.CurrentHp, seen.Sum(r => r.HpLost), 4);
    }
}
