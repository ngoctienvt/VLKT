using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>DMAK Thiên La Liên Châu Võng: vòng 18 trụ (zBt/lXa1/zBJ) chặn đi qua trong 4 + cấp giây.</summary>
public class ThienLaRingTests
{
    private static readonly ContentDatabase Db = ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);

    [Fact]
    public void RingWall_BlocksCrossing_UntilExpiry_PushesAllies()
    {
        var hero = CombatTestKit.Caster();
        hero.CurrentMp = 1e6;
        var ally = CombatTestKit.Dummy("ally", 9, 2, team: 0);
        var mob = CombatTestKit.Dummy("mob", 12, 0);
        var all = new List<CombatEntity> { hero, ally, mob };
        var flags = new byte[80 * 80];
        Array.Fill(flags, (byte)0x40);
        var map = new PathingMap(80, 80, -1280, -1280, 32.0, flags);
        var w = new CombatWorld(Db.Skills, new Random(1)) { EntitySource = () => all, Pathing = map };
        foreach (var e in all) w.Register(e);
        hero.SkillLevels["duong_mon_14"] = 1;
        Assert.True(w.TryCast(hero, Db.Skills["duong_mon_14"], null, 9, 0, out _, out var err), err);
        CombatTestKit.Run(w, hero, all.Skip(1), 1.05);                 // gồng 1s
        Assert.Single(map.RingWalls);
        var ring = map.RingWalls[0];
        Assert.Equal(250 / 64.0, ring.Radius, 6);
        Assert.False(ring.Active);                                     // 18 trụ dựng xong sau 18 × flaj
        CombatTestKit.Run(w, hero, all.Skip(1), 0.6);
        Assert.True(ring.Active);
        // Đồng minh cách tâm 2m bị đẩy thêm 300wc3 ra xa tâm.
        Assert.Equal(2 + 300 / 64.0, double.Hypot(ally.X - 9, ally.Z), 2);
        Assert.False(map.TryResolveStep(9, 0, 9 + 4.5, 0, PathingMap.DefaultActorRadius, out _, out _));
        Assert.True(map.TryResolveStep(9, 0, 10, 0, PathingMap.DefaultActorRadius, out _, out _));
        Assert.False(map.TryResolveStep(14, 0, 12, 0, PathingMap.DefaultActorRadius, out _, out _));
        CombatTestKit.Run(w, hero, all.Skip(1), 5 - 0.6 + 0.1);       // 4 + 1 giây kể từ lúc đặt
        Assert.Empty(map.RingWalls);
        Assert.True(map.TryResolveStep(9, 0, 9 + 4.5, 0, PathingMap.DefaultActorRadius, out _, out _));
    }
}
