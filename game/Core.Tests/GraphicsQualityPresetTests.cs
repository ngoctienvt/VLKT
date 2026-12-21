using Xunit;
namespace VLKT.Core.Tests;

public class GraphicsQualityPresetTests
{
    [Fact]
    public void HighKeepsTheOriginalLook()
        => Assert.Equal(new GraphicsQualityPreset(true, 4, 120f, true, true, 2, true), GraphicsQualityPresets.For(GraphicsQuality.High));

    [Fact]
    public void MediumDropsSsaoMsaaAndVolumetricFog()
        => Assert.Equal(new GraphicsQualityPreset(true, 2, 70f, false, true, 0, false), GraphicsQualityPresets.For(GraphicsQuality.Medium));

    [Fact]
    public void LowTurnsOffShadowsAndPostEffects()
        => Assert.Equal(new GraphicsQualityPreset(false, 2, 60f, false, false, 0, false), GraphicsQualityPresets.For(GraphicsQuality.Low));
}
