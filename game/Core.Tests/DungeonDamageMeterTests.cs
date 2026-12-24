using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class DungeonDamageMeterTests
{
    private static readonly DamageTag Hit = new(DamageOrigin.Skill, "hoa", ElementMult: 1.25);

    [Fact]
    public void Dps_counts_fighting_time_and_skips_long_pauses()
    {
        var m = new DungeonDamageMeter();
        m.Record("a", "Ngọc", 100, Hit, 1000);
        m.Record("b", "Phong", 200, Hit, 1005);     // nghỉ đúng 5 giây vẫn tính
        m.Record("a", "Ngọc", 300, Hit, 1100);      // đi đường 95 giây, không tính
        m.Record("a", "Ngọc", 400, Hit, 1105);
        m.Join("c", "Lan");

        var s = m.Snapshot();

        Assert.Equal(10, s.Seconds);
        Assert.Equal(new[] { "Ngọc", "Phong", "Lan" }, s.Players.Select(p => p.Name));
        Assert.Equal(new[] { 80.0, 20, 0 }, s.Players.Select(s.DpsOf));
        Assert.Equal(.8, s.ShareOf(s.Players[0]), 9);
    }

    [Fact]
    public void Empty_run_has_no_damage() => Assert.Equal(0, new DungeonDamageMeter().Snapshot().TotalDamage);
}
