using System;
using Godot;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Rung camera bằng HOffset/VOffset theo "trauma" (độ rung = trauma², giảm 1.6/giây), nhiễu mượt thay vì nhảy ngẫu nhiên.
/// Một nút con trên mỗi camera; tự trả offset về 0 khi hết rung.
/// </summary>
public partial class CameraShaker : Node
{
    private const float MaxOffset = 0.45f;
    private float _trauma, _t;
    private Camera3D _cam = null!;

    public static CameraShaker For(Camera3D cam)
    {
        foreach (var c in cam.GetChildren()) if (c is CameraShaker s) return s;
        var shaker = new CameraShaker { Name = "CameraShaker", _cam = cam };
        cam.AddChild(shaker);
        return shaker;
    }

    public void Add(float trauma) => _trauma = Math.Min(1f, _trauma + trauma);

    public override void _Process(double delta)
    {
        if (_trauma <= 0) return;
        _t += (float)delta;
        _trauma = Math.Max(0, _trauma - (float)delta * 1.6f);
        float s = _trauma * _trauma * MaxOffset;
        _cam.HOffset = s * (MathF.Sin(_t * 37.1f) * 0.6f + MathF.Sin(_t * 61.7f + 1.3f) * 0.4f);
        _cam.VOffset = s * (MathF.Sin(_t * 41.3f + 2.1f) * 0.6f + MathF.Sin(_t * 67.9f) * 0.4f);
        if (_trauma <= 0) { _cam.HOffset = 0; _cam.VOffset = 0; }
    }
}
