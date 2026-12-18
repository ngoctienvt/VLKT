using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

public class HealthBarMotionTests
{
    private static void Run(HealthBarMotion m, double seconds, double dt = 1.0 / 60)
    {
        for (double t = 0; t < seconds; t += dt) m.Tick(dt);
    }

    [Fact]
    public void FirstUpdateSnapsWithoutEffects()
    {
        var m = new HealthBarMotion();
        m.SetTarget(0.4);
        Assert.Equal(0.4, m.Fill);
        Assert.False(m.IsAnimating);
    }

    [Fact]
    public void HitDropsFillFastAndChipHoldsThenDrains()
    {
        var m = new HealthBarMotion();
        m.Snap(1);
        m.SetTarget(0.6);
        Run(m, 0.2);
        Assert.InRange(m.Fill, 0.6, 0.62);          // phần đầy đã về gần mức mới
        Assert.Equal(1.0, m.Chip, 3);               // vệt còn đang giữ
        Assert.True(m.FlashAmount == 0 || m.FlashAmount < 0.1);
        Run(m, 1.2);
        Assert.Equal(0.6, m.Chip, 3);               // vệt đã rút xong
        Assert.False(m.IsAnimating);
    }

    [Fact]
    public void RapidHitsDoNotFreezeChip()
    {
        var m = new HealthBarMotion();
        m.Snap(1);
        double hp = 1;
        // 2 giây bị đánh liên tục 10 lần/giây (nhịp HUD) — vệt phải rút dần chứ không đứng ở 1.0
        for (int i = 0; i < 20; i++) { hp -= 0.02; m.SetTarget(hp); Run(m, 0.1); }
        Assert.True(m.Chip < 0.85, $"chip đứng yên ở {m.Chip}");
        Assert.True(m.Chip - m.Fill < 0.2, "vệt bị trễ quá xa phần đầy");
    }

    [Fact]
    public void FlashIsRateLimitedUnderRapidHits()
    {
        var m = new HealthBarMotion();
        m.Snap(1);
        int flashes = 0;
        double hp = 1;
        for (int i = 0; i < 30; i++)
        {
            hp -= 0.01; m.SetTarget(hp);
            if (m.FlashAmount > 0.99) flashes++;
            Run(m, 1.0 / 30);
        }
        Assert.InRange(flashes, 1, 5);              // 1 giây, tối đa 1 lần / 0.25 giây
    }

    [Fact]
    public void HealShowsGhostThenFillRisesToIt()
    {
        var m = new HealthBarMotion();
        m.Snap(0.3);
        m.SetTarget(0.7);
        Assert.True(m.HasHealGhost);
        Assert.Equal(0.7, m.HealGhost, 3);
        Assert.False(m.HasChip);
        Run(m, 1.5);
        Assert.Equal(0.7, m.Fill, 3);
        Assert.False(m.HasHealGhost);
    }

    [Fact]
    public void SnapClearsAllEffects()
    {
        var m = new HealthBarMotion();
        m.Snap(1);
        m.SetTarget(0.2);
        m.Snap(0.9);
        Assert.False(m.IsAnimating);
        Assert.Equal(0.9, m.Chip);
    }
}
