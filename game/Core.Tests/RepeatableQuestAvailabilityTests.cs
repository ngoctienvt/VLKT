using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class RepeatableQuestAvailabilityTests
{
    private readonly CombatEntity _hero = new();
    private readonly ProgressionState _p = new();

    private bool Can(string key) => RepeatableQuestAvailability.CanTake(key, _hero, _p);

    [Fact]
    public void Da_tau_is_open_until_a_quest_is_taken()
    {
        Assert.True(Can("da_tau"));
        _p.Repeatable.DaTauSelector = 12;
        Assert.False(Can("da_tau"));
    }

    [Fact]
    public void Su_mon_needs_a_sect_and_no_running_quest()
    {
        _hero.SectId = "";
        Assert.False(Can("su_mon"));
        _hero.SectId = "duong_gia";
        Assert.True(Can("su_mon"));
        _p.Repeatable.SuMonMob = 26;
        Assert.False(Can("su_mon"));
    }

    [Fact]
    public void Guild_quest_needs_guild_level_four()
    {
        _p.HiepNghia = 15_999;
        Assert.False(Can("bang_hoi"));
        _p.HiepNghia = 16_000;
        Assert.True(Can("bang_hoi"));
        (_p.Repeatable.GuildItemSel, _p.Repeatable.GuildMobSel, _p.Repeatable.GuildDungeon) = (12, 26, 1);
        Assert.False(Can("bang_hoi"));
    }

    [Fact]
    public void Hiep_khach_hanh_lights_up_when_a_chest_is_waiting()
    {
        Assert.False(Can("hkh"));
        _p.HiepKhach.Points = 10_000;
        Assert.True(Can("hkh"));
        _p.HiepKhach.Claimed = 7;
        Assert.False(Can("hkh"));
    }
}
