using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>
/// Kiếm thật bay hoặc rơi, thay cho VDK_vodangkp (kiếm bay) và VDK_huyenvukiemtran (kiếm rơi) mà vẫn giữ dáng gốc.
/// Vệt sau kiếm theo barrage.js, tàn sáng theo bladeEmbers trong bladeFlight.js của Eteru (SunneV, Apache-2.0).
/// Gốc toạ độ ở mũi kiếm; nơi gọi lo đường bay, <see cref="EndEarly"/> là lúc kiếm tới đích.
/// </summary>
public sealed class RealSwordPreset : NativePreset
{
    private const float FlyLength = 2.3f, FallLength = 3.5f, PlantSeconds = 1.15f, SinkSeconds = 0.3f, FadeSeconds = 0.2f, Plunge = 0.17f;
    private static readonly SolidLook FrostSteel = new(new("b9cfe0"), new("5b8fb8"), new("7fdcff"), 0.6f, 0.22f, 4f);

    private readonly bool _falls;
    private readonly NativePalette _p = NativePalette.Water;
    private readonly SolidBatch _blade, _wake;
    private readonly SparkBatch _embers;
    private Vector3? _origin;
    private float _travelled, _speed = 15, _ended = -1;

    public RealSwordPreset(bool falls)
    {
        _falls = falls;
        _blade = AddSolids(1, ElementMeshes.Sword, FrostSteel, "Sword", falls);
        _wake = AddShaded(3, ElementMeshes.Stroke, VolleyPreset.Tail, "Wake", 2);
        _wake.Material.SetShaderParameter("mid", new Color("4a6cff"));
        _wake.Material.SetShaderParameter("high", _p.Core);
        _embers = AddSparks(22);
    }

    public override float Life => _ended < 0 ? 0.5f : _ended + (_falls ? PlantSeconds + SinkSeconds : FadeSeconds);
    public override bool FadesItself => true;
    public override void EndEarly(float t) { if (_ended < 0) _ended = t; }

    public override void Tick(float t)
    {
        if (_ended < 0 && Root.IsInsideTree())
        {
            _origin ??= Root.GlobalPosition;
            _travelled = Root.GlobalPosition.DistanceTo(_origin.Value) / Math.Max(0.01f, Root.GlobalBasis.Scale.X);
            if (t > 0.01f) _speed = _travelled / t;
        }
        float since = _ended < 0 ? 0 : t - _ended, born = Smooth(t / 0.06f);
        float trail = born * (1 - Smooth(since / FadeSeconds));
        _blade.Clear(); _wake.Clear(); _embers.Clear();
        if (_falls) Plant(t, since, born); else Fly(t, trail);
        Wake(t, trail);
        _blade.Flush(); _wake.Flush(); _embers.Flush();
    }

    /// <summary>Hướng mũi kiếm trong hệ của hiệu ứng: +X khi bay, xuống đất khi rơi.</summary>
    private Vector3 Heading => _falls ? Vector3.Down : Vector3.Right;

    private void Fly(float t, float gain)
    {
        if (gain < 0.01f) return;
        // Mỗi thanh lật mặt một góc riêng và xoáy chậm để lưỡi bắt sáng.
        float roll = Seed % 628 / 100f + t * 2.6f, girth = FlyLength * 0.9f * gain;
        var wide = new Vector3(0, MathF.Cos(roll), MathF.Sin(roll));
        var back = Vector3.Left;
        _blade.Emit(new Transform3D(new Basis(wide * girth, back * FlyLength, wide.Cross(back) * girth), Vector3.Zero), new Color(Seed % 97 / 97f, 0.85f * gain, 1, 0));
    }

    private void Plant(float t, float since, float born)
    {
        var rng = new VfxStream(Seed, 5);
        float lean = 0.05f + 0.13f * rng.Next(), around = rng.Next() * MathF.Tau, face = rng.Next() * MathF.Tau;
        float sink = Smooth((since - PlantSeconds) / SinkSeconds), strike = _ended < 0 ? 0 : MathF.Exp(-since * 7);
        // Đang rơi thì thẳng đứng; cắm xuống mới nghiêng, rung rồi đứng yên, cuối cùng chìm vào đất.
        float tilt = _ended < 0 ? 0 : lean * Smooth(since / 0.05f) + MathF.Sin(t * 68) * 0.07f * strike;
        var basis = new Basis(new Vector3(MathF.Cos(around), 0, MathF.Sin(around)), tilt) * new Basis(Vector3.Up, face);
        float down = _ended < 0 ? 0 : Plunge * FallLength * Smooth(since / 0.04f) + sink * FallLength;
        float girth = FallLength * 0.95f * born;
        _blade.Emit(new Transform3D(basis.Scaled(new Vector3(girth, FallLength, girth)), Vector3.Down * down),
            new Color(Seed % 97 / 97f, (_ended < 0 ? 0.9f : 0.12f + 1.5f * strike) * (1 - sink), 1, 0));
    }

    private void Wake(float t, float gain)
    {
        if (gain < 0.01f) return;
        float blade = _falls ? FallLength : FlyLength, reach = Math.Min(_falls ? 6.5f : 5f, _travelled + blade * 0.8f);
        var x = Heading;
        var y = _falls ? Vector3.Right : Vector3.Up;
        void Ribbon(float length, float width, float ahead, float power) =>
            _wake.Emit(new Transform3D(new Basis(x * length, y * width, x.Cross(y) * width), x * ahead), new Color(0, power * gain, 0, 0));
        Ribbon(reach, 0.42f, 0.12f, 0.85f);
        Ribbon(blade * 0.95f, 0.75f, 0.1f, 0.4f);
        var rng = new VfxStream(Seed, 31);
        for (int i = 0, n = Budget.Count(22); i < n; i++)
        {
            float k = (rng.Next() + t * 2.1f) % 1, a = rng.Next() * MathF.Tau, r = 0.07f + 0.28f * k, back = blade * 0.4f + k * 0.32f * _speed;
            if (back > reach) continue;
            var side = y * MathF.Cos(a) + x.Cross(y) * MathF.Sin(a);
            _embers.Emit(-x * back + side * r, x - side * 0.3f, 0.013f, 0.12f * (1 - 0.6f * k), i % 3 == 0 ? _p.Core : _p.Spark, 1.5f * (1 - k) * gain);
        }
    }
}

/// <summary>Kiểu nổ kiếm khí: phạm vi (mét, bằng vùng sát thương), số tia, các lớp đi kèm; RaySeconds, RayWidth: tia đứng lâu và dày hơn; Haze: màu sương thay cho bụi đất.</summary>
public sealed record SwordBurstLook(NativePalette Palette, float Reach, float Seconds, int Rays, int Glints, bool Ground,
    float RaySeconds = 0.3f, float RayWidth = 1f, Color? Haze = null);

/// <summary>
/// Kiếm khí bung ra tại điểm trúng: chớp ngắn, tia kiếm khí toả tới đúng mép vùng sát thương, tia lửa rơi, sao vàng bay lên.
/// Không vẽ vòng tròn dưới đất. Tia lửa và chùm kim theo combat/accents.js, vết nứt theo ground/groundCrack.js của Eteru.
/// </summary>
public sealed class SwordBurstPreset : NativePreset
{
    private const int Clouds = 6;
    private readonly SwordBurstLook _look;
    private readonly NativePalette _p;
    private readonly SurfacePart _flare;
    private readonly SolidBatch _rays;
    private readonly SolidBatch? _cracks;
    private readonly BillboardBatch? _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;

    public SwordBurstPreset(SwordBurstLook look)
    {
        _look = look;
        _p = look.Palette;
        _flare = AddFlare(_p);
        _rays = AddShaded(look.Rays, ElementMeshes.Stroke, VolleyPreset.Tail, "SwordQi", 2);
        _rays.Material.SetShaderParameter("mid", _p.Edge);
        _rays.Material.SetShaderParameter("high", _p.Core);
        _sparks = AddSparks(26 + look.Glints);
        if (look.Ground || look.Glints > 0)
            _dust = look.Ground ? AddSmoke(Clouds, look.Haze ?? new Color(0.34f, 0.35f, 0.36f), _p.Body) : AddSmoke(Clouds, _p.Edge, _p.Core);
        if (!look.Ground) return;
        _cracks = AddShaded(1, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", _p.Edge);
        _light = AddLight(_p.Light, look.Reach * 1.6f);
    }

    public override float Life => _look.Seconds;

    public override void Tick(float t)
    {
        float fade = 1 - Smooth((t / Life - 0.45f) / 0.55f), size = _look.Reach;
        var centre = Vector3.Up * (_look.Ground || _look.Glints > 0 ? 0.35f * MathF.Sqrt(size) : 0);
        _rays.Clear(); _sparks.Clear(); _dust?.Clear(); _cracks?.Clear();
        _flare.Node.Position = centre;
        _flare.Show(size * (0.75f + 0.5f * Smooth(t / 0.1f)), 0.75f * Smooth(t / 0.02f) * (1 - Smooth(t / (_look.Glints > 0 ? 0.6f : 0.24f))));
        Rays(t, centre, size);
        StrikeAccents.ContactSparks(_sparks, centre, t, 0.55f + 0.3f * size, Budget.Count(18), Seed, _p, 0.12f);
        Glints(t, fade, size);
        if (_cracks != null)
        {
            var turn = new Basis(Vector3.Up, Seed % 628 / 100f).Scaled(Vector3.One * (size * 0.72f / 3.125f));
            _cracks.Emit(new Transform3D(turn, Vector3.Zero), new Color(Seed % 97 / 97f, fade, Sat(t / 0.16f) * 0.36f, 0));
        }
        if (_dust != null) Dust(t, size);
        if (_light != null) _light.LightEnergy = 1.6f * (1 - Smooth(t / 0.3f));
        _rays.Flush(); _sparks.Flush(); _dust?.Flush(); _cracks?.Flush();
    }

    /// <summary>Tia kiếm khí phóng ra ngoài: đầu tia dừng ở mép vùng, đuôi đuổi theo rồi tắt.</summary>
    private void Rays(float t, Vector3 centre, float size)
    {
        var rng = new VfxStream(Seed, 77);
        for (int i = 0; i < _look.Rays; i++)
        {
            float a = (i + 0.7f * rng.Next()) * MathF.Tau / _look.Rays, rise = 0.12f + 0.75f * rng.Next() * rng.Next(), late = 0.04f * rng.Next();
            float reach = size * (0.72f + 0.28f * rng.Next()), age = (t - late) / _look.RaySeconds;
            if (age is <= 0 or >= 1) continue;
            float head = 1 - MathF.Pow(1 - age, 3), tail = Smooth((age - 0.2f) / 0.8f);
            var dir = new Vector3(MathF.Cos(a) * MathF.Cos(rise), MathF.Sin(rise), MathF.Sin(a) * MathF.Cos(rise));
            var side = dir.Cross(Vector3.Up).Normalized();
            float length = reach * (head - tail), width = (0.16f + 0.1f * size) * _look.RayWidth * (0.8f + 0.4f * rng.Next());
            if (length < 0.05f) continue;
            _rays.Emit(new Transform3D(new Basis(dir * length, side * width, dir.Cross(side) * width), centre * 0.6f + dir * (reach * head)), new Color(0, 1 - Smooth((age - 0.4f) / 0.6f), 0, 0));
        }
    }

    /// <summary>Sao li ti trồi lên từ vùng nổ và chớp tắt, còn vương lại sau khi chớp đã tắt như model gốc.</summary>
    private void Glints(float t, float fade, float size)
    {
        var rng = new VfxStream(Seed, 12);
        for (int i = 0, n = Budget.Count(_look.Glints); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = size * MathF.Sqrt(rng.Next()), up = 0.5f + 2.1f * rng.Next(), blink = 0.5f + 0.5f * MathF.Sin(t * (14 + 12 * rng.Next()) + i);
            float spread = 0.35f + 0.65f * Smooth(t / 0.18f);
            var at = new Vector3(MathF.Cos(a) * r * spread, 0.15f + up * (1 - MathF.Exp(-2.6f * t)), MathF.Sin(a) * r * spread);
            _sparks.Emit(at, Vector3.Up, 0.026f, 0.075f, i % 5 == 0 ? _p.Spark : _p.Edge, 0.95f * fade * (0.25f + 0.75f * blink) * Smooth(t / 0.05f));
        }
    }

    private void Dust(float t, float size)
    {
        var rng = new VfxStream(Seed, 19);
        for (int i = 0; i < Clouds; i++)
        {
            float a = (i + rng.Next()) * MathF.Tau / Clouds, k = Sat(t / Life), r = size * (0.2f + 0.55f * (1 - MathF.Exp(-5 * t)));
            float w = (_look.Ground ? 0.7f : 1.5f) + (0.9f + 0.6f * rng.Next()) * k * size * 0.5f;
            _dust!.Emit(new Vector3(MathF.Cos(a) * r, 0.22f + 0.45f * k, MathF.Sin(a) * r), w, w * 0.8f, new Color(rng.Next(), (_look.Haze != null ? 0.6f : _look.Ground ? 0.34f : 0.16f) * Smooth(t / 0.05f) * (1 - Smooth(k)), k, 0));
        }
    }
}
