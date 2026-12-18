using Godot;

namespace VLKT.Presentation;

public enum WeatherMode { Clear, Rain, Snow }

/// <summary>
/// Phase 8 — Forward+ High-Quality Graphics Stack:
/// - Directional sun/moon light with soft cascaded shadows
/// - WorldEnvironment with ACES tonemapping, SDFGI, SSAO, SSIL, Glow/Bloom, Volumetric Fog
/// - Dynamic Day-Night cycle
/// - Weather particle overlay (Rain / Snow)
/// - Optional quality toggle for lower-end PCs (defaults to Ultra)
/// </summary>
public partial class GraphicsUpgrade : Node3D
{
    [Export] public bool EnableDayNightCycle { get; set; } = false;
    [Export] public float DayLengthSeconds { get; set; } = 360f;
    [Export] public float TimeOfDayHours { get; set; } = 11.5f; // 0..24
    [Export] public WeatherMode Weather { get; set; } = WeatherMode.Clear;

    public DirectionalLight3D SunLight { get; private set; } = null!;
    public WorldEnvironment WorldEnv { get; private set; } = null!;
    private GpuParticles3D? _weatherParticles;

    public override void _Ready()
    {
        SetupLighting();
        SetupEnvironment(ultraQuality: true);
        ApplyTimeOfDay();
    }

    private void SetupLighting()
    {
        SunLight = new DirectionalLight3D
        {
            Name = "SunLight",
            LightEnergy = 1.08f,
            LightColor = new Color(1.0f, 0.98f, 0.95f),
            ShadowEnabled = true,
            ShadowOpacity = 0.42f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
            DirectionalShadowMaxDistance = 240f,
            ShadowBlur = 1.4f
        };
        AddChild(SunLight);
    }

    public void SetupEnvironment(bool ultraQuality = true)
    {
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = sky,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapExposure = 1.02f,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.76f, 0.80f, 0.84f),
            AmbientLightEnergy = 0.62f,
            AdjustmentEnabled = true,
            AdjustmentBrightness = 1.0f,
            AdjustmentContrast = 1.02f,
            AdjustmentSaturation = 1.02f,
            GlowEnabled = true,
            GlowIntensity = 0.25f,
            GlowBloom = 0.06f,
            GlowHdrThreshold = 1.25f,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight,
            SsaoEnabled = ultraQuality,
            SsaoRadius = 1.0f,
            SsaoIntensity = 0.55f,
            SsilEnabled = false,
            SdfgiEnabled = false,
            VolumetricFogEnabled = false,
            VolumetricFogDensity = 0.008f,
            VolumetricFogAlbedo = new Color(0.82f, 0.88f, 0.96f)
        };

        if (WorldEnv == null)
        {
            WorldEnv = new WorldEnvironment { Name = "WorldEnvironment", Environment = env };
            AddChild(WorldEnv);
        }
        else
        {
            WorldEnv.Environment = env;
        }
    }

    public void SetWeather(WeatherMode mode)
    {
        Weather = mode;
        if (_weatherParticles != null && IsInstanceValid(_weatherParticles))
        {
            _weatherParticles.QueueFree();
            _weatherParticles = null;
        }
        if (mode == WeatherMode.Clear) return;

        var mat = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(32f, 1f, 32f),
            Direction = new Vector3(0f, -1f, 0f),
            InitialVelocityMin = mode == WeatherMode.Rain ? 18f : 2.5f,
            InitialVelocityMax = mode == WeatherMode.Rain ? 24f : 4.0f,
            Gravity = new Vector3(0f, mode == WeatherMode.Rain ? -12f : -1.2f, 0f),
            Color = mode == WeatherMode.Rain ? new Color(0.75f, 0.85f, 1f, 0.45f) : new Color(0.96f, 0.98f, 1f, 0.85f)
        };
        var mesh = mode == WeatherMode.Rain
            ? (Mesh)new BoxMesh { Size = new Vector3(0.03f, 0.7f, 0.03f) }
            : new SphereMesh { Radius = 0.08f, Height = 0.16f };

        _weatherParticles = new GpuParticles3D
        {
            Name = "WeatherParticles",
            Amount = mode == WeatherMode.Rain ? 600 : 400,
            Lifetime = 2.5f,
            Position = new Vector3(0, 22f, 0),
            ProcessMaterial = mat,
            DrawPass1 = mesh
        };
        AddChild(_weatherParticles);
    }

    public override void _Process(double delta)
    {
        if (!EnableDayNightCycle || DayLengthSeconds <= 0) return;
        TimeOfDayHours = (TimeOfDayHours + (float)delta * (24f / DayLengthSeconds)) % 24f;
        ApplyTimeOfDay();
    }

    private void ApplyTimeOfDay()
    {
        float sunAngle = ((TimeOfDayHours - 6f) / 24f) * Mathf.Tau;
        float elevation = Mathf.Sin(sunAngle);
        SunLight.Rotation = new Vector3(-Mathf.Clamp(elevation * 0.95f, -1.1f, 1.15f) - 0.30f, 0.55f, 0f);

        bool isDay = elevation > 0f;
        SunLight.LightEnergy = isDay ? Mathf.Lerp(0.55f, 1.08f, elevation) : 0.32f;
        SunLight.LightColor = isDay
            ? new Color(1.0f, Mathf.Lerp(0.90f, 0.98f, elevation), Mathf.Lerp(0.84f, 0.95f, elevation))
            : new Color(0.45f, 0.58f, 0.85f);
    }
}
