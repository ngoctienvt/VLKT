using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>JASS zzP: cưỡi ngựa thì khoá chiêu môn phái, chỉ Dương Môn đánh được trên ngựa.</summary>
public class MountedCastTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    public static TheoryData<string> Sects() => new(Db.Skills.Values.Select(s => s.SectId).Where(s => s.Length > 0).Distinct());

    [Theory]
    [MemberData(nameof(Sects))]
    public void OnlyDuongGiaCastsWhileMounted(string sect)
    {
        foreach (var skill in Db.Skills.Values.Where(s => s.SectId == sect && !s.IsPassive))
        {
            Assert.Equal(sect != "duong_gia", ErrorOf(skill, mounted: true) == NgoaiHinhRules.BlocksSkillsMessage);
            Assert.NotEqual(NgoaiHinhRules.BlocksSkillsMessage, ErrorOf(skill, mounted: false));
        }
    }

    private static string ErrorOf(SkillDefinition skill, bool mounted)
    {
        var hero = new CombatEntity { Id = "p", Name = "p", IsPlayer = true, SectId = skill.SectId, BaseStats = new CombatStats { IsMounted = mounted } };
        hero.SkillLevels[skill.Id] = 1;
        new CombatWorld(Db.Skills, new System.Random(1)) { EntitySource = () => new[] { hero } }.TryCast(hero, skill, null, 1, 1, out _, out var error);
        return error;
    }
}
