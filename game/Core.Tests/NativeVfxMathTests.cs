using System;
using System.Linq;
using System.Numerics;
using VLKT.Core;
using Xunit;

namespace VLKT.Core.Tests;

/// <summary>Toán dựng VFX kỹ năng mới (chuyển từ Eteru-ThreeJS-VFX) và ngân sách theo mức đồ hoạ.</summary>
public class NativeVfxMathTests
{
    [Fact]
    public void Stream_matches_eteru_reference_values()
    {
        // Số chuẩn lấy từ D:\VFX\src\combat\math.js stream(179, 1) và stream(0xffffffff, 1031).
        var r = new VfxStream(179, 1);
        Assert.Equal(0.502954871, r.Next(), 6);
        Assert.Equal(0.192211981, r.Next(), 6);
        Assert.Equal(0.883627913, r.Next(), 6);
        var q = new VfxStream(uint.MaxValue, 1031);
        Assert.Equal(0.381448898, q.Next(), 6);
        Assert.Equal(0.463009392, q.Next(), 6);
    }

    [Fact]
    public void Smooth_is_cubic_smoothstep_clamped()
    {
        Assert.Equal(0f, VfxEase.Smooth(-1));
        Assert.Equal(0.5f, VfxEase.Smooth(0.5f));
        Assert.Equal(0.15625f, VfxEase.Smooth(0.25f), 5);
        Assert.Equal(1f, VfxEase.Smooth(3));
    }

    private static Vector3[] Bolt(int tick, float morph, uint seed = 42)
    {
        var path = new Vector3[65];
        var from = new Vector3(0, 9, 0);
        var to = new Vector3(1, 0, 0.5f);
        var (side, normal) = LightningPath.Frame(from, to);
        LightningPath.Trace(path, from, to, 1.3f, side, normal, seed, 1, tick, morph);
        return path;
    }

    [Fact]
    public void Trace_pins_both_ends_and_is_deterministic()
    {
        var a = Bolt(3, 0.4f);
        var b = Bolt(3, 0.4f);
        Assert.Equal(new Vector3(0, 9, 0), a[0]);
        Assert.Equal(new Vector3(1, 0, 0.5f), a[64]);
        Assert.Equal(a, b);
        Assert.NotEqual(a, Bolt(3, 0.4f, seed: 43));
    }

    [Fact]
    public void Trace_stays_within_the_octave_envelope()
    {
        var from = new Vector3(0, 9, 0);
        var to = new Vector3(1, 0, 0.5f);
        var axis = Vector3.Normalize(to - from);
        float bound = LightningPath.MaxDeviation(1.3f, 64);
        Assert.Equal(1.3f * 0.735f * MathF.Sqrt(2) * (1 - MathF.Pow(0.655f, 6)) / (1 - 0.655f), bound, 4);
        foreach (var p in Bolt(7, 0.9f))
        {
            var rel = p - from;
            var lateral = rel - axis * Vector3.Dot(rel, axis);
            Assert.True(lateral.Length() <= bound + 1e-4f, $"lệch {lateral.Length()} > {bound}");
        }
    }

    [Fact]
    public void Flicker_moves_fine_detail_but_keeps_the_broad_bend()
    {
        var a = Bolt(10, 0);
        var b = Bolt(11, 0);
        // Điểm giữa (tầng thô nhất) chỉ đổi phần 18% theo nhịp chớp; răng cưa nhỏ đổi nhiều hơn.
        float mid = (a[32] - b[32]).Length();
        float meanFine = Enumerable.Range(0, 32).Select(i => (a[2 * i + 1] - b[2 * i + 1]).Length()).Average();
        Assert.True(mid < 1.3f * 0.18f * MathF.Sqrt(2), $"điểm giữa dịch {mid}");
        Assert.True(mid > 0);
        Assert.True(meanFine > 0);
        // Nhịp chớp trộn mượt: morph = 1 ở nhịp t trùng morph = 0 ở nhịp t + 1 với dãy a, b đổi vai.
        Assert.Equal(Bolt(10, 1), Bolt(11, 0));
    }

    [Fact]
    public void Trace_rejects_paths_that_cannot_be_halved()
    {
        var bad = new Vector3[10];
        Assert.Throws<ArgumentException>(() => LightningPath.Trace(bad, Vector3.Zero, Vector3.One, 1, Vector3.UnitX, Vector3.UnitZ, 1, 1, 0, 0));
    }

    [Theory]
    [InlineData(GraphicsQuality.Low, 0.35f, 2, false, 0, false)]
    [InlineData(GraphicsQuality.Medium, 0.65f, 5, true, 4, true)]
    [InlineData(GraphicsQuality.High, 1f, 10, true, 10, true)]
    public void Budget_per_quality(GraphicsQuality q, float detail, int forks, bool parallel, int lights, bool decals)
    {
        var b = VfxQualityBudget.For(q);
        Assert.Equal(detail, b.Detail);
        Assert.Equal(forks, b.MaxForks);
        Assert.Equal(parallel, b.ParallelStreamer);
        Assert.Equal(lights, b.MaxLights);
        Assert.True(b.CameraShake);
        Assert.Equal(decals, b.Decals);
    }

    [Fact]
    public void Budget_count_scales_and_keeps_at_least_one()
    {
        var low = VfxQualityBudget.For(GraphicsQuality.Low);
        Assert.Equal(64, low.Count(182));
        Assert.Equal(1, low.Count(1));
        Assert.Equal(0, low.Count(0));
        Assert.Equal(182, VfxQualityBudget.For(GraphicsQuality.High).Count(182));
    }

    [Fact]
    public void Preset_entry_round_trips_through_overrides_json()
    {
        var set = new VfxOverrideSet();
        set.Models["CLTS_tiaset4"] = new VfxOverrideEntry { Kind = "preset", Preset = "lightning_strike", Scale = 1.2 };
        var back = VfxOverrideSet.Parse(set.ToJson());
        var e = back.Resolve("CLTS_tiaset4.mdl", true, out string original);
        Assert.Equal("CLTS_tiaset4.mdl", original);
        Assert.NotNull(e);
        Assert.Equal("preset", e!.Kind);
        Assert.Equal("lightning_strike", e.Preset);
        Assert.Equal(1.2, e.Scale);
        Assert.Null(back.Resolve("CLTS_tiaset4.mdl", false, out _));
    }
}
