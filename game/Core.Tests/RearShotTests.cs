using System.Collections.Generic;
using System.IO;
using System.Linq;
using VLKT.Core.AutoPlay;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Hồi Long Tiễn (zEq/uZ03i): quay đầu, bắn ra sau lưng ở nhịp 11, rồi quay lại hướng cũ.</summary>
public class RearShotTests
{
    private const double Tick = 0.03125;
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private static SkillDefinition Skill => Db.Skills["duong_gia_ck_04"];

    private static (CombatWorld World, CombatEntity Hero, CombatEntity[] Mobs, HashSet<string> Hit) Arena(params (string Id, double X, double Z)[] mobs)
    {
        var hero = CombatTestKit.Caster();
        hero.SectId = "duong_gia"; hero.Branch = Skill.Branch;
        hero.CurrentMp = 1e6; hero.FreeCasting = true; hero.BaseStats.IsMounted = true;
        hero.SkillCatalog = Db.Skills; hero.SkillLevels[Skill.Id] = 1;
        var foes = mobs.Select(m => CombatTestKit.Dummy(m.Id, m.X, m.Z)).ToArray();
        var world = new CombatWorld(Db.Skills, new System.Random(7)) { EntitySource = () => foes.Prepend(hero) };
        foreach (var e in foes.Prepend(hero)) world.Register(e);
        var hit = new HashSet<string>();
        world.OnStrike += s => { foreach (var h in s.Hits) hit.Add(h.VictimId); };
        return (world, hero, foes, hit);
    }

    private static double Norm(double deg) => (deg % 360 + 360) % 360;

    [Fact]
    public void WithoutTargetTheArrowLeavesBehindTheFacing()
    {
        var (w, hero, mobs, hit) = Arena(("truoc", 8, 0), ("sau", -8, 0));
        Assert.True(w.TryCast(hero, Skill, null, 5, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, mobs, 2, Tick);
        Assert.Equal(new[] { "sau" }, hit);
    }

    [Fact]
    public void WithTargetTheHeroTurnsItsBackAndHits()
    {
        var (w, hero, mobs, hit) = Arena(("truoc", 0, 8), ("sau", 0, -8));
        Assert.True(w.TryCast(hero, Skill, mobs[0], 0, 8, out _, out var err), err);
        CombatTestKit.Run(w, hero, mobs, 2, Tick);
        Assert.Equal(new[] { "truoc" }, hit);
    }

    [Fact]
    public void FacingTurnsHalfwayThenReturnsAtTheEleventhTick()
    {
        var (w, hero, _, _) = Arena();
        Assert.True(w.TryCast(hero, Skill, null, 0, -5, out _, out var err), err);
        Assert.Equal(270, Norm(hero.FacingDeg), 6);
        for (int i = 0; i < 10; i++) w.Tick(Tick);
        Assert.Equal(270, Norm(hero.FacingDeg), 6);
        w.Tick(Tick);
        Assert.Equal(90, Norm(hero.FacingDeg), 6);
    }

    [Fact]
    public void ANewFacingIsNotOverwritten()
    {
        var (w, hero, _, _) = Arena();
        Assert.True(w.TryCast(hero, Skill, null, 0, -5, out _, out var err), err);
        w.Tick(Tick);
        hero.FaceTowards(5, 0);
        for (int i = 0; i < 20; i++) w.Tick(Tick);
        Assert.Equal(0, Norm(hero.FacingDeg), 6);
    }

    [Fact]
    public void AutoCastHitsTheWholeGroupInFront()
    {
        // Ba con nép một bên mục tiêu: auto phải ngắm lệch, tức gửi lệnh không kèm mục tiêu.
        var (w, hero, mobs, hit) = Arena(("m", 8, 0), ("a", 8, 3), ("b", 8.5, 3), ("c", 7.5, 3));
        var infos = mobs.Select(m => new AutoEntityInfo(m.Id, m.Id, 1, 0, 1, 1, false, false, true, m.X, m.Z)).ToList();
        var snap = new AutoPlaySnapshot
        {
            Self = new AutoSelfState { Id = "me", CurrentMp = 1000, SkillLevels = hero.SkillLevels },
            BranchSkills = new[] { Skill }, NearbyEnemies = infos
        };
        var intent = AoeHitPredictor.Cast(Skill, snap, infos[0], "thử");
        var target = mobs.FirstOrDefault(m => m.Id == intent.TargetId);
        Assert.True(w.TryCast(hero, Skill, target, intent.TargetX, intent.TargetZ, out _, out var err), err);
        CombatTestKit.Run(w, hero, mobs, 2, Tick);
        Assert.Equal("", intent.TargetId);
        Assert.True(intent.TargetX < 0);
        Assert.Superset(new HashSet<string> { "a", "b", "c" }, hit);
    }

    [Fact]
    public void OppositeAndAheadPointsUseTheMapAngle()
    {
        Assert.Equal((-100, 0), RearShotRules.Opposite(0, 0, 4, 0));
        var (x, z) = RearShotRules.Ahead(1, 1, 90);
        Assert.Equal(1, x, 6);
        Assert.Equal(-99, z, 6);
    }
}
