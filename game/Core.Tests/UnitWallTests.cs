using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Tường kiếm Huyền Vũ Kiếm Trận (map gốc zdg / zdi / qvyuq): số mảnh, sinh lực, chặn đường, đẩy lùi, hồi phục.</summary>
public class UnitWallTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
    private const string WallId = "vo_dang_08";

    private static PathingMap OpenMap()
    {
        var flags = new byte[80 * 80];
        Array.Fill(flags, (byte)0x40);
        return new PathingMap(80, 80, -1280, -1280, 32.0, flags);
    }

    private static (CombatWorld w, CombatEntity hero, PathingMap map) Cast(int level, Random rng, params CombatEntity[] others)
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6;
        hero.SkillLevels[WallId] = level;
        var all = new List<CombatEntity> { hero };
        all.AddRange(others);
        var map = OpenMap();
        var w = new CombatWorld(Db.Skills, rng) { EntitySource = () => all, Pathing = map };
        foreach (var e in all) w.Register(e);
        Assert.True(w.TryCast(hero, Db.Skills[WallId], null, 6, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, others, 1.55); // gồng 1,5 giây
        return (w, hero, map);
    }

    private sealed class FixedRandom(double value) : Random
    {
        public override double NextDouble() => value;
        protected override double Sample() => value;
    }

    private static readonly Random Never = new FixedRandom(0.999);

    [Theory]
    [InlineData(1, 20000, 100)]
    [InlineData(10, 200000, 1000)]
    public void Thirteen_pieces_across_the_cast_direction_with_level_health_and_armour(int level, double hp, double armour)
    {
        var (w, hero, _) = Cast(level, Never);
        Assert.Empty(w.Summons);                      // hiện ra sau nửa giây
        CombatTestKit.Run(w, hero, [], 0.5);
        Assert.Equal(13, w.Summons.Count);
        Assert.All(w.Summons, p =>
        {
            Assert.Equal(6, p.X, 6);
            Assert.Equal(hp, p.GetEffectiveStats().MaxHp, 6);
            Assert.Equal(hp, p.CurrentHp, 6);
            Assert.Equal(armour, p.GetEffectiveStats().NgoaiPhong, 6);
            Assert.Equal(ElementType.Tho, p.GetEffectiveStats().Element);
        });
        Assert.Equal(-300 / 64.0, w.Summons.Min(p => p.Z), 6);
        Assert.Equal(300 / 64.0, w.Summons.Max(p => p.Z), 6);
    }

    [Fact]
    public void Wall_blocks_both_sides_and_opens_where_a_piece_breaks()
    {
        var (w, hero, map) = Cast(1, Never);
        CombatTestKit.Run(w, hero, [], 0.5);
        for (double z = -4.6; z <= 4.6; z += 0.1)
            Assert.Equal(5.0, map.ClampDash(4, z, 9, z, 5).x, 0.8);  // không lọt qua ở bất kỳ điểm nào
        Assert.True(map.ClampDash(9, 0, 3, 0, 6).x > 6);

        foreach (var p in w.Summons.Where(p => Math.Abs(p.Z) < 1.7).ToList()) p.CurrentHp = 0;
        CombatTestKit.Run(w, hero, [], 0.1);
        Assert.Equal(8, w.Summons.Count);
        Assert.Equal(9, map.ClampDash(4, 0, 9, 0, 5).x, 6);
        Assert.True(map.ClampDash(4, 4, 9, 4, 5).x < 6);
    }

    [Theory]
    [InlineData(1, 12)]
    [InlineData(10, 30)]
    public void Wall_stands_for_ten_plus_two_seconds_per_level_from_placement(int level, double seconds)
    {
        var (w, hero, map) = Cast(level, Never);
        CombatTestKit.Run(w, hero, [], seconds - 0.2);
        Assert.Equal(13, w.Summons.Count);
        CombatTestKit.Run(w, hero, [], 0.3);
        Assert.Empty(w.Summons);
        Assert.Equal(0, map.BlockerCount);
        Assert.True(map.IsWalkable(6, 0));
    }

    [Fact]
    public void Enemies_beside_the_wall_are_pushed_along_the_cast_direction()
    {
        var near = CombatTestKit.Dummy("near", 7, 4.6);
        var far = CombatTestKit.Dummy("far", 9, 0);
        Cast(1, Never, near, far);
        var (w, hero, _) = Cast(1, Never, near = CombatTestKit.Dummy("near", 7, 4.6), far = CombatTestKit.Dummy("far", 9, 0));
        CombatTestKit.Run(w, hero, [near, far], 0.3);
        Assert.Equal(7 + 100 / 64.0, near.X, 3);
        Assert.Equal(4.6, near.Z, 3);
        Assert.Equal(9, far.X, 6);
    }

    [Theory]
    [InlineData(0.0, 20000)]   // phụ hiệu trúng: nửa giây sau đầy lại
    [InlineData(0.999, 5000)]  // không trúng: giữ nguyên
    public void Regen_proc_refills_living_pieces_every_half_second(double roll, double expected)
    {
        var (w, hero, _) = Cast(1, new FixedRandom(roll));
        CombatTestKit.Run(w, hero, [], 0.5);
        var piece = w.Summons[0];
        piece.CurrentHp = 5000;
        CombatTestKit.Run(w, hero, [], 0.55);
        Assert.Equal(expected, piece.CurrentHp, 6);
    }

    [Fact]
    public void Formation_buff_ends_when_the_last_piece_falls()
    {
        var (w, hero, _) = Cast(1, Never);
        CombatTestKit.Run(w, hero, [], 0.5);
        Assert.Contains(hero.Buffs.ActiveBuffs, b => b.Def.Id == "vdk_kiem_tran");
        foreach (var p in w.Summons) p.CurrentHp = 0;
        CombatTestKit.Run(w, hero, [], 0.1);
        Assert.DoesNotContain(hero.Buffs.ActiveBuffs, b => b.Def.Id == "vdk_kiem_tran");
    }

    [Fact]
    public void Blocked_mob_turns_on_the_wall_piece_in_its_way()
    {
        var (w, hero, map) = Cast(1, Never);
        CombatTestKit.Run(w, hero, [], 0.5);
        // Bịt hai đầu tường để không còn đường vòng.
        for (double z = -20; z <= 20; z += 0.5) if (Math.Abs(z) > 4.6) map.AddBlocker("rock" + z, 6, z, map.SealedRadius(0.5));
        var mob = CombatTestKit.Dummy("mob", 9, 0);
        mob.IsStaticDummy = false;
        mob.BaseStats.TocChay = 270;
        (mob.HomeX, mob.HomeZ) = (9, 0);
        var ai = new MobAiController { AttackRange = 1.5 };
        var targets = new List<CombatEntity> { hero };
        for (double t = 0; t < 0.2; t += 0.05) ai.Update(mob, targets, 0.05, Never, pathing: map); // đang đuổi anh hùng
        targets.AddRange(w.Summons);
        for (double t = 0; t < 2.4; t += 0.05) { mob.Tick(0.05); ai.Update(mob, targets, 0.05, Never, pathing: map); }
        Assert.Contains(w.Summons, p => p.Id == ai.CurrentTargetId);
        Assert.True(mob.X > 6);
    }
}
