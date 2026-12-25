using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Cánh hoa đào bốc lên từ người trúng rồi xoáy nhẹ và tan, kèm phấn trắng.</summary>
public sealed class RisingPetalsPreset : GuPreset
{
    private readonly SolidBatch _petals;
    private readonly BillboardBatch _powder;
    private readonly SparkBatch _pollen;

    public RisingPetalsPreset()
    {
        _petals = Plumes(Math.Max(16, Budget.Count(26)), SongMeshes.Petal, new PlumeLook(new("e2559f"), new("ef86bd"), new("f9bcdc"), new("ffd9ec")), "Petals");
        _powder = Mist(3, new("e39ac4"), new("ffe0f0"));
        _pollen = Dust(26);
    }

    public override float Life => 1.2f;

    protected override void Draw(float t)
    {
        var rng = new VfxStream(Seed, 71);
        for (int i = 0, n = Math.Max(16, Budget.Count(26)); i < n; i++)
        {
            float late = 0.25f * rng.Next(), age = t - late, a = rng.Next() * MathF.Tau, s = rng.Next(), up = 1.5f + 2.9f * rng.Next();
            if (age <= 0) continue;
            float r = 0.12f + (0.45f + 0.55f * s) * (1 - MathF.Exp(-2.6f * age)), turn = a + 2.4f * age, fade = 1 - Smooth((age - 0.55f) / 0.4f);
            _petals.Emit(Tumble(new Vector3(MathF.Cos(turn) * r, -0.5f + up * (1 - MathF.Exp(-1.8f * age)) * 1.35f, MathF.Sin(turn) * r), (0.36f + 0.16f * s) * Smooth(age / 0.08f), s, t, 3.4f), new Color(s, fade, 0, 0));
        }
        for (int i = 0; i < 3; i++)
            _powder.Emit(new Vector3(MathF.Cos(i * 2.1f) * 0.2f, -0.1f + 0.7f * t, MathF.Sin(i * 2.1f) * 0.2f), 0.8f + 0.7f * t, 1, new Color(i * 0.3f, 0.34f * Smooth(t / 0.05f) * (1 - Smooth(t / 0.8f)), Sat(t), 0));
        for (int i = 0, n = Budget.Count(26); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = 0.4f + 0.8f * rng.Next();
            _pollen.Emit(new Vector3(MathF.Cos(a) * v * t, -0.4f + 1.4f * rng.Next() * t, MathF.Sin(a) * v * t), Vector3.Up, 0.02f, 0.035f, new Color("fff0f8"), 1.3f * (1 - Sat(t / 0.95f)));
        }
    }
}

/// <summary>Màu và cỡ một đoá sen: Falls = rơi từ trên cao rồi nổ (huyết liên), ngược lại nở và xoay quanh người trúng (Vạn Tượng Hoa Sen).</summary>
public sealed record LotusLook(PlumeLook Petals, NativePalette Burst, float Size, float Reach, bool Falls, float Seconds)
{
    public static readonly LotusLook White = new(new(new("f4eefc"), new("e6d8fa"), new("b58cf0"), new("ffffff")),
        new(new("6a3fd0"), new("c9a4ff"), new("ffffff"), new("e8d8ff"), new("cbb0ff")), 2.1f, 2.6f, false, 1.3f);
    public static readonly LotusLook Blood = new(new(new("d8281a"), new("f2602a"), new("ffc04a"), new("ffe0a0")),
        new(new("7a0c10"), new("e0402a"), new("fff0c0"), new("ffb04a"), new("ff6a3a")), 1.5f, 3.125f, true, 1.2f);
}

/// <summary>Đoá sen ba tầng cánh có khối. Vết nứt theo ground/groundCrack.js của Eteru (SunneV, Apache-2.0).</summary>
public sealed class LotusPreset : GuPreset
{
    private const float FallSeconds = 0.16f;
    private readonly LotusLook _look;
    private readonly SolidBatch _petals, _rays;
    private readonly SolidBatch? _cracks;
    private readonly BillboardBatch _mist;
    private readonly SparkBatch _sparks;

    public LotusPreset(LotusLook look)
    {
        _look = look;
        _petals = Plumes(48, SongMeshes.Petal, look.Petals, "Lotus");
        _rays = Shaded(12, ElementMeshes.Stroke, VolleyPreset.Tail, "Rays", 2);
        _rays.Material.SetShaderParameter("mid", look.Burst.Edge);
        _rays.Material.SetShaderParameter("high", look.Burst.Core);
        _mist = Mist(6, look.Falls ? new("4a1410") : look.Burst.Spark, look.Burst.Edge);
        _sparks = Dust(36);
        if (!look.Falls) return;
        _cracks = Shaded(2, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        _cracks.Material.SetShaderParameter("heat", new Color("d8301a"));
    }

    public override float Life => _look.Seconds;

    protected override void Draw(float t)
    {
        float hit = _look.Falls ? t - FallSeconds : t, fade = 1 - Smooth((t - Life * 0.55f) / (Life * 0.45f)), size = _look.Size;
        float open = _look.Falls ? 0.35f + 0.65f * Smooth(hit / 0.18f) : 0.3f + 0.7f * Smooth(t / 0.3f), spin = t * (_look.Falls ? 2.2f : 1.7f) + Seed % 6;
        float y = _look.Falls ? (hit < 0 ? 5.5f * -hit / FallSeconds : 0.12f) : 0.25f;
        for (int tier = 0; tier < 3; tier++)
            for (int i = 0; i < 16; i++)
            {
                // Tầng ngoài ngả gần phẳng, tầng trong khép lại thành búp.
                float a = i * MathF.Tau / 16 + tier * 0.31f + spin * (tier == 1 ? -0.35f : 1), pitch = Mathf.Lerp(1.35f, 0.14f + 0.44f * tier, open);
                float len = size * (1 - 0.23f * tier) * Smooth(t / 0.1f) * (0.4f + 0.6f * fade);
                var outward = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
                var along = outward * MathF.Cos(pitch) + Vector3.Up * MathF.Sin(pitch);
                var side = outward.Cross(Vector3.Up).Normalized();
                var basis = new Basis(along * len, side.Cross(along) * len, side * len * 0.62f);
                _petals.Emit(new Transform3D(basis, Vector3.Up * (y + 0.05f * tier) + outward * (0.08f * size)), new Color(i * 0.137f + tier * 0.3f, fade, 0.1f + 0.7f * MathF.Exp(-Math.Max(0, hit) * 6), 0));
            }
        if (hit < 0) return;
        Burst(t, hit, fade);
    }

    private void Burst(float t, float hit, float fade)
    {
        var rng = new VfxStream(Seed, 81);
        float reach = _look.Reach;
        for (int i = 0; i < 12; i++)
        {
            float a = (i + 0.7f * rng.Next()) * MathF.Tau / 12, up = 0.1f + 0.5f * rng.Next(), age = hit / 0.5f, far = reach * (0.75f + 0.25f * rng.Next());
            float head = 1 - MathF.Pow(1 - Sat(age), 3), len = far * (head - Smooth((age - 0.2f) / 0.8f));
            if (len < 0.05f) continue;
            var d = new Vector3(MathF.Cos(a) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(a) * MathF.Cos(up));
            var s = d.Cross(Vector3.Up).Normalized() * (0.2f * reach);
            _rays.Emit(new Transform3D(new Basis(d * len, s, d.Cross(s)), Vector3.Up * 0.3f + d * (far * head)), new Color(0, 0.8f * (1 - Smooth((age - 0.4f) / 0.6f)), 0, 0));
        }
        if (_cracks != null)
            for (int i = 0; i < 2; i++)
                _cracks.Emit(new Transform3D(new Basis(Vector3.Up, Seed % 7 + i * 1.7f).Scaled(Vector3.One * (reach * (0.95f - 0.3f * i) / 3.125f)), Vector3.Zero), new Color(i * 0.4f, fade, Sat(hit / 0.16f) * 0.36f, 0));
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.047f + Seed % 5, r = reach * (0.2f + 0.45f * (1 - MathF.Exp(-4 * hit)));
            _mist.Emit(new Vector3(MathF.Cos(a) * r, 0.35f + 0.4f * hit, MathF.Sin(a) * r), 0.5f * reach + hit, 1, new Color(i * 0.2f, (_look.Falls ? 0.42f : 0.2f) * fade * Smooth(hit / 0.06f), Sat(hit), 0));
        }
        for (int i = 0, n = Budget.Count(36); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, v = reach * (0.5f + 0.6f * rng.Next()), up = 1 + 2.4f * rng.Next(), r = v * (1 - MathF.Exp(-3 * hit));
            _sparks.Emit(new Vector3(MathF.Cos(a) * r, 0.3f + up * hit - (_look.Falls ? 2 : 0.6f) * hit * hit, MathF.Sin(a) * r), Vector3.Up, 0.022f, 0.09f, i % 3 == 0 ? _look.Burst.Core : _look.Burst.Spark, 1.6f * fade);
        }
    }
}
