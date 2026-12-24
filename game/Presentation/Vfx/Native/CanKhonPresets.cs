using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Các lô vẽ và phép đặt dùng chung cho đoạn khai chiêu và đoạn duy trì của Càn Khôn Đại Na Di.</summary>
internal static class CanKhonLook
{
    public static readonly Color Gold = new("ffc65a"), Ember = new("ff5a1e");

    public static void Paint(SolidBatch batch, bool gold)
    {
        var m = batch.Material;
        m.SetShaderParameter("low", gold ? new Color("b8480a") : new Color("240206"));
        m.SetShaderParameter("mid", gold ? new Color("ffa726") : new Color("b01208"));
        m.SetShaderParameter("high", gold ? new Color("fff4cf") : new Color("ffb765"));
        m.SetShaderParameter("cover", gold ? 0.5f : 0.9f);
        m.SetShaderParameter("intensity", gold ? 1.55f : 1.35f);
    }

    /// <summary>Một luồng lửa trên quỹ đạo nghiêng: đầu ở góc angle, thân kéo dài lùi lại span radian.</summary>
    public static void Orbit(SolidBatch batch, Vector3 at, Basis tilt, float angle, float radius, float thick, float span, float opacity, float seed)
    {
        if (opacity < 0.01f || radius < 0.05f) return;
        batch.Emit(new Transform3D(tilt * new Basis(Vector3.Up, -angle) * Basis.FromScale(Vector3.One * radius), at), new Color(seed, opacity, thick, span));
    }

    /// <summary>Luồng lửa bay thẳng, đầu ở head, dài length mét.</summary>
    public static void Bolt(SolidBatch batch, Vector3 head, Vector3 dir, float length, float thick, float opacity, float seed)
    {
        if (opacity < 0.01f || length < 0.05f) return;
        var side = dir.Cross(MathF.Abs(dir.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        batch.Emit(new Transform3D(new Basis(dir * length, side.Cross(dir) * thick, side * thick), head - dir * length), new Color(seed, opacity, 1, 0));
    }

    public static void Upright(SolidBatch batch, Vector3 at, float radius, float height, float opacity, float flare, float spin, float seed)
    {
        if (opacity < 0.01f || radius < 0.05f) return;
        batch.Emit(new Transform3D(Basis.FromScale(new Vector3(radius, height, radius)), at), new Color(seed, opacity, flare, spin));
    }

    /// <summary>Độ cao mặt đất dưới điểm (x, z) quanh gốc đang đứng thẳng.</summary>
    public static float Floor(Node3D root, float x, float z)
    {
        if (NativeVfxJuice.GroundHeight is not { } height || !root.IsInsideTree()) return 0;
        var o = root.GlobalPosition;
        return Math.Clamp(height(o.X + x, o.Z + z) - o.Y, -2.5f, 2.5f);
    }
}

/// <summary>
/// Khai chiêu: sáu luồng lửa vàng và đỏ bị hút xoáy vào người, dồn lại rồi bật thành cột khí và màn sáng nở ra, tan dần.
/// </summary>
public sealed class CanKhonOpeningPreset : GuPreset
{
    private const float GatherSeconds = 0.5f, Reach = 5.2f;
    private readonly SolidBatch _gold, _crimson, _curtain, _shell;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;
    private bool _shaken;

    public CanKhonOpeningPreset()
    {
        _crimson = Shaded(6, CanKhonShaders.StreamMesh, CanKhonShaders.Stream, "Khon", 1);
        _gold = Shaded(6, CanKhonShaders.StreamMesh, CanKhonShaders.Stream, "Can", 2);
        CanKhonLook.Paint(_crimson, false);
        CanKhonLook.Paint(_gold, true);
        _curtain = Shaded(4, ElementMeshes.Tube, CanKhonShaders.Curtain, "Curtain", 0);
        _shell = Shaded(1, GuMeshes.Shell, CanKhonShaders.Shell, "Shell", 3);
        _sparks = Dust(90);
        _light = AddLight(CanKhonLook.Gold, 9);
        if (_light != null) _light.Position = Vector3.Up * 1.6f;
    }

    public override float Life => 1.7f;

    protected override void Draw(float t)
    {
        KeepUpright();
        var waist = Vector3.Up * 1.1f;
        float pull = Sat(t / GatherSeconds), age = t - GatherSeconds;
        float gather = Smooth(t / 0.14f) * (1 - Smooth((t - GatherSeconds + 0.06f) / 0.16f));
        for (int i = 0; i < 6; i++)
        {
            float seed = i / 6f + 0.07f, r = Mathf.Lerp(Reach, 0.55f, pull * pull * (0.8f + 0.2f * pull));
            var tilt = new Basis(new Vector3(MathF.Cos(i * 2.4f), 0, MathF.Sin(i * 2.4f)), 0.16f + 0.34f * pull);
            CanKhonLook.Orbit(i % 2 == 0 ? _gold : _crimson, waist * (0.55f + 0.45f * pull), tilt, i * MathF.Tau / 6 + t * 3.4f + pull * pull * 3.2f,
                r, 0.12f + 0.12f * pull, 1.7f + 0.9f * pull, gather, seed);
        }

        float flash = age > 0 ? MathF.Exp(-age * 5) * Smooth(age / 0.04f) : 0;
        if (age > 0)
        {
            if (!_shaken) { _shaken = true; NativeVfxJuice.Shake(Root, 0.09f); }
            float open = 1 - MathF.Pow(1 - Sat(age / 0.85f), 3), fade = 1 - Smooth((age - 0.15f) / 0.95f);
            var foot = Vector3.Down * 0.25f;
            CanKhonLook.Upright(_curtain, foot, Mathf.Lerp(0.8f, Reach, open), 3.6f * (0.5f + 0.5f * open), fade, 0.05f, 1.1f, 0.21f);
            CanKhonLook.Upright(_curtain, foot, Mathf.Lerp(0.6f, Reach * 0.74f, open), 2.7f, fade * 0.8f, 0.10f, -1.5f, 0.63f);
            // Cột khí nối trời đất ở giữa: vút lên rồi mảnh dần.
            float column = Smooth(age / 0.1f) * (1 - Smooth((age - 0.12f) / 0.6f));
            CanKhonLook.Upright(_curtain, foot, 1.0f - 0.35f * Sat(age), 6.5f, column, -0.3f, 3.2f, 0.4f);
            CanKhonLook.Upright(_curtain, foot, 0.62f, 7.5f, column, -0.2f, -4.1f, 0.87f);
            _shell.Emit(new Transform3D(Basis.FromScale(Vector3.One * Mathf.Lerp(0.7f, 2.4f, open)), waist), new Color(0.3f, 0.55f * (1 - Smooth(age / 0.55f)), 1, 0));
            for (int i = 0; i < Budget.Count(80); i++)
            {
                var rng = new VfxStream(Seed, 300 + i);
                float a = rng.Next() * MathF.Tau + age * 1.6f, speed = 2.4f + 5.5f * rng.Next(), rise = 1.2f + 4.2f * rng.Next(), live = 0.55f + 0.55f * rng.Next();
                float k = age / live;
                if (k >= 1) continue;
                float r = 0.5f + speed * (1 - MathF.Exp(-age * 2.4f)) / 2.4f;
                var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                var p = dir * r + Vector3.Up * (0.9f + rise * age - 2.2f * age * age);
                _sparks.Emit(p, dir * speed + Vector3.Up * (rise - 4.4f * age), 0.022f, 0.13f, i % 3 == 0 ? CanKhonLook.Ember : CanKhonLook.Gold, 2f * (1 - k) * (1 - k));
            }
        }
        if (_light != null) _light.LightEnergy = 1.2f * gather + 3.2f * flash;
    }
}

/// <summary>
/// Suốt lúc còn Càn Khôn Đại Na Di: luồng Càn (vàng trắng) và luồng Khôn (đỏ thẫm) đuổi nhau quanh người thành thế thái cực, vỏ chuyển lực
/// ôm thân, màn sáng dựng quanh. Mỗi lần phản đòn, vỏ gợn từ phía kẻ đánh rồi một luồng lửa quật trả đúng kẻ đó.
/// </summary>
public sealed class CanKhonReversalPreset : BodyPreset
{
    private const int MaxReturns = 3, Splinters = 7;
    private const float CatchSeconds = 0.10f, FlySeconds = 0.24f, BurstSeconds = 0.5f;
    private readonly SolidBatch _gold, _crimson, _curtain, _shell;
    private readonly BillboardBatch _dust;
    private readonly SparkBatch _sparks;
    private readonly OmniLight3D? _light;
    private readonly (float At, Vector3 World)[] _returns = new (float, Vector3)[MaxReturns];
    private int _next;
    private float _seenProc = -100, _hitAngle;

    public CanKhonReversalPreset()
    {
        _curtain = Shaded(2, ElementMeshes.Tube, CanKhonShaders.Curtain, "Curtain", 0);
        _crimson = Shaded(2 + MaxReturns, CanKhonShaders.StreamMesh, CanKhonShaders.Stream, "Khon", 1);
        _gold = Shaded(2 + MaxReturns * (1 + Splinters), CanKhonShaders.StreamMesh, CanKhonShaders.Stream, "Can", 2);
        CanKhonLook.Paint(_crimson, false);
        CanKhonLook.Paint(_gold, true);
        _shell = Shaded(1, GuMeshes.Shell, CanKhonShaders.Shell, "Shell", 3);
        _dust = Mist(22, new Color("6b3a1c"), new Color("ff8a2a"));
        _sparks = Dust(110);
        _light = AddLight(CanKhonLook.Gold, 7);
        Array.Fill(_returns, (-100f, Vector3.Zero));
    }

    protected override float Outro => 0.9f;

    protected override void DrawBody(float t, float shown)
    {
        KeepUpright();
        // Đoạn khai chiêu dồn khí trong nửa giây đầu; hình duy trì bật lên từ cú bung đó.
        float power = shown * Smooth((t - 0.42f) / 0.5f), h = BodyHeight, leave = Leaving(t);
        if (ProcAt > _seenProc) Remember();
        float since = t - _seenProc, surge = since >= 0 ? MathF.Exp(-since * 4) : 0;
        if (power > 0.005f)
        {
            Streams(t, h, power, surge, leave);
            GroundDust(t, h, power, surge);
            Embers(t, h, power, surge);
            float ripple = Sat(since / 0.55f);
            _shell.Emit(new Transform3D(Basis.FromScale(new Vector3(0.52f, 0.60f, 0.52f) * h * (1 + 0.5f * leave)), Vector3.Up * 0.44f * h),
                new Color(0.3f, power * (0.8f + 0.25f * surge), ripple, _hitAngle));
        }
        for (int i = 0; i < MaxReturns; i++) Return(t - _returns[i].At, _returns[i].World, h, i);
        if (_light != null)
        {
            _light.Position = Vector3.Up * 0.6f * h;
            _light.LightEnergy = power * (1.0f + 0.15f * MathF.Sin(t * 5.3f) + 1.3f * surge);
        }
    }

    private void Remember()
    {
        _seenProc = ProcAt;
        if (ProcTarget is not { } foe || !Root.IsInsideTree()) return;
        var d = foe - Root.GlobalPosition;
        _hitAngle = MathF.Atan2(d.Z, d.X);
        _returns[_next] = (ProcAt, foe);
        _next = (_next + 1) % MaxReturns;
    }

    private void Streams(float t, float h, float power, float surge, float leave)
    {
        float thin = 1 - 0.75f * leave;
        float radius = h * (0.92f + 0.10f * surge + 0.55f * leave), spin = t * 2.3f;
        var axis = new Vector3(MathF.Cos(t * 0.37f), 0, MathF.Sin(t * 0.37f));
        for (int k = 0; k < 2; k++)
        {
            var batch = k == 0 ? _gold : _crimson;
            var tilt = new Basis(axis, k == 0 ? 0.30f : -0.30f);
            var at = Vector3.Up * h * (0.40f + (k == 0 ? 0.08f : -0.08f) * MathF.Sin(t * 1.3f));
            float angle = spin + k * MathF.PI;
            CanKhonLook.Orbit(batch, at, tilt, angle, radius, (0.20f + 0.05f * surge) * thin, 3.0f, power, 0.13f + k * 0.4f);
            if (!Lite) CanKhonLook.Orbit(batch, at, tilt, angle + 0.06f, radius * 1.02f, (0.34f + 0.06f * surge) * thin, 3.3f, power * 0.5f, 0.71f + k * 0.2f);
        }
        float veil = power * (Lite ? 0.45f : 0.8f) * (1 + 0.35f * surge) * (1 - leave);
        CanKhonLook.Upright(_curtain, Vector3.Down * 0.25f, h * (1.5f + 0.5f * leave), h * 1.6f, veil, 0.0f, 0.42f, 0.27f);
        if (!Lite) CanKhonLook.Upright(_curtain, Vector3.Down * 0.25f, h * (1.32f + 0.4f * leave), h * 1.2f, veil * 0.7f, 0.04f, -0.6f, 0.77f);
    }

    /// <summary>Bụi đất ánh lửa bị hút xoáy vào chân, bám theo địa hình; không dùng vòng phẳng.</summary>
    private void GroundDust(float t, float h, float power, float surge)
    {
        int n = Amount(Math.Max(10, Budget.Count(22)));
        for (int i = 0; i < n; i++)
        {
            var rng = new VfxStream(Seed, 500 + i);
            float k = (t * (0.30f + 0.12f * rng.Next()) + rng.Next()) % 1, r = h * Mathf.Lerp(1.45f, 0.40f, k);
            float a = rng.Next() * MathF.Tau + t * 0.9f + k * 2.8f, x = MathF.Cos(a) * r, z = MathF.Sin(a) * r;
            float size = Mathf.Lerp(1.5f, 0.75f, k) * (0.8f + 0.4f * rng.Next());
            _dust.Emit(new Vector3(x, CanKhonLook.Floor(Root, x, z) + 0.16f * size, z), size, size,
                new Color(rng.Next(), power * MathF.Sin(k * MathF.PI) * (0.34f + 0.12f * surge), 0.15f, 0));
        }
    }

    private void Embers(float t, float h, float power, float surge)
    {
        for (int i = 0; i < Amount(Budget.Count(56)); i++)
        {
            var rng = new VfxStream(Seed, 700 + i);
            float k = (t * (0.28f + 0.3f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 1.4f + k * 3.5f;
            float r = h * Mathf.Lerp(1.4f, 0.55f, k) * (0.85f + 0.3f * rng.Next());
            var p = Radial(a, h * (0.05f + 1.35f * k * k), r);
            var dir = new Vector3(-MathF.Sin(a) * r * 2f - MathF.Cos(a), 0.6f + 2.2f * k, MathF.Cos(a) * r * 2f - MathF.Sin(a));
            _sparks.Emit(p, dir, 0.016f + 0.012f * rng.Next(), 0.10f + 0.07f * surge, i % 3 == 0 ? CanKhonLook.Ember : CanKhonLook.Gold, power * 1.5f * MathF.Sin(k * MathF.PI));
        }
    }

    /// <summary>Lực bị trả lại: vỏ hứng đòn, luồng lửa bật tới đúng kẻ đánh rồi bùng ở đó.</summary>
    private void Return(float age, Vector3 world, float h, int slot)
    {
        if (age < CatchSeconds || age > CatchSeconds + FlySeconds + BurstSeconds) return;
        var foe = world - Root.GlobalPosition;
        var chest = Vector3.Up * 0.58f * h;
        var dir = foe - chest;
        float reach = dir.Length();
        if (reach < 0.4f) return;
        dir /= reach;
        float start = Math.Min(0.5f * h, reach * 0.5f), fly = (age - CatchSeconds) / FlySeconds;
        float gone = Sat((fly - 1) / 0.7f), at = Mathf.Lerp(start, reach, Sat(fly) * Sat(fly));
        float length = Math.Min(3.2f, at - start + 0.5f) * (1 - gone);
        CanKhonLook.Bolt(_crimson, chest + dir * at, dir, length, 0.60f, 1 - gone, 0.2f + slot * 0.21f);
        CanKhonLook.Bolt(_gold, chest + dir * at, dir, length * 0.82f, 0.36f, 1 - gone, 0.5f + slot * 0.17f);
        float burst = age - CatchSeconds - FlySeconds;
        if (burst < 0) return;
        float k = burst / BurstSeconds, glow = Smooth(burst / 0.04f) * (1 - Smooth(k));
        for (int i = 0; i < Splinters; i++)
        {
            var rng = new VfxStream(Seed, 900 + slot * 60 + i);
            var away = (dir * 0.45f + new Vector3(rng.Next() - 0.5f, 0.15f + 0.7f * rng.Next(), rng.Next() - 0.5f) * 2f).Normalized();
            float size = 0.7f + 0.6f * rng.Next(), spread = (0.35f + 1.25f * MathF.Sqrt(k)) * size;
            CanKhonLook.Bolt(_gold, foe + away * spread, away, 0.85f * size, 0.30f * size * (1 - 0.6f * k), glow, rng.Next());
        }
        for (int i = 0; i < Budget.Count(16); i++)
        {
            var rng = new VfxStream(Seed, 1200 + slot * 60 + i);
            var v = (dir * (0.6f + rng.Next()) + new Vector3(rng.Next() - 0.5f, rng.Next() * 0.9f, rng.Next() - 0.5f) * 1.7f) * 3.2f;
            _sparks.Emit(foe + v * burst + Vector3.Down * 3.5f * burst * burst, v, 0.02f, 0.13f, CanKhonLook.Gold, 1.8f * glow);
        }
    }
}
