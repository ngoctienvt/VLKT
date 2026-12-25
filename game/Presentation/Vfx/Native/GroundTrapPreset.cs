using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <param name="Radius">Vùng trúng khi bẫy sập (mét).</param>
/// <param name="Teeth">Số răng / kim của bẫy.</param>
/// <param name="Lean">Răng ngả ra ngoài (dương) hay chụm vào trong (âm) khi nằm chờ.</param>
/// <param name="Pole">Có cột phướn ở giữa.</param>
public sealed record TrapSpec(SectTone Tone, float Radius, Motif Motif, int Teeth, float Size, float Lean = 0.5f, bool Pole = false);

/// <summary>
/// Cạm bẫy Đường Môn: lúc chờ là vòng răng thép nhỏ nửa chìm dưới đất, thoảng khí độc; khi <see cref="EndEarly"/> (bẫy sập) thì răng bật tung,
/// khí nổ ra đúng tới mép vùng trúng. Nơi gọi tự bỏ hình khi bẫy hết hạn mà không sập.
/// </summary>
public sealed class GroundTrapPreset : GuPreset
{
    protected override float Fleck => 0;
    private const float Burst = 1.3f;
    private readonly TrapSpec _s;
    private readonly MotifLot _teeth, _pole;
    private readonly SolidBatch _front, _rays;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _sparks;
    private float _sprung = -1;

    public GroundTrapPreset(TrapSpec spec)
    {
        _s = spec;
        _teeth = Motifs(spec.Motif, spec.Tone, spec.Teeth * 2);
        _pole = Motifs(spec.Pole ? Motif.Spear : Motif.None, spec.Tone, 1);
        _front = Qi(9, spec.Tone.Qi, 0.09f, name: "Front");
        _rays = Beams(16, spec.Tone.Mid, spec.Tone.High);
        _mist = Mist(12, spec.Tone.Mist, spec.Tone.High);
        _sparks = Dust(50);
    }

    public override bool FadesItself => true;
    public override float Life => _sprung < 0 ? 1 : _sprung + Burst;
    public override void EndEarly(float t) { if (_sprung < 0) _sprung = t; }

    protected override void Draw(float t)
    {
        float age = _sprung < 0 ? -1 : t - _sprung, set = Smooth(t / 0.35f), gone = age < 0 ? 0 : Smooth((age - 0.6f) / 0.6f);
        float snap = age < 0 ? 0 : 1 - MathF.Exp(-9 * age), breath = 0.5f + 0.5f * MathF.Sin(t * 2.2f);
        var rng = new VfxStream(Seed, 671);
        for (int i = 0; i < _s.Teeth * 2; i++)
        {
            bool inner = i >= _s.Teeth;
            float s = rng.Next(), a = i * MathF.Tau / _s.Teeth + (inner ? 0.35f : 0), size = _s.Size * (inner ? 0.65f : 1) * (0.85f + 0.3f * s) * (1 + 0.7f * snap);
            var o = Radial(a, 0, 1);
            float r = (inner ? 0.32f : 0.62f) + (_s.Radius * (0.55f + 0.35f * s) - 0.5f) * snap;
            var along = (Vector3.Up + o * (_s.Lean * (inner ? 0.5f : 1) + 0.5f * snap)).Normalized();
            float rise = 0.55f + 0.75f * snap - 0.6f * gone;
            _teeth.Put(o * r + along * size * rise, along, size, s, 0.25f + 0.2f * breath + (age < 0 ? 0 : MathF.Exp(-4 * age)), set * (1 - gone), s * 6);
        }
        _pole.Put(Vector3.Up * 1.7f * set, new Vector3(0.05f, 1, 0.03f), 1.7f, 0.3f, 0.5f + 0.3f * breath, set * (1 - gone));
        if (age < 0)
        {
            for (int i = 0; i < 5; i++)
                _mist.Emit(Radial(i * 1.26f + t * 0.3f, 0.2f, 0.5f), 0.8f, 1, new Color(i * 0.2f, 0.16f * set, 0.4f, 0));
            for (int i = 0; i < 3; i++)
                Arc(_front, Vector3.Up * (0.15f + 0.12f * i), new Basis(Vector3.Right, 0.1f * (i - 1)), t * 0.9f + i * 2.1f, 1.4f, 0.75f, 0.12f, (0.25f + 0.2f * breath) * set, 0.3f, i * 0.2f);
        }
        else
        {
            // Mảnh khí lệch tầm, lệch độ cao và nghiêng khác nhau: không bao giờ khép thành vòng.
            for (int i = 0; i < 9; i++)
            {
                float far = 0.5f + 0.5f * rng.Next(), turn = i * 2.4f + rng.Next();
                Arc(_front, Vector3.Up * (0.2f + 1.0f * rng.Next()), new Basis(Radial(turn, 0, 1), 0.5f * (rng.Next() - 0.5f)), turn, 0.35f + 0.3f * rng.Next(),
                    _s.Radius * far * snap, 0.32f, 0.7f * (1 - gone), 0.3f, i * 0.17f);
            }
            Radiate(_rays, Vector3.Up * 0.6f, _s.Radius, 16, age / 0.4f, 0.34f, 0.7f, 3);
            Billow(_mist, 0.6f, _s.Radius * 0.95f, 12, age, Burst, 1.2f + 0.2f * _s.Radius, 0.42f, 7);
        }
        for (int i = 0, n = age < 0 ? 12 : Budget.Count(50); i < n; i++)
        {
            float k = (rng.Next() + t * 0.35f) % 1, a = rng.Next() * MathF.Tau, r = age < 0 ? 0.7f * rng.Next() : _s.Radius * rng.Next() * snap;
            _sparks.Emit(Radial(a, 0.1f + (age < 0 ? 0.9f : 2) * k, r), Vector3.Up, 0.018f, 0.09f, _s.Tone.SparkB, 1.3f * set * (1 - gone) * MathF.Sin(k * MathF.PI));
        }
    }
}
