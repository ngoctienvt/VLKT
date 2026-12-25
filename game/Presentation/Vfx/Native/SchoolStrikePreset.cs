using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Cách vật thật đi vào đòn.</summary>
public enum StrikeMove
{
    /// <summary>Vung ngang quanh tâm.</summary>
    Sweep,
    /// <summary>Bổ từ trên xuống.</summary>
    Slam,
    /// <summary>Đâm từ rìa vào tâm.</summary>
    Converge,
    /// <summary>Bung từ tâm ra rìa.</summary>
    Burst,
    /// <summary>Mọc từ đất lên.</summary>
    Rise,
    /// <summary>Rơi rải rác khắp vùng.</summary>
    Rain,
    /// <summary>Các nhát chéo nhau qua thân.</summary>
    Cross,
    /// <summary>Đâm thẳng theo hướng mặt (+X).</summary>
    Thrust,
}

/// <summary>Cấu hình một đòn tại chỗ.</summary>
/// <param name="Radius">Mép vùng trúng (mét).</param>
/// <param name="Hit">Giây chạm.</param>
/// <param name="Arcs">Số vệt chém / vệt khí.</param>
/// <param name="Fronts">Số cung khí lan ra mép vùng.</param>
/// <param name="Plumes">Số cánh hoa/lông/lá bay kèm.</param>
/// <param name="Lift">Độ cao tâm đòn khi đặt trên mặt đất.</param>
public sealed record StrikeSpec(SectTone Tone, float Radius, StrikeMove Move, Motif Motif = Motif.None, int Count = 0, float Size = 1.6f,
    float Hit = 0.12f, float Seconds = 1.1f, int Arcs = 3, int Fronts = 0,
    Motif Plume = Motif.None, int Plumes = 0, int Vans = 0, int Puffs = 6, float Lift = 1.1f, float Light = 0);

/// <summary>
/// Đòn đánh tại chỗ của các nhánh: vật thật vào đòn theo <see cref="StrikeMove"/>, vệt chém bám quỹ đạo, chạm thì cung khí lan ra mép vùng, bụi mỏng, rồi tan.
/// Gắn trên ngực người trúng thì tự bỏ các lớp mặt đất. Vệt và mảnh văng theo ribbonSlash.js và fractureDebris.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class SchoolStrikePreset : GuPreset
{
    protected override float Fleck => 0;
    private readonly StrikeSpec _s;
    private readonly MotifLot _things, _plumes;
    private readonly SolidBatch? _slash, _front;
    private readonly BillboardBatch? _mist, _van;
    private readonly OmniLight3D? _light;

    public SchoolStrikePreset(StrikeSpec spec)
    {
        _s = spec;
        var c = spec.Tone;
        _things = Motifs(spec.Count > 0 ? spec.Motif : Motif.None, c, Math.Max(1, spec.Count));
        _plumes = Motifs(spec.Plume, c, Math.Max(1, Budget.Count(spec.Plumes) / 3));
        if (spec.Arcs > 0) _slash = Slashes(spec.Arcs, c.Slash);
        if (spec.Fronts > 0) _front = Qi(spec.Fronts, c.Qi, 0.10f, name: "Front");
        if (spec.Puffs > 0) _mist = Mist(spec.Puffs, c.Mist, c.High);
        if (spec.Vans > 0) _van = Boards(spec.Vans, Dharma.Van, "Van", 3);
        if (spec.Light > 0) _light = AddLight(c.Mid, spec.Light);
    }

    public override float Life => _s.Seconds;

    protected override void Draw(float t)
    {
        bool body = CarriedAt() > 0.3f;
        float age = t - _s.Hit, fade = 1 - Smooth((t - _s.Seconds * 0.55f) / (_s.Seconds * 0.42f));
        var hub = body ? Vector3.Zero : Vector3.Up * _s.Lift;
        // Đòn nhỏ trúng thân: kéo về phía người xem để không chìm trong người trúng.
        if (_s.Radius < 2.2f && _s.Lift > 0) hub += View().Item2 * 0.7f;
        if (_light != null) { _light.Position = hub + Vector3.Up * 0.6f; _light.LightEnergy = age < 0 ? 0.3f : 1.7f * MathF.Exp(-4.5f * age); }
        Things(t, age, fade, hub, body);
        Swings(t, hub);
        float push = age <= 0 ? 0 : 1 - MathF.Pow(1 - Sat(age / 0.4f), 3);
        int fronts = Math.Min(_s.Fronts, 3);
        for (int i = 0; i < fronts && age > 0; i++)
            Arc(_front!, (body ? Vector3.Zero : Vector3.Up * 0.25f) + Vector3.Up * (0.14f * (i % 3)), new Basis(new Vector3(MathF.Cos(i * 2.1f), 0, MathF.Sin(i * 2.1f)), 0.05f), i * MathF.Tau / fronts + Seed % 6, 1.3f + 0.3f * i, _s.Radius * push * (0.93f + 0.035f * (i % 3)), 0.3f, 0.75f * fade, 0.2f + 0.6f * Sat(age / 0.6f), i * 0.17f);
        if (_mist != null && !body) Billow(_mist, _s.Radius * 0.25f, _s.Radius * 0.95f, _s.Puffs, age, _s.Seconds * 0.8f, 0.8f + 0.2f * _s.Radius, 0.36f, 7);
        Loose(t, age, fade, hub, body);
    }

    private void Things(float t, float age, float fade, Vector3 hub, bool body)
    {
        var rng = new VfxStream(Seed, 601);
        for (int i = 0; i < _s.Count; i++)
        {
            float s = rng.Next(), q = rng.Next(), a = (i + 0.5f * s) * MathF.Tau / _s.Count + Seed % 6, late = 0, size = _s.Size * (0.85f + 0.3f * q);
            var o = Radial(a, 0, 1);
            Vector3 tip, along;
            float shown, power = 0.4f + MathF.Exp(-7 * Math.Max(0, age));
            switch (_s.Move)
            {
                case StrikeMove.Sweep:
                {
                    float turn = a - 2.6f * MathF.PI * (1 - MathF.Exp(-4.5f * t)), r = Math.Min(_s.Radius, size + 0.6f);
                    along = Radial(turn, 0.12f + 0.22f * ((i % 3) - 1), 1);
                    tip = hub + along * r;
                    shown = Smooth(t / 0.06f) * (1 - Smooth((t - 0.45f) / 0.25f));
                    break;
                }
                case StrikeMove.Slam:
                {
                    late = 0.05f * i;
                    float k = Sat((t - late) / Math.Max(0.05f, _s.Hit));
                    var at = _s.Count == 1 ? Vector3.Zero : o * _s.Radius * (0.35f + 0.45f * s);
                    along = (Vector3.Down + o * 0.25f).Normalized();
                    tip = at + Vector3.Up * ((body ? 0 : 0.05f) + 5 * (1 - k * k)) - along * 0;
                    shown = Smooth((t - late) / 0.05f) * fade;
                    break;
                }
                case StrikeMove.Converge:
                {
                    late = 0.04f * (i % 4);
                    float k = Sat((t - late) / Math.Max(0.06f, _s.Hit));
                    along = (-o + Vector3.Down * 0.25f).Normalized();
                    tip = hub - along * Mathf.Lerp(Math.Max(2.2f, _s.Radius), 0.12f, k * k);
                    shown = Smooth((t - late) / 0.05f) * (1 - Smooth((age - 0.12f - late) / 0.25f));
                    break;
                }
                case StrikeMove.Burst:
                {
                    float k = Sat(age / 0.5f);
                    along = (o + Vector3.Up * (0.1f + 0.5f * s)).Normalized();
                    tip = hub + along * (0.4f + (_s.Radius - 0.4f) * (1 - MathF.Pow(1 - k, 2.4f)));
                    shown = age < 0 ? 0 : 1 - Smooth((k - 0.65f) / 0.35f);
                    break;
                }
                case StrikeMove.Rise:
                {
                    float r = _s.Radius * MathF.Sqrt((i + 0.4f) / _s.Count) * 0.92f;
                    late = 0.10f * r / Math.Max(1, _s.Radius);
                    float k = Smooth((age - late) / 0.13f);
                    a = i * 2.39996f + Seed % 6;
                    o = Radial(a, 0, 1);
                    along = (Vector3.Up + o * (0.18f + 0.3f * s)).Normalized();
                    tip = o * r + Vector3.Up * (-0.15f) + along * size * k;
                    shown = k * fade;
                    break;
                }
                case StrikeMove.Rain:
                {
                    float r = _s.Radius * MathF.Sqrt(rng.Next()) * 0.95f;
                    late = (_s.Seconds - 0.65f) * s;
                    float k = Sat((t - late) / 0.24f), landed = t - late - 0.24f;
                    along = (Vector3.Down + new Vector3(0.22f, 0, 0.1f)).Normalized();
                    tip = Radial(i * 2.39996f, 0.02f, r) - along * (6.5f * (1 - k));
                    shown = t < late ? 0 : Smooth((t - late) / 0.05f) * (1 - Smooth((landed - 0.15f) / 0.3f));
                    power = 0.4f + (landed > 0 ? MathF.Exp(-8 * landed) : 0.6f);
                    break;
                }
                case StrikeMove.Thrust:
                {
                    late = 0.05f * i;
                    float k = Sat((t - late) / Math.Max(0.06f, _s.Hit)), back = Smooth((t - late - _s.Hit - 0.12f) / 0.25f);
                    along = new Vector3(1, 0.12f * (s - 0.5f), 0.5f * (q - 0.5f)).Normalized();
                    tip = hub + along * (_s.Radius * k - 1.1f * back) + new Vector3(0, 0.7f * (s - 0.5f), 0.9f * (q - 0.5f));
                    shown = Smooth((t - late) / 0.05f) * (1 - back);
                    break;
                }
                default:
                {
                    late = 0.05f * i;
                    float k = Sat((t - late) / 0.2f) * 2 - 1;
                    along = (o * (i % 2 == 0 ? 1 : -1) + Vector3.Down * 0.7f).Normalized();
                    tip = hub + along * (k * 1.6f + 0.5f * size);
                    shown = t < late ? 0 : 1 - Smooth((t - late - 0.16f) / 0.16f);
                    break;
                }
            }
            _things.Put(tip, along, size, i * 0.137f, power, shown, i * 1.3f);
        }
    }

    private void Swings(float t, Vector3 hub)
    {
        if (_slash == null) return;
        var rng = new VfxStream(Seed, 607);
        var (up, toward) = View();
        var right = up.Cross(toward).Normalized();
        for (int i = 0; i < _s.Arcs; i++)
        {
            float late = _s.Move is StrikeMove.Cross or StrikeMove.Thrust ? 0.07f * i : 0.03f * i, s = rng.Next(), swept = Sat((t - late) / 0.15f), gone = Smooth((t - late - 0.16f) / 0.34f);
            if (_s.Move == StrikeMove.Sweep)
            {
                float a = Seed % 6 + i * MathF.Tau / _s.Arcs - t * 2.4f, r = _s.Radius * (0.98f - 0.2f * (i % 3));
                var o = Radial(a, 0.06f * ((i % 3) - 1), 1);
                SlashTrail.Emit(_slash, hub + Vector3.Up * (0.28f * ((i % 3) - 1)), o, new Vector3(MathF.Sin(a), 0, -MathF.Cos(a)), 2.1f, r, 0.35f + 0.12f * _s.Radius, swept, gone, 0.9f, s);
            }
            else if (_s.Move == StrikeMove.Slam)
            {
                float a = Seed % 6 + i * MathF.PI / _s.Arcs, r = Math.Min(3.4f, 0.8f + 0.55f * _s.Radius);
                var o = (Radial(a, 0, 1) * 0.75f + Vector3.Up).Normalized();
                SlashTrail.Emit(_slash, hub + Vector3.Up * 0.2f, o, o.Cross(Radial(a + 1.57f, 0, 1)), 2.6f, r, 0.6f, swept, gone, 0.85f, s);
            }
            else
            {
                // Nhát chém qua thân, luôn mở mặt về phía người xem.
                float a = (i % 2 == 0 ? 0.7f : 2.4f) + 0.5f * (s - 0.5f), r = Math.Clamp(_s.Radius * 0.75f, 1.0f, 2.6f);
                var dir = (right * MathF.Cos(a) + up * MathF.Sin(a)).Normalized();
                var side = toward.Cross(dir).Normalized();
                SlashTrail.Emit(_slash, hub - side * r * 0.72f, side, i % 2 == 0 ? dir : -dir, 1.7f, r, 0.5f, swept, gone, 0.9f, s);
            }
        }
    }

    private void Loose(float t, float age, float fade, Vector3 hub, bool body)
    {
        var rng = new VfxStream(Seed, 613);
        for (int i = 0, n = Budget.Count(_s.Plumes) / 3; i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, s = rng.Next(), far = _s.Radius * (0.35f + 0.6f * rng.Next()), k = 1 - MathF.Exp(-3.2f * Math.Max(0, age));
            var at = hub + Radial(a + 0.9f * k, (0.9f * s + 0.5f) * k * 1.6f - 1.1f * age * age, far * k);
            if (!body && at.Y < 0.05f) at.Y = 0.05f;
            var along = new Vector3(MathF.Sin(s * 40 + t * 5), 0.5f * MathF.Cos(s * 23 + t * 4), MathF.Cos(s * 31 + t * 5));
            _plumes.Put(at, along, 0.3f + 0.25f * s, s, 1, Smooth(age / 0.06f) * fade, s * 9 + t * 3);
        }
        for (int i = 0; i < _s.Vans && age > 0; i++)
        {
            float a = i * MathF.Tau / _s.Vans + Seed % 6, r = _s.Vans == 1 ? 0 : _s.Radius * 0.62f, rise = 1.5f * (1 - MathF.Exp(-2.4f * age));
            _van!.Emit(hub + Radial(a, rise, r), (_s.Vans == 1 ? 1.7f : 0.85f) * (1 + 0.35f * MathF.Exp(-14 * age)), 1, new Color(i * 0.2f, Smooth(age / 0.08f) * fade, 0, 0));
        }
    }
}
