using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class BossAttackChainTests
{
    [Fact]
    public void SpearRollsThreePhysicalHitsAtTwelveHundredths()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n0C4")?.Attack;
        Assert.NotNull(skill);
        Assert.Equal(2, skill.Effects.Count);
        // zgb: z8m(boss, wg, +100) tới khi cggyd dọn (3 × .12s); boss không né được.
        var self = skill.Effects[0];
        Assert.Equal(SkillEffectKind.ApplyBuff, self.Kind);
        Assert.Equal(.36, self.Buff!.Duration, 9);
        Assert.Contains(self.Buff.Modifiers, m => m.Stat == StatKey.BoQuaNeTranhPct && m.Value == 100);
        Assert.Equal(2, skill.Cast!.AnimSpeed, 9);
        var e = skill.Effects[1];
        Assert.Equal(.306, e.ScaleAt(1), 8);
        Assert.True(e.ProcPerWave);
        Assert.Equal(15, Assert.Single(e.Procs).ChanceBase);
        // cggyd: zzj/zzh trước VrK.
        Assert.Equal(2, e.PreDamageDebuffs.Count);
        Assert.Empty(e.HitBuffs);
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var events = new List<double>();
        world.OnStrike += s => { if (s.Hits.Count == 1 && s.Hits[0].VictimId != boss.Id) events.Add(world.Time); };
        Assert.True(world.TryMobAttackProc(boss, skill, targets[0]));
        Assert.Contains(boss.Buffs.ActiveBuffs, b => b.Def.Id == "boss_zgb_wg");
        for (int i = 0; i < 3; i++) world.Tick(.12);
        Assert.Equal(new[] { .12, .24, .36 }, events);
        boss.Tick(.37);
        Assert.DoesNotContain(boss.Buffs.ActiveBuffs, b => b.Def.Id == "boss_zgb_wg");
    }

    [Fact]
    public void NovaKeepsCenterAndRollsOneThreeTickChainPerContact()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n08F")?.Attack;
        Assert.NotNull(skill);
        var e = Assert.Single(skill.Effects);
        Assert.Equal(.255, e.ScaleAt(1), 8);
        Assert.Equal(.051, Assert.Single(e.OnHit).ScaleAt(1), 8);
        var outcomes = new HashSet<int>();
        for (int seed = 0; seed < 100 && outcomes.Count < 2; seed++)
        {
            var (world, boss, targets) = CombatTestKit.Setup(skill, seed: seed);
            var v = targets[0];
            v.X = 3; v.Z = 0;
            world.EntitySource = () => new[] { boss, v };
            var times = new List<double>();
            world.OnStrike += s => { if (s.Hits.Count > 0) times.Add(world.Time); };
            Assert.True(world.TryMobAttackProc(boss, skill, v));
            v.Z = 250d / 64;
            world.Tick(.5);
            v.Z += .01;
            for (int i = 0; i < 6; i++) world.Tick(.5);
            Assert.Equal(times.Count == 1 ? new[] { .5 } : new[] { .5, 1.5, 2.5, 3.5 }, times);
            outcomes.Add(times.Count);
            Assert.Equal(0, world.PendingCount);
        }
        Assert.Equal(2, outcomes.Count);
    }

    [Fact]
    public void PhiSaTauThach_OnBosses_IsSevenPercentPoisonMarker()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        foreach (var id in new[] { "n03S", "n071", "n0C6", "n0CD", "n0DS", "n0E4", "n0EW" })
        {
            var skill = MobSkillCatalog.For(id)?.Attack;
            Assert.NotNull(skill);
            var p = Assert.Single(skill.Effects[0].Procs, x => x.Name == "Phi Sa Tẩu Thạch");
            Assert.Equal(7, p.ChanceBase);
            Assert.Equal(0, p.ChancePerLevel);
            Assert.True(p.TargetBuffFirstVictimOnly);
            Assert.Equal(3, p.TargetBuff!.Duration, 9);
            Assert.Equal(DamageKind.Poison, p.TargetBuff.TickDamageKind);
        }
    }
}
