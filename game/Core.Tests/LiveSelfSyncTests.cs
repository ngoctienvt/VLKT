using System.Text.Json;
using Xunit;
namespace VLKT.Core.Tests;

public class LiveSelfSyncTests
{
    [Fact]
    public void CooldownsBuffsAndVitalsReachMirrorThroughJson()
    {
        var host = new CombatEntity { Id = "h", IsPlayer = true, CurrentHp = 321, CurrentMp = 45, NoKhi = 2 };
        host.SkillCooldowns["tlvt_3"] = 7.5;
        var def = new BuffDefinition { Id = "jh_tome_9", Name = "Tu La Mật Tịch", Duration = 60 };
        def.Modifiers.Add(new StatModifier("jh_tome_9", StatKey.TocChay, 200));
        host.Buffs.Replace(def, host.Id);
        host.Tick(1);

        var json = JsonSerializer.Serialize(LiveSelfSync.Build(host));
        var mirror = new CombatEntity { Id = "m", IsPlayer = true };
        mirror.SkillCooldowns["old"] = 3;
        LiveSelfSync.Apply(mirror, JsonSerializer.Deserialize<LiveSelfDto>(json)!);

        Assert.Equal(new[] { "tlvt_3" }, mirror.SkillCooldowns.Keys);
        Assert.Equal(host.SkillCooldowns.GetValueOrDefault("tlvt_3"), mirror.SkillCooldowns["tlvt_3"], 9);
        var b = Assert.Single(mirror.Buffs.ActiveBuffs);
        Assert.Equal("Tu La Mật Tịch", b.Def.Name);
        Assert.Equal(59, b.Remaining, 9);
        Assert.Equal(200, mirror.GetEffectiveStats().TocChay - new CombatEntity { IsPlayer = true }.GetEffectiveStats().TocChay, 9);
        Assert.Equal(host.CurrentHp, mirror.CurrentHp);
        Assert.Equal(2, mirror.NoKhi);
    }
}
