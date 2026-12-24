using System;
using System.Collections.Generic;
using System.Linq;
using VLKT.Core;
using Xunit;
using static VLKT.Core.Tests.CombatTestKit;

namespace VLKT.Core.Tests;

/// <summary>Bộ kỹ năng boss theo map gốc: dữ liệu Lam Dã Quỷ (n050), thứ tự ra lệnh của AI và hình dạng đạn z2L.</summary>
public sealed class MobSkillTests
{
    private static MobSkillKitDef LamDaQuy()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        return MobSkillCatalog.For("n050")!;
    }

    [Fact]
    public void LamDaQuyKitMatchesBossAbilities()
    {
        var kit = LamDaQuy();
        Assert.Equal(15, kit.Instant!.Cooldown);
        Assert.Equal(8, kit.Line!.Cooldown);
        Assert.Equal(8, kit.Point!.Cooldown);
        Assert.All(kit.All(), s => Assert.Equal(0.051 * 16, s.Effects[0].StatScale, 9));
        Assert.Equal(12, kit.Instant.Effects[0].BranchAnglesDeg.Count);
        Assert.Equal(7, kit.Line.Effects[0].LateralOffsets.Count);
        Assert.Equal(15, kit.Point.Effects[0].Waves);
        Assert.Equal(ControlStatus.Seal, kit.Line.Effects[0].Buff!.Control);
        // ATTACK_TYPE_MAGIC → phòng thủ nội; sát thương theo công kích gốc; đạn bay 10 m/s.
        Assert.All(kit.All(), s => Assert.Equal(DamageKind.Internal, s.Effects[0].DamageKind));
        Assert.All(kit.All(), s => Assert.True(s.Effects[0].ScaleOnBaseAttack));
        Assert.All(kit.All(), s => Assert.Equal(10.0, s.Effects[0].TravelSpeed, 9));
    }

    [Fact]
    public void BrainWaitsHalfSecondThenPrefersInstantThenLineThenPoint()
    {
        var kit = LamDaQuy();
        var mob = new CombatEntity { Id = "boss" };
        var hero = new CombatEntity { Id = "hero", X = 10 };
        var used = new List<string>();
        var ready = new HashSet<string> { kit.Line!.Id, kit.Point!.Id };
        bool Cast(CombatEntity m, SkillDefinition s, CombatEntity t) { if (!ready.Remove(s.Id)) return false; used.Add(s.Id); return true; }
        var brain = new MobSkillBrain(kit);
        brain.Provoke(hero);
        brain.Tick(mob, 0.4, Cast);
        Assert.Empty(used);
        brain.Tick(mob, 0.2, Cast);
        Assert.Equal(new[] { kit.Line.Id }, used); // Instant đang hồi → Đường thẳng
        brain.Provoke(hero);
        brain.Tick(mob, 0.6, Cast);
        Assert.Equal(kit.Point.Id, used[^1]);
        ready.Add(kit.Line.Id);
        brain.Tick(mob, 2.1, Cast); // z0O: 2s sau chiêu Điểm thử lại Đường thẳng
        Assert.Equal(kit.Line.Id, used[^1]);
    }

    [Fact]
    public void LineSkillFiresSevenParallelMissiles()
    {
        var skill = LamDaQuy().Line!;
        var (w, hero, d) = Setup(skill);
        var strikes = new List<StrikeRecord>(); w.OnStrike += strikes.Add;
        Assert.True(w.TryCast(hero, skill, d.First(x => x.Id == "front"), 0, 0, out var res, out _));
        Run(w, hero, d, 0.6);
        var missiles = strikes.GroupBy(s => s.StrikeIndex).Select(g => g.First()).ToList();
        Assert.Equal(7, missiles.Count);
        Assert.Equal(new[] { -4.6875, -3.125, -1.5625, 0, 1.5625, 3.125, 4.6875 },
            missiles.Select(s => Math.Round(s.Z, 4)).OrderBy(z => z).ToArray());
    }

    [Fact]
    public void PointSkillConvergesFifteenMissilesFromRing()
    {
        var skill = LamDaQuy().Point!;
        var (w, hero, d) = Setup(skill);
        var strikes = new List<StrikeRecord>(); w.OnStrike += strikes.Add;
        var front = d.First(x => x.Id == "front");
        Assert.True(w.TryCast(hero, skill, front, 0, 0, out var res, out _));
        Assert.Equal(15, res!.ScheduledStrikes);
        Run(w, hero, d, 0.7 + 14 * 0.2 + 2.0);
        var missiles = strikes.GroupBy(s => s.StrikeIndex).ToList();
        Assert.Equal(15, missiles.Count);
        // Bản ghi đầu là đầu đạn sau bước bay thứ nhất: 800 − 20wc3 cách tâm.
        Assert.All(missiles, g => Assert.Equal(12.5 - 0.3125, double.Hypot(g.First().X - front.X, g.First().Z - front.Z), 6));
        Assert.All(missiles, g => Assert.Equal(1, g.SelectMany(s => s.Hits).Count(h => h.VictimId == "front")));
    }

    [Fact]
    public void MissileReachesFarTargetOnlyAfterTravelling()
    {
        var skill = LamDaQuy().Line!;
        var (w, hero, d) = Setup(skill);
        var hits = new List<(double t, string id)>();
        w.OnStrike += s => { foreach (var h in s.Hits) hits.Add((w.Time, h.VictimId)); };
        Assert.True(w.TryCast(hero, skill, d.First(x => x.Id == "front"), 0, 0, out _, out _));
        Run(w, hero, d, 3.0, 0.01);
        // front_far ở 768wc3: oDg91 bay 20wc3/nhịp, bước 34 mới vào r100, tức (16 + 34) × 0,03125 = 1,5625 s.
        var far = hits.Where(h => h.id == "front_far").ToList();
        // Đạn lệch ±100wc3 chỉ chạm khi tâm ngang hẳn mục tiêu; bước gần nhất là 760wc3 nên trượt.
        Assert.Single(far);
        Assert.All(far, h => Assert.InRange(h.t, 1.50, 1.60));
        Assert.InRange(hits.First(h => h.id == "front").t, 0.70, 0.80);
    }
}
