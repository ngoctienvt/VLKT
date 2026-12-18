using System;
using System.Collections.Generic;
using System.Text.Json;

namespace VLKT.Presentation.Vfx.Mdx;

/// <summary>Dữ liệu .vfx.json do tools/extract sinh ra từ file MDX gốc: chuỗi hoạt hoạ, vật liệu, particle emitter 2, ribbon emitter.</summary>
public sealed class MdxSidecar
{
    public string Name { get; set; } = "";
    public List<MdxSequence> Sequences { get; set; } = new();
    public List<float> GlobalSequences { get; set; } = new();
    public List<MdxMaterialDef> Materials { get; set; } = new();
    public List<MdxGeosetDef> Geosets { get; set; } = new();
    public List<MdxParticleDef> ParticleEmitters2 { get; set; } = new();
    public List<MdxRibbonDef> RibbonEmitters { get; set; } = new();
    public List<MdxLightDef> Lights { get; set; } = new();

    private static readonly JsonSerializerOptions Opts = new() { PropertyNameCaseInsensitive = true };

    public static MdxSidecar? Load(string path)
    {
        var sc = TryLoad(path, out var error);
#if GODOT
        if (error != null) Godot.GD.PushWarning($"[Mdx] sidecar {path}: {error}");
#endif
        return sc;
    }

    /// <summary>Đọc sidecar, trả lỗi thay vì ném; dùng chung cho game và kiểm thử dữ liệu.</summary>
    public static MdxSidecar? TryLoad(string path, out string? error)
    {
        try
        {
            var sc = JsonSerializer.Deserialize<MdxSidecar>(System.IO.File.ReadAllText(path), Opts);
            sc?.Prepare();
            error = sc == null ? "rỗng" : null;
            return sc;
        }
        catch (Exception e) { error = e.Message; return null; }
    }

    private void Prepare()
    {
        foreach (var p in ParticleEmitters2)
        {
            var t = p.Tracks;
            foreach (var tr in new[] { t.EmissionRate, t.Visibility, t.Speed, t.Latitude, t.Gravity, t.Variation, t.Width, t.Length }) tr?.Prepare();
        }
        foreach (var g in Geosets) { g.Tracks.Alpha?.Prepare(); g.Tracks.Color?.Prepare(); }
        foreach (var m in Materials) foreach (var l in m.Layers) { l.Tracks.Alpha?.Prepare(); l.Tracks.Texture?.Prepare(); }
        foreach (var r in RibbonEmitters)
            foreach (var tr in new[] { r.Tracks.Visibility, r.Tracks.HeightAbove, r.Tracks.HeightBelow, r.Tracks.Alpha, r.Tracks.Color, r.Tracks.TextureSlot }) tr?.Prepare();
    }

    public MdxSequence? Sequence(string name) => Sequences.Find(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
}

public sealed class MdxSequence { public string Name { get; set; } = ""; public float StartMs { get; set; } public float EndMs { get; set; } public bool NonLooping { get; set; } }

public sealed class MdxLightDef { public string Name { get; set; } = ""; public float[] Pivot { get; set; } = { 0, 0, 0 }; public float[] Color { get; set; } = { 1, 1, 1 }; public float Intensity { get; set; } = 1f; public float AttenuationEnd { get; set; } = 6f; }

public sealed class MdxLayerDef
{
    public int FilterMode { get; set; }
    public string? Texture { get; set; }
    public bool TwoSided { get; set; }
    public bool Unshaded { get; set; }
    public bool NoDepthWrite { get; set; }
    public float Alpha { get; set; } = 1f;
    public MdxLayerTracks Tracks { get; set; } = new();
}

public sealed class MdxLayerTracks { public MdxTrack? Alpha { get; set; } public MdxTrack? Texture { get; set; } }

public sealed class MdxGeosetTracks { public MdxTrack? Alpha { get; set; } public MdxTrack? Color { get; set; } }

/// <summary>Hoạt hoạ độ mờ/màu của từng geoset (mỗi phần lưới trong model); thứ tự trùng thứ tự các mặt lưới trong glb.</summary>
public sealed class MdxGeosetDef
{
    public int Index { get; set; } public int MaterialId { get; set; } public float Alpha { get; set; } = 1f;
    public float[] Color { get; set; } = { 1, 1, 1 }; public bool UseColor { get; set; }
    public MdxGeosetTracks Tracks { get; set; } = new();
}

public sealed class MdxMaterialDef { public int Index { get; set; } public List<MdxLayerDef> Layers { get; set; } = new(); }

public sealed class MdxParticleTracks
{
    public MdxTrack? EmissionRate { get; set; } public MdxTrack? Visibility { get; set; } public MdxTrack? Speed { get; set; }
    public MdxTrack? Latitude { get; set; } public MdxTrack? Gravity { get; set; } public MdxTrack? Variation { get; set; }
    public MdxTrack? Width { get; set; } public MdxTrack? Length { get; set; }
}

public sealed class MdxParticleDef
{
    public string Name { get; set; } = "";
    public int ObjectId { get; set; }
    public float[] Pivot { get; set; } = { 0, 0, 0 };
    public float Speed { get; set; } public float Variation { get; set; } public float Latitude { get; set; } public float Gravity { get; set; }
    public float Lifespan { get; set; } = 1f; public float EmissionRate { get; set; } public float Width { get; set; } public float Length { get; set; }
    public int FilterMode { get; set; } public int Rows { get; set; } = 1; public int Columns { get; set; } = 1;
    public int HeadOrTail { get; set; } public float TailLength { get; set; } public float TimeMiddle { get; set; } = 0.5f;
    public int Squirt { get; set; }
    public bool LineEmitter { get; set; } public bool ModelSpace { get; set; } public bool XyQuad { get; set; }
    public string? Texture { get; set; }
    public float[][] SegmentColors { get; set; } = Array.Empty<float[]>();
    public int[] SegmentAlphas { get; set; } = Array.Empty<int>();
    public float[] SegmentScaling { get; set; } = Array.Empty<float>();
    public float[][] HeadIntervals { get; set; } = Array.Empty<float[]>();
    public float[][] TailIntervals { get; set; } = Array.Empty<float[]>();
    public MdxParticleTracks Tracks { get; set; } = new();
    public bool Head => HeadOrTail == 0 || HeadOrTail == 2;
    public bool Tail => HeadOrTail == 1 || HeadOrTail == 2;
}

public sealed class MdxRibbonTracks { public MdxTrack? Visibility { get; set; } public MdxTrack? HeightAbove { get; set; } public MdxTrack? HeightBelow { get; set; } public MdxTrack? Alpha { get; set; } public MdxTrack? Color { get; set; } public MdxTrack? TextureSlot { get; set; } }

public sealed class MdxRibbonDef
{
    public string Name { get; set; } = "";
    public int ObjectId { get; set; }
    public float[] Pivot { get; set; } = { 0, 0, 0 };
    public float HeightAbove { get; set; } public float HeightBelow { get; set; } public float Alpha { get; set; } = 1f;
    public float[] Color { get; set; } = { 1, 1, 1 };
    public float Lifespan { get; set; } = 1f; public float EmissionRate { get; set; } public float Gravity { get; set; }
    public int Rows { get; set; } = 1; public int Columns { get; set; } = 1; public int FilterMode { get; set; }
    public int TextureSlot { get; set; }
    public string? Texture { get; set; }
    public MdxRibbonTracks Tracks { get; set; } = new();
}

/// <summary>Một đường khoá thời gian MDX (mốc tính bằng ms trên trục thời gian chung của model).</summary>
public sealed class MdxTrack
{
    public int Interpolation { get; set; }
    public int GlobalSequenceId { get; set; } = -1;
    public List<float> Frames { get; set; } = new();
    public List<JsonElement> Values { get; set; } = new();
    private float[][] _v = Array.Empty<float[]>();

    internal void Prepare()
    {
        _v = new float[Values.Count][];
        for (int i = 0; i < Values.Count; i++)
        {
            var e = Values[i];
            if (e.ValueKind == JsonValueKind.Array) { var l = new List<float>(); foreach (var x in e.EnumerateArray()) l.Add(x.GetSingle()); _v[i] = l.ToArray(); }
            else _v[i] = new[] { e.GetSingle() };
        }
    }

    /// <summary>Lấy giá trị tại thời điểm tMs trong đoạn hoạt hoạ [seqStart, seqEnd]; false nếu đường khoá không có khoá nào trong đoạn đó.</summary>
    public bool TrySample(float tMs, float seqStart, float seqEnd, IList<float> globalSeqs, out float[] value)
    {
        value = Array.Empty<float>();
        if (Frames.Count == 0 || _v.Length != Frames.Count) return false;
        if (GlobalSequenceId >= 0 && GlobalSequenceId < globalSeqs.Count && globalSeqs[GlobalSequenceId] > 0) { tMs %= globalSeqs[GlobalSequenceId]; seqStart = 0; seqEnd = globalSeqs[GlobalSequenceId]; }
        int first = -1, last = -1;
        for (int i = 0; i < Frames.Count; i++)
            if (Frames[i] >= seqStart && Frames[i] <= seqEnd) { if (first < 0) first = i; last = i; }
        if (first < 0) return false;
        if (tMs <= Frames[first]) { value = _v[first]; return true; }
        int k = first;
        while (k < last && Frames[k + 1] <= tMs) k++;
        if (Interpolation == 0 || k >= last) { value = _v[k]; return true; }
        float f = (tMs - Frames[k]) / Math.Max(1e-3f, Frames[k + 1] - Frames[k]);
        var a = _v[k]; var b = _v[k + 1]; var o = new float[a.Length];
        for (int i = 0; i < o.Length; i++) o[i] = a[i] + (b[i] - a[i]) * f;
        value = o; return true;
    }
}
