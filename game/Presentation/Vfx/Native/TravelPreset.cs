using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Khung chung cho vật bay hoặc càn theo đường: nơi gọi kéo <see cref="NativePreset.Root"/> đi, lớp con vẽ quanh gốc với +X là hướng đi.
/// Tự đo quãng đã đi để đuôi và vết để lại không dài quá điểm xuất phát; tới đích thì tan dần chứ không co lại.
/// </summary>
public abstract class TravelPreset : GuPreset
{
    private readonly float _fade;
    private Vector3? _start;
    private float _ended = -1;

    protected TravelPreset(float fadeSeconds = 0.3f) => _fade = fadeSeconds;

    /// <summary>Quãng đã đi, tính theo mét của hiệu ứng (đã chia tỉ lệ).</summary>
    protected float Travelled { get; private set; }
    protected float Speed { get; private set; } = 10;
    /// <summary>Giây kể từ khi tới đích; âm khi còn đang đi.</summary>
    protected float Since { get; private set; } = -1;

    public override float Life => _ended < 0 ? 0.6f : _ended + _fade;
    public override bool FadesItself => true;
    public override void EndEarly(float t) { if (_ended < 0) _ended = t; }

    protected sealed override void Draw(float t)
    {
        if (_ended < 0 && Root.IsInsideTree())
        {
            _start ??= Root.GlobalPosition;
            Travelled = Root.GlobalPosition.DistanceTo(_start.Value) / Math.Max(0.01f, Root.GlobalBasis.Scale.X);
            if (t > 0.01f) Speed = Travelled / t;
        }
        Since = _ended < 0 ? -1 : t - _ended;
        Fly(t, Smooth(t / 0.08f) * (_ended < 0 ? 1 : 1 - Smooth(Since / _fade)));
    }

    /// <summary>gain: 0..1, đã gồm lúc hiện và lúc tan.</summary>
    protected abstract void Fly(float t, float gain);

    protected SolidBatch Tails(int capacity, Color mid, Color high, string name = "Tails")
    {
        var s = Shaded(capacity, ElementMeshes.Stroke, VolleyPreset.Tail, name, 2);
        s.Material.SetShaderParameter("mid", mid);
        s.Material.SetShaderParameter("high", high);
        return s;
    }

    /// <summary>Một vệt thẳng: đầu vệt ở head, kéo ngược hướng dir.</summary>
    protected static void Trail(SolidBatch batch, Vector3 head, Vector3 dir, float length, float width, float power)
    {
        if (length < 0.05f || power < 0.01f) return;
        var x = dir.Normalized();
        var y = x.Cross(Mathf.Abs(x.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        batch.Emit(new Transform3D(new Basis(x * length, y * width, x.Cross(y) * width), head), new Color(0, power, 0, 0));
    }

    protected BillboardBatch Flames(int capacity, Color core, Color body, Color tip, float intensity = 2.2f)
    {
        var b = Boards(capacity, ElementShaders.Flame, "Flames", 1);
        b.Material.SetShaderParameter("core", core);
        b.Material.SetShaderParameter("body", body);
        b.Material.SetShaderParameter("tip", tip);
        b.Material.SetShaderParameter("intensity", intensity);
        return b;
    }
}
