using System;
using Godot;
using VLKT.Core;
using N = System.Numerics;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Một tia sét cần vẽ trong khung này (toạ độ của nút hiệu ứng).</summary>
/// <param name="Age">Thời gian kể từ lúc chạm (âm = đầu tia đang lao xuống).</param>
/// <param name="Progress">Phần đường đã đi (0..1), 1 khi đã chạm.</param>
/// <param name="Hold">Thời gian tia còn sáng sau khi chạm.</param>
/// <param name="Sky">Sét từ trời: tia to hơn, cong rộng hơn.</param>
/// <param name="Strength">Cỡ đòn (nhân bán kính tia theo căn bậc hai, cỡ vầng điện ở đích).</param>
public readonly record struct StrikeShot(Vector3 From, Vector3 To, float Age, float Progress, float Hold, bool Sky, float Strength, uint Seed);

/// <summary>
/// Vẽ sét theo đúng cách của Eteru (combat/lightning.js): thân 64 đoạn chia đôi, tia ion hoá quấn song song,
/// tối đa 10 nhánh rẽ ở các nút rải theo góc vàng (mỗi nhánh chẵn có thêm cành con), tia lửa chạy dọc nhánh,
/// vầng điện phóng ra ở đích ngay trước lúc chạm. Răng cưa đổi 22 lần/giây và trộn mượt giữa hai nhịp.
/// </summary>
public sealed class LightningDraw
{
    private const float FlickerHz = 22f;
    private readonly DischargeMesh _mesh;
    private readonly SparkBatch _sparks;
    private readonly VfxQualityBudget _budget;
    private readonly NativePalette _palette;
    private readonly Vector3[] _trunk = new Vector3[65], _parallel = new Vector3[33], _branch = new Vector3[17], _twig = new Vector3[9];
    private readonly N.Vector3[] _n65 = new N.Vector3[65], _n17 = new N.Vector3[17], _n9 = new N.Vector3[9];
    private int _tick;
    private float _morph, _clock;
    private Vector3 _side, _normal;

    public LightningDraw(DischargeMesh mesh, SparkBatch sparks, VfxQualityBudget budget, NativePalette palette)
    {
        _mesh = mesh; _sparks = sparks; _budget = budget; _palette = palette;
    }

    /// <summary>Đặt đồng hồ của khung (giây, tuyệt đối với hiệu ứng): quyết định nhịp chớp của răng cưa.</summary>
    public void Begin(float clock)
    {
        _clock = clock;
        _tick = (int)MathF.Floor(clock * FlickerHz);
        _morph = VfxEase.Smooth((clock * FlickerHz - _tick - 0.53f) / 0.47f);
    }

    private static N.Vector3 ToN(Vector3 v) => new(v.X, v.Y, v.Z);

    private void Trace(Vector3[] path, N.Vector3[] scratch, Vector3 from, Vector3 to, float amount, uint seed, int key)
    {
        LightningPath.Trace(scratch, ToN(from), ToN(to), amount, ToN(_side), ToN(_normal), seed, key, _tick, _morph);
        for (int i = 0; i < path.Length; i++) path[i] = new Vector3(scratch[i].X, scratch[i].Y, scratch[i].Z);
    }

    /// <summary>Vầng điện: các cành ngắn phóng ra từ tâm theo góc vàng (lúc gồng ở tay, lúc chạm ở đích).</summary>
    public void Corona(Vector3 centre, float radius, float power, uint seed, int count, float groundY = float.NegativeInfinity)
    {
        if (power < 0.015f) return;
        var rng = new VfxStream(seed, 730);
        int n = Math.Max(1, (int)MathF.Round(count * Math.Max(0.4f, _budget.Detail)));
        var keepSide = _side; var keepNormal = _normal;
        _side = Vector3.Right; _normal = Vector3.Up;
        for (int i = 0; i < n; i++)
        {
            float angle = i * 2.39996f + _clock * 3;
            var v = new Vector3(MathF.Cos(angle), rng.Next() * 2 - 1, MathF.Sin(angle)).Normalized();
            var dest = centre + v * (radius * (0.5f + 0.62f * rng.Next()));
            dest.Y = Math.Max(groundY + 0.035f, dest.Y);
            Trace(_twig, _n9, centre, dest, radius * 0.53f, seed, 800 + i);
            _mesh.Draw(_twig, 1, 0.13f * radius + 0.043f, power * (0.78f + 0.22f * MathF.Sin(_clock * 44 + i)), 0.87f);
            _sparks.Emit(dest, v, 0.013f, 0.064f, _palette.Spark, power * 0.87f);
        }
        _side = keepSide; _normal = keepNormal;
    }

    /// <summary>Một tia sét từ From tới To (strike của Eteru). groundY: mặt đất trong toạ độ nút, nhánh không cắm xuống dưới.</summary>
    public void Strike(in StrikeShot e, float groundY = float.NegativeInfinity)
    {
        float age = e.Age, hold = e.Hold;
        if (age > hold + 0.105f) return;
        float length = e.From.DistanceTo(e.To);
        if (length < 0.0001f) return;
        var forward = (e.To - e.From) / length;
        _side = forward.Cross(MathF.Abs(forward.Y) > 0.94f ? Vector3.Right : Vector3.Up).Normalized();
        _normal = _side.Cross(forward).Normalized();
        float spread = MathF.Min(1.34f, length * 0.16f) * (e.Sky ? 1.26f : 1f);
        float voltage = (0.84f + 0.16f * MathF.Cos(_clock * 86 + e.Seed % 1000)) * (1 - VfxEase.Smooth((age - hold * 0.5f) / (hold * 0.5f + 0.105f)));
        float width = (e.Sky ? 0.54f : 0.38f) * MathF.Sqrt(e.Strength);
        float surge = age < 0 ? e.Progress : 1 - age * 8;
        Trace(_trunk, _n65, e.From, e.To, spread, e.Seed, 1);
        _mesh.Draw(_trunk, e.Progress, width, voltage, 0, surge);
        if (_budget.ParallelStreamer)
        {
            // Đường ion hoá phụ quấn quanh thân và nhập lại ở hai đầu.
            for (int i = 0; i <= 32; i++)
            {
                float k = MathF.Sin(MathF.PI * i / 32) * spread * 0.15f, a = i * 0.51f + _clock * 14;
                _parallel[i] = _trunk[2 * i] + _normal * (k * MathF.Sin(a)) + _side * (k * MathF.Cos(a));
            }
            _mesh.Draw(_parallel, e.Progress, width * 0.28f, voltage * 0.66f, 0, surge);
        }
        Forks(e, forward, length, spread, width, voltage, groundY);
        // Vầng điện ở đích hình thành ngay trước lúc chạm rồi phóng ra.
        if (e.Progress > 0.74f)
        {
            float size = (0.19f + 0.83f * VfxEase.Smooth((age + 0.015f) / 0.14f)) * e.Strength;
            Corona(e.To, size, voltage * VfxEase.Smooth((e.Progress - 0.74f) / 0.26f), e.Seed + 109, 8, groundY);
        }
    }

    private void Forks(in StrikeShot e, Vector3 forward, float length, float spread, float width, float voltage, float groundY)
    {
        var rng = new VfxStream(e.Seed, 402);
        int forks = Math.Min(_budget.MaxForks, (int)MathF.Ceiling(length * 1.35f));
        for (int i = 0; i < forks; i++)
        {
            int knot = (int)MathF.Floor(4 + 52 * (i + 0.58f * rng.Next()) / forks);
            float reach = VfxEase.Sat((e.Progress - knot / 64f) * 6);
            if (reach <= 0) break;
            float a = i * 2.39996f + rng.Next() * 1.34f, size = spread * (0.43f + 0.94f * rng.Next());
            var v = forward * (0.48f + rng.Next() * 0.49f) + _side * MathF.Cos(a) + _normal * MathF.Sin(a);
            var dest = _trunk[knot] + v * size;
            dest.Y = Math.Max(groundY + 0.04f, dest.Y);
            Trace(_branch, _n17, _trunk[knot], dest, 0.47f * size, e.Seed, 31 + i);
            _mesh.Draw(_branch, reach, width * 0.41f, voltage * (0.65f + 0.25f * rng.Next()), 0.83f);
            if (i % 2 == 0 && reach > 0.5f)
            {
                var twigEnd = _branch[8] + v * (size * 0.24f) - _normal * (size * 0.42f);
                Trace(_twig, _n9, _branch[8], twigEnd, 0.21f * size, e.Seed, 61 + i);
                _mesh.Draw(_twig, reach * 2 - 1, width * 0.14f, voltage * 0.58f, 0.9f);
            }
            int k = (int)MathF.Floor(16 * reach);
            var spark = _branch[k] + v * (_clock * 7 % 1 * 0.095f);
            _sparks.Emit(spark, v, 0.011f, 0.078f, _palette.Spark, voltage * 0.89f);
        }
    }
}
