using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Hào quang phong lôi quanh người (gốc ở chân): ấn tổ ong vàng đất quay dưới chân + vòng ngắm tím quay ngược,
/// ba tia sét ngắn bò quanh thân theo nhịp riêng, tia lửa xoắn ốc bốc lên (gather "ultimate" của Eteru), đèn tím phập phồng.
/// </summary>
public sealed class StormAuraPreset : NativePreset
{
    private const int Arcs = 3;
    private const float ArcPeriod = 0.45f;
    private readonly NativePalette _p = NativePalette.Thunder;
    private readonly DischargeMesh _mesh;
    private readonly SparkBatch _sparks;
    private readonly LightningDraw _bolts;
    private readonly SurfacePart _rune, _ring;
    private readonly OmniLight3D? _light;

    public StormAuraPreset()
    {
        _mesh = AddDischarge(_p);
        _sparks = AddSparks(68 + 24);
        _bolts = new LightningDraw(_mesh, _sparks, Budget, _p);
        _rune = AddSeal(NativePalette.Earth, 2);
        _ring = AddSeal(_p, 1);
        _light = AddLight(_p.Light, 5f);
        if (_light != null) _light.Position = new Vector3(0, 1.2f, 0);
    }

    public override float Life => 1f;

    public override void Tick(float t)
    {
        _mesh.Reset(); _sparks.Clear();
        _bolts.Begin(t);
        float rise = Smooth(t / 0.4f);
        _rune.Set("stamp", t * 0.69f);
        _rune.Show(1.6f * (0.6f + 0.4f * rise), 0.55f * rise * (0.85f + 0.15f * MathF.Sin(t * 5)));
        _ring.Set("stamp", -t * 0.47f);
        _ring.Show(1.15f * (0.6f + 0.4f * rise), 0.6f * rise);
        for (int i = 0; i < Arcs; i++)
        {
            float local = t + i * ArcPeriod / Arcs;
            int cycle = (int)MathF.Floor(local / ArcPeriod);
            float phase = local - cycle * ArcPeriod;
            var rng = new VfxStream(Seed + (uint)i * 131, cycle);
            float a = rng.Next() * MathF.Tau, b = a + 0.9f + rng.Next() * 1.6f;
            var from = new Vector3(MathF.Cos(a) * 0.62f, 0.35f + rng.Next() * 1.3f, MathF.Sin(a) * 0.62f);
            var to = new Vector3(MathF.Cos(b) * 0.7f, 0.3f + rng.Next() * 1.6f, MathF.Sin(b) * 0.7f);
            float progress = Sat(phase / 0.07f);
            _bolts.Strike(new StrikeShot(from, to, phase - 0.07f, progress, 0.16f, false, 0.32f * rise, Seed + (uint)(cycle * 7 + i)), 0);
        }
        int n = Budget.Count(68);
        for (int j = 0; j < n; j++)
        {
            float a = j * MathF.Tau / n + t * 3.4f;
            float reach = (1.34f + 0.42f * MathF.Cos(4 * a)) * 0.62f;
            float h = (j * 0.618f + t * 0.55f) % 1;
            var p = new Vector3(MathF.Cos(a) * reach * (1 - 0.35f * h), h * 2.3f, MathF.Sin(a) * reach * (1 - 0.35f * h));
            var d = new Vector3(-MathF.Sin(a), 0.5f + MathF.Cos(2 * a + t) * 0.5f, MathF.Cos(a));
            _sparks.Emit(p, d, 0.013f, 0.147f, j % 3 == 0 ? NativePalette.Earth.Spark : _p.Spark, rise * 1.4f * MathF.Sin(h * MathF.PI));
        }
        if (_light != null) _light.LightEnergy = rise * (1.2f + 0.6f * MathF.Sin(t * 7.3f));
        _mesh.Flush(); _sparks.Flush();
    }
}

/// <summary>
/// Hào quang gió quanh người (gốc ở chân): ba dải gió xoắn ốc mọc lên quanh thân, quay khác tốc độ với nhiễu trôi trong shader,
/// vòng gió dưới chân, các vệt gió mảnh chạy vòng và bốc lên.
/// </summary>
public sealed class WindAuraPreset : NativePreset
{
    private static ArrayMesh? _helix;
    private readonly NativePalette _p = NativePalette.Wind;
    private readonly MeshInstance3D[] _ribbons = new MeshInstance3D[3];
    private readonly ShaderMaterial[] _mats = new ShaderMaterial[3];
    private readonly SparkBatch _sparks;
    private readonly SurfacePart _ring;

    public WindAuraPreset()
    {
        _helix ??= BuildHelix(48, 1.25f);
        for (int i = 0; i < _ribbons.Length; i++)
        {
            _mats[i] = NativeVfxShaders.Material(NativeVfxShaders.Ribbon, _p);
            _ribbons[i] = new MeshInstance3D
            {
                Name = $"WindRibbon{i}", Mesh = _helix, MaterialOverride = _mats[i],
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Scale = new Vector3(1 - i * 0.12f, 1 - i * 0.08f, 1 - i * 0.12f),
            };
            Root.AddChild(_ribbons[i]);
        }
        _ring = AddSeal(_p, 1);
        _sparks = AddSparks(30);
    }

    public override float Life => 1f;

    /// <summary>Dải xoắn ốc: s 0..1 dọc dải, bán kính nở 0.55 → 0.8, cao 0 → 2.2, dải đứng rộng 0.22.</summary>
    private static ArrayMesh BuildHelix(int segments, float turns)
    {
        var v = new Vector3[(segments + 1) * 2];
        var uv = new Vector2[v.Length];
        var idx = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float s = i / (float)segments, a = s * turns * MathF.Tau, r = 0.55f + 0.25f * s, y = s * 2.2f;
            var c = new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r);
            v[2 * i] = c + new Vector3(0, -0.11f, 0);
            v[2 * i + 1] = c + new Vector3(0, 0.11f, 0);
            uv[2 * i] = new Vector2(s, 0);
            uv[2 * i + 1] = new Vector2(s, 1);
            if (i == segments) break;
            int k = 2 * i, o = 6 * i;
            idx[o] = k; idx[o + 1] = k + 2; idx[o + 2] = k + 1; idx[o + 3] = k + 1; idx[o + 4] = k + 2; idx[o + 5] = k + 3;
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = v;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Index] = idx;
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return m;
    }

    public override void Tick(float t)
    {
        _sparks.Clear();
        float rise = Smooth(t / 0.35f);
        for (int i = 0; i < _ribbons.Length; i++)
        {
            _ribbons[i].Rotation = new Vector3(0, -t * (2.6f + i * 0.9f) + i * 2.09f, 0);
            _mats[i].SetShaderParameter("clock", t + i * 1.7f);
            _mats[i].SetShaderParameter("reveal", rise);
            _mats[i].SetShaderParameter("gain", 0.75f * rise);
        }
        _ring.Set("stamp", -t * 2.1f);
        _ring.Show(0.95f, 0.45f * rise);
        int n = Budget.Count(30);
        var rng = new VfxStream(Seed, 3);
        for (int j = 0; j < n; j++)
        {
            float r0 = rng.Next(), h = (r0 + t * 0.6f) % 1, a = j * 2.39996f - t * (3.2f + r0);
            float r = 0.75f + 0.45f * rng.Next();
            var p = new Vector3(MathF.Cos(a) * r, h * 2.4f, MathF.Sin(a) * r);
            var d = new Vector3(MathF.Sin(a), 0.25f, -MathF.Cos(a));
            _sparks.Emit(p, d, 0.007f, 0.28f, _p.Spark, rise * MathF.Sin(h * MathF.PI) * 1.2f);
        }
        _sparks.Flush();
    }
}
