using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;

namespace VLKT.Core.Tests;

/// <summary>Dựng caster + lưới hình nộm để test cơ chế kỹ năng.</summary>
public static class CombatTestKit
{
    /// <summary>Khử hệ số nền của nhân vật (gây 0,6, nhận 0,75) để test công thức riêng của từng chiêu. Hệ số nền có test ở GameDifficultyTests.</summary>
    public static readonly GameDifficulty Unscaled = new("test", "Test", 1 / GameDifficulty.HeroDealtBase, 1 / GameDifficulty.HeroTakenBase, 0);

    public static CombatEntity Caster(double x = 0, double z = 0, int team = 0) => new()
    {
        Id = "hero", Name = "hero", IsPlayer = true, Team = team, X = x, Z = z, Level = 100, ChuyenSinh = 4,
        SkillPoints = 999, CurrentHp = 100000, CurrentMp = 100000, FreeCasting = false,
        BaseStats = new CombatStats { MaxHp = 100000, MaxMp = 100000, NgoaiCong = 1000, NoiKich = 1000, BaoKich = 0, NeTranh = 0 }
    };

    public static CombatEntity Dummy(string id, double x, double z, int team = 1, double hp = 1_000_000) => new()
    {
        Id = id, Name = id, Team = team, X = x, Z = z, IsStaticDummy = true, CurrentHp = hp,
        BaseStats = new CombatStats { MaxHp = hp, NgoaiPhong = 0, NoiPhong = 0, NeTranh = 0, BaoKich = 0 }
    };

    /// <summary>Lưới: trước (+x), sau, hai bên (±z), xa.</summary>
    public static List<CombatEntity> Grid() => new()
    {
        Dummy("front", 4, 0), Dummy("front_far", 12, 0), Dummy("back", -4, 0),
        Dummy("left", 0, 4), Dummy("right", 0, -4), Dummy("diag", 4, 4), Dummy("far", 40, 0)
    };

    public static (CombatWorld world, CombatEntity hero, List<CombatEntity> dummies) Setup(SkillDefinition skill, int level = 1, int seed = 7)
    {
        var catalog = new Dictionary<string, SkillDefinition> { [skill.Id] = skill };
        var hero = Caster();
        hero.SkillLevels[skill.Id] = level;
        var dummies = Grid();
        var all = new List<CombatEntity> { hero };
        all.AddRange(dummies);
        var world = new CombatWorld(catalog, new Random(seed)) { EntitySource = () => all, Sink = { Difficulty = Unscaled } };
        world.Register(hero);
        foreach (var d in dummies) world.Register(d);
        return (world, hero, dummies);
    }

    public static SkillDefinition Skill(string id, params SkillEffectDef[] effects) => new()
    {
        Id = id, Name = id, Hotkey = "Q", Slot = 3, Cooldown = 5, ManaCost = 10, Range = 100, Effects = effects.ToList()
    };

    public static SkillEffectDef Dmg(SkillShape shape, double radius = 3, double scale = 1.0) => new()
    {
        Kind = SkillEffectKind.AoE, DamageKind = DamageKind.Internal, Shape = shape, Radius = radius, StatScale = scale, Length = 8, LineWidth = 2
    };

    public static HashSet<string> HitIds(SkillCastResult r) => r.ImmediateStrikes.SelectMany(s => s.Hits).Select(h => h.VictimId).ToHashSet();

    public static void Run(CombatWorld w, CombatEntity hero, IEnumerable<CombatEntity> others, double seconds, double dt = 0.05)
    {
        for (double t = 0; t < seconds; t += dt) { hero.Tick(dt); foreach (var o in others) o.Tick(dt); w.Tick(dt); }
    }
}
