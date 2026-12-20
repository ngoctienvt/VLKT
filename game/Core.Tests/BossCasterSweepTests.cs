using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>
/// zis → gI8n: mỗi flaj điểm quét tiến lP17 = 50 WC3 theo cS, SetUnitX/Y đưa boss tới điểm đó nếu Vel,
/// không thì đặt bộ đếm về 0 (vẫn quét nhịp đó). R2I(iyiu 900 / 50) = 18 nhịp, r250, mỗi mục tiêu một lần,
/// VrK fW (giáp), zzy 300 WC3 / 0,6s hướng từ điểm quét ra nạn nhân, zzQ 100%/3s, dừng lệnh.
/// </summary>
public class BossCasterSweepTests
{
    private const double Wc3 = 1d / 64;

    [Theory]
    [InlineData("n081")]
    [InlineData("n0DD")]
    public void ZisDataMatchesJass(string id)
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var e = Assert.Single(MobSkillCatalog.For(id)!.Line!.Effects);
        Assert.Equal(.051 * 16, e.ScaleAt(1), 8);
        Assert.Equal(DamageKind.Physical, e.DamageKind);
        Assert.True(e.SampleMissileDisc);
        Assert.True(e.MissileCarriesCaster);
        Assert.Equal(.03125, e.Delay, 8);
        Assert.Equal(900 * Wc3, e.Length, 8);
        Assert.Equal(50 * Wc3 / .03125, e.TravelSpeed, 8);
        Assert.Equal(500 * Wc3, e.LineWidth, 8);
        Assert.Equal(300 * Wc3, e.KnockbackDistance, 8);
        Assert.Equal(.6, e.KnockbackSeconds, 8);
        Assert.Equal("away", e.KnockbackDirection);
        Assert.Equal(100, e.StopOrderPct, 8);
        var stun = Assert.Single(e.HitBuffs);
        Assert.Equal(ControlStatus.Stun, stun.Control);
        Assert.Equal(100, stun.ControlRatePct, 8);
        Assert.Equal(3, stun.Duration, 8);
    }

    [Fact]
    public void ZisCarriesBossFiftyWc3PerTickAndHitsEachTargetOnce()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n081")!.Line!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var aim = targets[6];   // "far" ở +X, ngoài tầm quét
        var victim = targets[0];
        victim.X = 600 * Wc3;
        victim.Z = 200 * Wc3;   // |600 - x| ≤ 150 → nhịp đầu chạm là x = 450 (nhịp 9)
        world.EntitySource = () => new[] { boss, victim, aim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;

        Assert.True(world.TryMobCast(boss, skill, aim));
        world.Tick(1d / 32);
        Assert.Equal(50 * Wc3, boss.X, 8);
        Assert.Equal(0, boss.Z, 8);
        for (int i = 2; i <= 8; i++) world.Tick(1d / 32);
        Assert.Empty(strikes.SelectMany(s => s.Hits));
        world.Tick(1d / 32);
        var hit = Assert.Single(strikes.SelectMany(s => s.Hits));
        Assert.Equal(victim.Id, hit.VictimId);
        Assert.Equal(450 * Wc3, strikes.Last().X, 8);
        Assert.Equal(ControlStatus.Stun, victim.Buffs.GetActiveControl() & ControlStatus.Stun);
        for (int i = 10; i <= 18; i++) world.Tick(1d / 32);
        Assert.Equal(900 * Wc3, boss.X, 8);
        Assert.Single(strikes.SelectMany(s => s.Hits));
        Assert.Equal(0, world.PendingCount);
        world.Tick(1d / 32);
        Assert.Equal(900 * Wc3, boss.X, 8);
    }

    [Fact]
    public void ZisStopsAfterSweepingTheFirstUnwalkablePoint()
    {
        ContentDatabase.LoadFromDirectory(TestPaths.ContentDir);
        var skill = MobSkillCatalog.For("n081")!.Line!;
        var (world, boss, targets) = CombatTestKit.Setup(skill);
        var flags = new byte[80 * 80];
        Array.Fill(flags, (byte)0x40);
        var map = new PathingMap(80, 80, -1280, -1280, 32.0, flags);
        // Ô chứa x ∈ [192, 224) WC3 bị chặn: điểm 200 (nhịp 4) không đi được.
        for (int y = 0; y < 80; y++) map.Flags[y * 80 + 46] |= PathingMap.NoWalkBit;
        world.Pathing = map;
        var aim = targets[6];
        var victim = targets[0];
        victim.X = 450 * Wc3;   // chỉ nhịp 4 (điểm 200) chạm r250
        victim.Z = 0;
        world.EntitySource = () => new[] { boss, victim, aim };
        var strikes = new List<StrikeRecord>();
        world.OnStrike += strikes.Add;

        Assert.True(world.TryMobCast(boss, skill, aim));
        for (int i = 1; i <= 3; i++) world.Tick(1d / 32);
        Assert.Equal(150 * Wc3, boss.X, 8);
        world.Tick(1d / 32);
        Assert.Equal(150 * Wc3, boss.X, 8);
        Assert.Equal(victim.Id, Assert.Single(strikes.SelectMany(s => s.Hits)).VictimId);
        Assert.Equal(0, world.PendingCount);
    }
}
