using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class BossDamageMeterTests
{
    private static readonly DamageTag Fire = new(DamageOrigin.Skill, "hoa", ElementMult: 1.25);
    private static readonly DamageTag FireWeak = Fire with { ElementMult = 0.75 };
    private static readonly DamageTag Poison = new(DamageOrigin.Skill, "doc", IsDot: true);

    [Fact]
    public void Everyone_shares_the_fight_time_so_dps_and_share_are_comparable()
    {
        var m = new BossDamageMeter(1, "Boss", 100);
        m.Record("a", "Ngọc", 600, Fire);
        m.Record("b", "Phong", 400, Fire);

        var s = m.Snapshot(110);

        Assert.Equal(1000, s.TotalDamage);
        Assert.Equal(new[] { "Ngọc", "Phong" }, s.Players.Select(p => p.Name));
        Assert.Equal(60, s.DpsOf(s.Players[0]));
        Assert.Equal(40, s.DpsOf(s.Players[1]));
        Assert.Equal(0.6, s.ShareOf(s.Players[0]), 9);
    }

    [Fact]
    public void Damage_splits_by_element_relation_and_no_element_counts_as_neutral()
    {
        var m = new BossDamageMeter(1, "Boss", 0);
        m.Record("a", "A", 500, Fire);
        m.Record("a", "A", 300, Poison);
        m.Record("a", "A", 200, FireWeak);

        var p = m.Snapshot(1).Players.Single();

        Assert.Equal((500, 300, 200), (p.AdvantageDamage, p.NeutralDamage, p.DisadvantageDamage));
        Assert.Equal(3, p.Sources.Count);
    }

    [Fact]
    public void Same_source_adds_up_in_one_row()
    {
        var m = new BossDamageMeter(1, "Boss", 0);
        m.Record("a", "A", 10, Fire);
        m.Record("a", "A", 15, Fire);
        Assert.Equal(25, m.Snapshot(1).Players.Single().Sources.Single().Damage);
    }

    [Fact]
    public void Ended_meter_keeps_its_numbers()
    {
        var m = new BossDamageMeter(1, "Boss", 0);
        m.Record("a", "A", 100, Fire);
        m.End(10, killed: true);
        m.Record("a", "A", 900, Fire);
        m.Join("b", "B");
        m.End(50, killed: false);

        var s = m.Snapshot(500);

        Assert.True(s.Ended && s.Killed);
        Assert.Equal(10, s.Seconds);
        Assert.Equal(100, s.TotalDamage);
        Assert.Single(s.Players);
    }

    [Fact]
    public void First_hit_is_divided_by_one_second_and_idle_members_show_zero()
    {
        var m = new BossDamageMeter(1, "Boss", 5);
        m.Record("a", "A", 100, Fire);
        m.Join("b", "B");

        var s = m.Snapshot(5);

        Assert.Equal(100, s.DpsOf(s.Players[0]));
        Assert.Equal(0, s.Players[1].Damage);
        Assert.Equal(0, s.ShareOf(s.Players[1]));
    }

    [Fact]
    public void Json_round_trip_keeps_every_tag_field()
    {
        var m = new BossDamageMeter(3, "Boss", 0) { BossElement = ElementType.Moc };
        m.Record("a", "A", 12.5, Fire);
        m.Record("a", "A", 7, new DamageTag(DamageOrigin.Pet, "pet_attack", "n002", "Thi độc", IsDot: true));
        m.Record("", "", 3, new DamageTag(DamageOrigin.Mechanic));
        var before = m.Snapshot(4);

        var after = BossMeterDto.Deserialize(BossMeterDto.Serialize(new[] { before })).Single();

        Assert.Equal(before with { Players = after.Players }, after);
        for (int i = 0; i < before.Players.Count; i++)
        {
            Assert.Equal(before.Players[i].Name, after.Players[i].Name);
            Assert.Equal(before.Players[i].Sources, after.Players[i].Sources);
        }
    }

    [Fact]
    public void Full_party_payload_stays_small()
    {
        var m = new BossDamageMeter(1, "Tiệt Hoành Thú [Boss Ải 5]", 0);
        for (int p = 0; p < 4; p++)
            for (int s = 0; s < 20; s++)
                m.Record($"player-id-{p}", $"Nhân Vật {p}", 1234567.891234 * (s + 1), new DamageTag(DamageOrigin.Skill, $"ngu_doc_{s}", ElementMult: 1.25));
        int bytes = System.Text.Encoding.UTF8.GetByteCount(BossMeterDto.Serialize(new[] { m.Snapshot(60) }));
        Assert.True(bytes < 12_000, $"{bytes} byte");
    }
}
