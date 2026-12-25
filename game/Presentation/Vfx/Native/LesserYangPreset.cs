using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Thiếu Dương Quyết: một nét bút lửa mảnh lướt sát đất, giống nét cam vàng của bản gốc. Bề ngang nét bằng làn trúng 3,1 m.
/// Chỉ có nét và đuôi; cố ý không thêm lửa, khói hay hạt.
/// </summary>
public sealed class LesserYangPreset : TravelPreset
{
    private const float HalfLane = 1.5625f;
    private readonly SolidBatch _stroke, _tail;

    public LesserYangPreset() : base(0.25f)
    {
        _stroke = Slashes(1, new(new("c23a08"), new("ff9a2a"), new("fff0b4")));
        _tail = Tails(1, new("ff8a24"), new("ffe9a8"));
    }

    protected override void Fly(float t, float gain)
    {
        const float height = 0.75f;
        var lean = new Basis(Vector3.Right, 0.16f * MathF.Sin(t * 5)) * Vector3.Back;
        SlashTrail.Emit(_stroke, new Vector3(0.5f - HalfLane, height, 0), Vector3.Right, lean, 2.5f, HalfLane, 0.55f, 1, 0.05f, gain, Seed % 7 * 0.13f);
        Trail(_tail, new Vector3(0.45f, height, 0), Vector3.Right, Math.Min(Travelled + 0.4f, 3.4f), 0.75f, 0.6f * gain);
    }
}
