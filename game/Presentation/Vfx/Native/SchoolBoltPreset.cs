using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Cấu hình vật bay của một nhánh.</summary>
/// <param name="HalfLane">Nửa bề rộng làn trúng (mét).</param>
/// <param name="Count">Số vật thật trong đội hình.</param>
/// <param name="Size">Chiều dài mỗi vật.</param>
/// <param name="Fans">Số cung khí nén trước mũi.</param>
/// <param name="Tail">Độ dài đuôi khí (mét).</param>
/// <param name="Spread">Phần bề rộng làn mà đội hình chiếm (0..1).</param>
/// <param name="Crescent">Lưỡi khí cong ở đầu đạn: bán kính so với nửa làn; 0 = không.</param>
public sealed record BoltSpec(SectTone Tone, float HalfLane, Motif Motif = Motif.None, int Count = 1, float Size = 1.6f, float Height = 1.1f, int Fans = 3,
    float Tail = 3.2f, float Spread = 0.6f, float Spin = 0, float Crescent = 0, Motif Plume = Motif.None, int Plumes = 0, int Puffs = 4,
    float Light = 0, bool Zigzag = false);

/// <summary>
/// Vật bay của các nhánh: vật thật ở đầu, lưỡi khí cong hoặc cung khí nén phía trước, đuôi khí dài, vài cánh hoa hoặc lá cuốn theo.
/// Đuôi theo bladeFlight.js và furrows.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class SchoolBoltPreset : TravelPreset
{
    protected override float Fleck => 0;
    private readonly BoltSpec _s;
    private readonly MotifLot _things, _plumes;
    private readonly SolidBatch _tails;
    private readonly SolidBatch? _fans, _blade;
    private readonly BillboardBatch? _mist;
    private readonly DischargeMesh? _bolt;
    private readonly SparkBatch? _boltSparks;
    private readonly LightningDraw? _lightning;
    private readonly OmniLight3D? _light;

    public SchoolBoltPreset(BoltSpec spec) : base(0.35f)
    {
        _s = spec;
        var c = spec.Tone;
        _things = Motifs(spec.Motif, c, Math.Max(1, spec.Count));
        _plumes = Motifs(spec.Plume, c, Math.Max(1, Budget.Count(spec.Plumes) / 3));
        _tails = Tails(3 * spec.Count + 8, c.Mid, c.High);
        if (spec.Fans > 0) _fans = Qi(spec.Fans, c.Qi, 0.28f, name: "Pressure");
        if (spec.Crescent > 0) _blade = Slashes(3, c.Slash);
        if (spec.Puffs > 0) _mist = Mist(spec.Puffs, c.Mist, c.High);
        if (spec.Zigzag)
        {
            _bolt = AddDischarge(NativePalette.Thunder);
            _boltSparks = Dust(60);
            _lightning = new LightningDraw(_bolt, _boltSparks, Budget, NativePalette.Thunder);
        }
        if (spec.Light > 0) _light = AddLight(c.Mid, spec.Light);
    }

    protected override void Fly(float t, float gain)
    {
        var rng = new VfxStream(Seed, 621);
        float open = _s.Count == 1 ? 1 : 0.3f + 0.7f * Smooth(Travelled / 3.5f);
        for (int i = 0; i < _s.Count; i++)
        {
            float w = _s.Count == 1 ? 0 : i / (_s.Count - 1f) * 2 - 1, s = rng.Next(), q = rng.Next();
            var tip = new Vector3(0.45f * _s.Size - 0.9f * w * w * _s.Spread - 0.5f * (_s.Count > 3 ? s : 0), _s.Height + (_s.Count > 1 ? 0.5f * (q - 0.5f) : 0) + 0.03f * MathF.Sin(t * 23 + i), w * _s.HalfLane * _s.Spread * open);
            _things.Put(tip, Vector3.Right, _s.Size, i * 0.137f + Seed % 9 * 0.1f, 0.9f * gain, gain, t * _s.Spin + i);
            Trail(_tails, tip, Vector3.Right, Math.Min(Travelled + 0.5f, _s.Tail), 0.34f + 0.12f * _s.Size, 0.8f * gain);
            Trail(_tails, tip + Vector3.Right * 0.1f, Vector3.Right, Math.Min(Travelled + 0.5f, _s.Tail * 0.5f), 0.8f + 0.2f * _s.Size, 0.35f * gain);
        }
        for (int i = 0; i < 2 && _s.HalfLane > 1; i++)
        {
            // Hai vệt gió ở hai mép cho thấy bề rộng làn trúng.
            float w = i * 2 - 1, k = rng.Next();
            Trail(_tails, new Vector3(-0.2f - 1.1f * w * w, 0.25f + (_s.Height + 0.5f) * k, w * _s.HalfLane * 0.96f), Vector3.Right, Math.Min(Travelled + 0.3f, _s.Tail * (0.4f + 0.5f * k)), 0.2f, 0.38f * gain);
        }
        int fans = Math.Min(_s.Fans, 2);
        for (int i = 0; i < fans; i++)
        {
            float u = fans == 1 ? 0 : i / (fans - 1f) * 2 - 1, r = Math.Max(0.7f, _s.HalfLane * 0.95f);
            Arc(_fans!, new Vector3(-r * 0.55f, _s.Height, 0), new Basis(Vector3.Right, u * 1.15f), 0, 1.7f, r, 0.2f, 0.36f * gain, 0.24f + 0.08f * MathF.Sin(t * 13 + i), i * 0.17f);
        }
        for (int i = 0; i < 2 && _blade != null; i++)
        {
            // Lưỡi khí cong: bụng lưỡi quay về trước, hai mũi vuốt ra sau; bản sau mờ dần.
            float r = _s.HalfLane * _s.Crescent;
            SlashTrail.Emit(_blade, new Vector3(0.4f - r - 0.45f * i, _s.Height + 0.06f * i, 0), Vector3.Right, new Basis(Vector3.Right, 0.2f * (i - 1)) * Vector3.Back, 2.5f, r, 0.6f + 0.15f * r, 1, 0.08f + 0.2f * i, (0.95f - 0.55f * i) * gain, i * 0.21f);
        }
        for (int i = 0; i < _s.Puffs; i++)
        {
            float k = (rng.Next() + t * 1.2f) % 1, back = 0.5f + _s.Tail * k;
            if (back < Travelled + 0.3f) _mist!.Emit(new Vector3(-back, 0.35f + 0.5f * k, (rng.Next() * 2 - 1) * _s.HalfLane * 0.7f), 0.9f + 1.1f * k, 1, new Color(i * 0.2f, 0.3f * gain * (1 - k) * Smooth(k * 6), k, 0));
        }
        for (int i = 0, n = Budget.Count(_s.Plumes) / 3; i < n; i++)
        {
            float k = (rng.Next() + t * 0.9f) % 1, s = rng.Next(), a = rng.Next() * MathF.Tau + t * 7, back = k * _s.Tail * 1.5f, r = _s.HalfLane * (0.25f + 0.6f * k);
            if (back > Travelled + 0.4f) continue;
            _plumes.Put(new Vector3(0.3f - back, Math.Max(0.1f, _s.Height + 0.7f * r * MathF.Sin(a) * Math.Min(1, 1.2f / r)), r * MathF.Cos(a)), new Vector3(MathF.Sin(s * 40 + t * 6), MathF.Cos(s * 20 + t * 5), 0.6f), 0.22f + 0.2f * s, s, 1, gain * Smooth((1 - k) * 4), s * 7 + t * 4);
        }
        if (_lightning != null)
        {
            _bolt!.Reset();
            _lightning.Begin(t);
            for (int i = 0; i < 3; i++)
            {
                float beat = t * 11 + i * 0.33f, a = (Seed + (uint)(MathF.Floor(beat) * 7 + i * 31)) % 628 / 100f;
                var from = new Vector3(0.4f - i * 0.8f, _s.Height + 0.3f, 0);
                _lightning.Strike(new StrikeShot(from, from + new Vector3(-0.7f, -_s.Height + 0.1f, MathF.Sin(a) * _s.HalfLane * 0.9f), beat % 1 * 0.12f, 1, 0.12f, false, 0.4f * gain, Seed + (uint)MathF.Floor(beat) * 13 + (uint)i), 0);
            }
            _bolt.Flush();
        }
        if (_light != null) { _light.Position = Vector3.Up * _s.Height; _light.LightEnergy = 1.4f * gain; }
    }
}
