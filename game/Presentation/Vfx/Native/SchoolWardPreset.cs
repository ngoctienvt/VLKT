using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Cách vật thật bay quanh người.</summary>
public enum WardFlight
{
    /// <summary>Đi vòng quanh ở ngang thân.</summary>
    Orbit,
    /// <summary>Xoáy từ chân lên đầu.</summary>
    Spiral,
    /// <summary>Đứng vây quanh, mũi chĩa lên.</summary>
    Guard,
    /// <summary>Rơi lả tả từ trên xuống.</summary>
    Fall,
}

/// <summary>Cấu hình hào quang quanh người (tự hỗ trợ, gồng chiêu, điệu múa, buff kéo dài).</summary>
/// <param name="Radius">Bán kính vùng của chiêu; vật và khí trải tới đây.</param>
/// <param name="Seconds">Độ dài khi nơi gọi không ấn định thời gian giữ.</param>
/// <param name="Beat">Nhịp gây tác dụng (giây): mỗi nhịp khí và vật bung ra mép vùng; 0 = không có nhịp.</param>
/// <param name="Bell">Độ rõ của vòm khí ôm người; 0 = không.</param>
/// <param name="Calm">Buff kéo dài: giảm mật độ và độ sáng để không che nhân vật.</param>
public sealed record WardSpec(SectTone Tone, float Radius = 1.6f, float Seconds = 1.6f, Motif Motif = Motif.None, int Count = 0, float Size = 0.6f, WardFlight Flight = WardFlight.Spiral,
    int Ribbons = 5, float Bell = 0, int Vans = 0, int Puffs = 5, float Beat = 0, float Turn = 2.4f, bool Calm = false,
    float Height = 2.6f, float Light = 0);

/// <summary>
/// Hào quang quanh người: dải khí nghiêng nhiều độ cao, vật thật bay theo <see cref="WardFlight"/>, vòm khí và hơi mỏng.
/// Luôn giữ thẳng đứng dù gắn vào xương. Dải khí theo groupWard.js và twinVortex.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class SchoolWardPreset : BodyPreset
{
    protected override float Fleck => 0;
    private readonly WardSpec _s;
    private readonly MotifLot _things;
    private readonly SolidBatch? _ribbons, _bell;
    private readonly BillboardBatch? _mist, _van;
    private readonly OmniLight3D? _light;
    private readonly int _count;
    private readonly float _size;
    private bool _ended;

    public SchoolWardPreset(WardSpec spec)
    {
        _s = spec;
        var c = spec.Tone;
        _things = Motifs(spec.Motif, c, Math.Max(1, spec.Count));
        // Cánh hoa, lá: ít mà to để đọc ra từng cánh, không thành vụn.
        _count = _things.Light ? (spec.Count + 1) / 2 : spec.Count;
        _size = _things.Light ? spec.Size * 1.5f : spec.Size;
        if (spec.Ribbons > 0) _ribbons = Qi(spec.Ribbons * 2, c.Qi, spec.Radius > 3 ? 0.08f : 0.13f, sweep: true, name: "Ribbons");
        if (spec.Bell > 0)
        {
            _bell = Shaded(1, SongMeshes.Dome, Dharma.Bell, "Bell", 1);
            _bell.Material.SetShaderParameter("deep", c.Mid);
            _bell.Material.SetShaderParameter("high", c.High);
        }
        if (spec.Puffs > 0) _mist = Mist(spec.Puffs, c.Mist, c.High);
        if (spec.Vans > 0) _van = Boards(spec.Vans, Dharma.Van, "Van", 3);
        if (spec.Light > 0) _light = AddLight(c.Mid, spec.Light);
    }

    public override bool FadesItself => true;
    public override float Life => _ended ? base.Life : Math.Max(Hold, _s.Seconds);
    public override void EndEarly(float t) { _ended = true; base.EndEarly(t); }

    protected override void DrawBody(float t, float shown)
    {
        // Gắn vào xương ngực hoặc đầu thì hạ gốc về chân; luôn đứng thẳng.
        KeepUpright();
        float ground = -CarriedAt();
        float env = _ended || Hold is > 0 or < 0 ? shown : shown * (1 - Smooth((t - _s.Seconds + 0.5f) / 0.5f));
        var foot = Vector3.Up * ground;
        float calm = _s.Calm ? 0.6f : 1, beat = _s.Beat > 0 && t >= _s.Beat ? t % _s.Beat : -1, pulse = beat < 0 ? 0 : MathF.Exp(-4 * beat);
        pulse = Math.Max(pulse, ProcAt < 0 ? 0 : MathF.Exp(-4 * (t - ProcAt)));
        Things(t, env, foot, beat);
        int ribbons = Math.Min(_s.Ribbons, 3);
        for (int i = 0; i < ribbons; i++)
        {
            float k = (t * 0.45f + i / (float)ribbons) % 1, near = 0.75f + 0.12f * (i % 3);
            var tilt = new Basis(new Vector3(MathF.Cos(i * 1.9f), 0, MathF.Sin(i * 1.9f)), 0.16f);
            Arc(_ribbons!, foot + Vector3.Up * (0.15f + (_s.Height - 0.3f) * k), tilt, t * _s.Turn * 1.6f + i * 2.3f, 2.2f, near * (1.25f - 0.35f * k), 0.34f, 0.85f * calm * env * MathF.Sin(k * MathF.PI), 0.2f, i * 0.17f);
            if (_s.Radius > 2)
                Arc(_ribbons!, foot + Vector3.Up * (0.2f + 0.3f * (i % 3)), tilt * new Basis(Vector3.Right, 0), t * _s.Turn * 0.7f + i * 1.8f, 1.5f, _s.Radius * (0.55f + 0.42f * i / Math.Max(1, ribbons - 1f)), 0.25f, (0.5f + 0.35f * pulse) * calm * env, 0.2f, i * 0.23f);
        }
        _bell?.Emit(new Transform3D(Basis.FromScale(new Vector3(1.05f, _s.Height, 1.05f) * (1 + 0.05f * pulse)), foot), new Color(0.4f, (_s.Bell + 0.6f * pulse) * env, 0, 0));
        Air(t, env, calm, foot);
        if (_light != null) { _light.Position = foot + Vector3.Up * 1.5f; _light.LightEnergy = (0.8f + 0.8f * pulse) * calm * env; }
    }

    private void Things(float t, float env, Vector3 foot, float beat)
    {
        var rng = new VfxStream(Seed, 631);
        for (int i = 0; i < _count; i++)
        {
            float s = rng.Next(), q = rng.Next(), size = _size * (0.8f + 0.4f * q), a = i * MathF.Tau / _count, r, y, seen = env;
            Vector3 along;
            bool wide = _s.Radius > 2;
            switch (_s.Flight)
            {
                case WardFlight.Orbit:
                    r = wide ? _s.Radius * (0.35f + 0.6f * s) : _s.Radius;
                    a = a * 1.0f - t * _s.Turn * (wide ? 1.4f / (0.7f + 0.3f * r) : 1);
                    y = 1.1f + 0.35f * MathF.Sin(t * 2.1f + i * 1.7f) + (wide ? 0.9f * (q - 0.4f) : 0);
                    along = new Vector3(MathF.Sin(a), 0.15f * MathF.Cos(t * 3 + i), -MathF.Cos(a));
                    break;
                case WardFlight.Guard:
                    r = _s.Radius;
                    a -= t * _s.Turn * 0.35f;
                    y = 0.55f + size + 0.1f * MathF.Sin(t * 2.3f + i * 1.9f);
                    along = Vector3.Up + Radial(a, 0, 0.12f);
                    break;
                case WardFlight.Fall:
                {
                    float k = (s + t * 0.4f) % 1;
                    r = _s.Radius * MathF.Sqrt(q) * 0.96f;
                    a = i * 2.39996f + 0.5f * MathF.Sin(t + i);
                    y = (_s.Height + 1.6f) * (1 - k);
                    along = _things.Light ? new Vector3(MathF.Sin(s * 40 + t * 3), -0.3f, MathF.Cos(s * 31 + t * 3)) : Vector3.Down;
                    seen *= Smooth(k * 7) * Smooth((1 - k) * 6);
                    break;
                }
                default:
                {
                    float k = (s + t * 0.42f) % 1;
                    r = Math.Min(_s.Radius, 1.9f) * (0.55f + 0.45f * q) * (1.15f - 0.45f * k);
                    if (wide && i % 2 == 0) r = _s.Radius * (0.4f + 0.55f * q);
                    a = a - t * _s.Turn - 3 * k;
                    y = 0.1f + _s.Height * k * (r > 2 ? 0.55f : 1);
                    along = new Vector3(MathF.Sin(a), 0.5f, -MathF.Cos(a));
                    seen *= MathF.Sin(k * MathF.PI);
                    break;
                }
            }
            if (beat >= 0 && wide) r += (_s.Radius * 0.95f - r) * 0.5f * MathF.Sin(Sat(beat / 0.7f) * MathF.PI);
            _things.Put(foot + Radial(a, y, r), along, size, s, 0.6f, seen, _things.Light && _s.Flight != WardFlight.Orbit ? s * 9 + t * 3 : 0);
        }
    }

    private void Air(float t, float env, float calm, Vector3 foot)
    {
        var rng = new VfxStream(Seed, 641);
        for (int i = 0; i < _s.Vans; i++)
        {
            float k = (t * 0.4f + i / (float)_s.Vans) % 1;
            _van!.Emit(foot + Radial(i * 2.4f + t * 0.9f, 0.3f + _s.Height * k, 1.1f + 0.3f * (i % 2)), 0.45f + 0.12f * (i % 3), 1, new Color(i * 0.2f, 0.85f * calm * env * MathF.Sin(k * MathF.PI), 0, 0));
        }
        for (int i = 0; i < _s.Puffs; i++)
        {
            float a = i * 2.39996f + 0.4f * t, r = i < _s.Puffs || _s.Radius < 2 ? 0.7f + 0.5f * rng.Next() : _s.Radius * (0.4f + 0.5f * rng.Next());
            _mist!.Emit(foot + Radial(a, 0.25f, r), 1.1f + 0.14f * _s.Radius, 1, new Color(i * 0.21f, 0.17f * calm * env, 0.4f, 0));
        }
    }
}
