using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Khung cho các chiêu trấn phái: nhiều lớp dùng lại (bụi, đá văng, tàn sáng bay xoáy, tia toả), sinh vật có hoạt hoạ,
/// và phép giữ hiệu ứng gắn người đứng yên hướng dù nhân vật xoay múa.
/// </summary>
public abstract class UltimatePreset : GuPreset
{
    protected override float Fleck => 0;
    private float _endAt = -1, _yaw = float.NaN;

    /// <summary>Độ dài khi không bị cắt ngang (giây), gồm cả lúc tắt.</summary>
    protected abstract float Seconds { get; }
    /// <summary>Thời gian tắt dần khi bị cắt ngang hay hết giờ.</summary>
    protected virtual float Outro => 0.6f;

    public override float Life => _endAt >= 0 ? _endAt + Outro : Math.Max(Seconds, Hold);
    public override bool FadesItself => true;
    public override void EndEarly(float t) { if (_endAt < 0) _endAt = t; }

    /// <summary>0..1: hiện trong intro giây, tắt trong Outro giây cuối.</summary>
    protected float Envelope(float t, float intro)
    {
        float off = _endAt >= 0 ? _endAt : Hold < 0 ? float.MaxValue : Life - Outro;
        return Smooth(t / intro) * (1 - Smooth((t - off) / Outro));
    }

    /// <summary>Hiệu ứng gắn người: giữ hướng lúc bắt đầu và cỡ mét thật.</summary>
    protected void Steady()
    {
        if (!Root.IsInsideTree()) return;
        if (float.IsNaN(_yaw)) _yaw = Root.GlobalRotation.Y;
        Root.GlobalBasis = new Basis(Vector3.Up, _yaw);
    }

    protected RelicPuppet Puppet(string model, int[] surfaces, PuppetLook look, string clip = "", float seed = 0) =>
        new(Root, model, surfaces, look with { Fade = true }, false, clip, seed);

    protected SolidBatch Dragons(int capacity, DragonLook look, float length, float girth, float wave, float coil = 0, float rise = 0)
    {
        var s = DragonBody.Batch(Root, capacity, look, length, girth, wave, coil, rise);
        Track(s);
        return s;
    }
}
