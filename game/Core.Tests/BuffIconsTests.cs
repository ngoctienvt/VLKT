using Xunit;
namespace VLKT.Core.Tests;

public class BuffIconsTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void SkillBuffsResolveToTheirSkillIcon()
    {
        var icons = new BuffIcons(Db);
        var sk = Db.Skills["cai_bang_05"];
        Assert.False(string.IsNullOrEmpty(sk.IconPath));
        Assert.Equal(sk.IconPath, icons.For("ne_thu_cong"));
        Assert.Equal(Db.Skills["con_lon_06"].IconPath, icons.For("buff_con_lon_ngu_phong"));
        Assert.Null(icons.For("khong_co_buff_nay"));
        Assert.Equal("ui/x.png", icons.For(new BuffDefinition { Id = "ne_thu_cong", IconPath = "ui/x.png" }));
    }

    [Fact]
    public void EverySectSkillBuffHasAnIconAndBossControlsGetGenericArt()
    {
        var icons = new BuffIcons(Db);
        var sect = Db.Skills.Values.Where(s => !string.IsNullOrEmpty(s.IconPath)).SelectMany(s => BuffIcons.FindBuffs(s)).Select(b => b.Id).Distinct().ToList();
        Assert.True(sect.Count >= 150, $"{sect.Count}");
        Assert.All(sect, id => Assert.NotNull(icons.For(id)));
        Assert.Equal("icons/PASBTNBash.png", icons.For(new BuffDefinition { Id = "stun_boss_zmQ", IsDebuff = true, Control = ControlStatus.Stun }));
        Assert.Equal("icons/BTNEnsnare.png", BuffIcons.Generic(new BuffDefinition { Control = ControlStatus.Root }));
        Assert.Equal("icons/BTNShadowStrike.png", BuffIcons.Generic(new BuffDefinition { IsDebuff = true, TickDamage = 5 }));
        Assert.Equal("icons/BTNInnerFireOn.png", BuffIcons.Generic(new BuffDefinition()));
    }
}
