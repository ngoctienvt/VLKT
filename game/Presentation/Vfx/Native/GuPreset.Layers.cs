using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Các lớp dựng sẵn mọi hiệu ứng dùng chung: tia toả, lửa, đất nứt, vệt chém, bụi lan, đá văng, tàn sáng xoáy.</summary>
public abstract partial class GuPreset
{
    protected SolidBatch Beams(int capacity, Color mid, Color high, string name = "Rays")
    {
        var s = Shaded(capacity, ElementMeshes.Stroke, VolleyPreset.Tail, name, 2);
        s.Material.SetShaderParameter("mid", mid);
        s.Material.SetShaderParameter("high", high);
        return s;
    }

    protected BillboardBatch Fire(int capacity, Color core, Color body, Color tip, float intensity = 1.9f)
    {
        var b = Boards(capacity, ElementShaders.Flame, "Flames", 1);
        b.Material.SetShaderParameter("core", core);
        b.Material.SetShaderParameter("body", body);
        b.Material.SetShaderParameter("tip", tip);
        b.Material.SetShaderParameter("intensity", intensity);
        return b;
    }

    protected SolidBatch Cracks(int capacity, Color heat)
    {
        var s = Shaded(capacity, FissureMesh.Get(Budget.Detail), FissureMesh.Shader, "Fissures", 0);
        s.Material.SetShaderParameter("heat", heat);
        return s;
    }

    protected SolidBatch Slashes(int capacity, SlashLook look)
    {
        var s = Shaded(capacity, SongMeshes.Arc, SlashTrail.Shader, "Slash", 2);
        SlashTrail.Paint(s, look);
        return s;
    }

    /// <summary>Một vệt sáng: đầu vệt ở head, kéo ngược hướng dir.</summary>
    protected internal static void Ray(SolidBatch batch, Vector3 head, Vector3 dir, float length, float width, float power)
    {
        if (length < 0.05f || power < 0.01f) return;
        var x = dir.Normalized();
        var y = x.Cross(Mathf.Abs(x.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        batch.Emit(new Transform3D(new Basis(x * length, y * width, x.Cross(y) * width), head), new Color(0, power, 0, 0));
    }

    /// <summary>Tia phóng từ tâm ra mép reach rồi đuôi đuổi theo; age 0..1.</summary>
    protected void Radiate(SolidBatch rays, Vector3 at, float reach, int count, float age, float width, float power, uint salt)
    {
        if (age is <= 0 or >= 1) return;
        if (Fleck < 1) return;
        var rng = new VfxStream(Seed + salt, 211);
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.8f * rng.Next()) * MathF.Tau / count, up = 0.08f + 0.6f * rng.Next() * rng.Next(), far = reach * (0.72f + 0.28f * rng.Next());
            float head = 1 - MathF.Pow(1 - age, 3), tail = Smooth((age - 0.15f) / 0.85f);
            var d = new Vector3(MathF.Cos(a) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(a) * MathF.Cos(up));
            Ray(rays, at + d * (far * head), d, far * (head - tail), width * (0.7f + 0.6f * rng.Next()), power * (1 - Smooth((age - 0.45f) / 0.55f)));
        }
    }

    /// <summary>Bụi hay hơi lan ra ngoài thành vành không đều; age tính bằng giây.</summary>
    protected void Billow(BillboardBatch mist, float from, float reach, int count, float age, float seconds, float puff, float opacity, uint salt)
    {
        float k = age / seconds;
        if (k is <= 0 or >= 1 || Fleck < 1) return;
        var rng = new VfxStream(Seed + salt, 223);
        for (int i = 0; i < count; i++)
        {
            float a = (i + rng.Next()) * MathF.Tau / count, s = rng.Next(), r = from + (reach - from) * (1 - MathF.Exp(-3.6f * k)) * (0.78f + 0.24f * s);
            float w = puff * (0.7f + 0.6f * s) * (0.6f + 0.9f * k);
            mist.Emit(Radial(a, 0.25f * puff + 0.5f * puff * k * s, r), w, w, new Color(s, opacity * Smooth(k * 9) * (1 - Smooth(k)), k, 0));
        }
    }

    /// <summary>Đất đá văng từ vành from ra ngoài theo đường ném.</summary>
    protected void Debris(SolidBatch rocks, float from, int count, float age, float speed, float size, float glow, uint salt)
    {
        if (age <= 0 || Fleck < 1) return;
        var rng = new VfxStream(Seed + salt, 227);
        for (int i = 0; i < count; i++)
        {
            float a = rng.Next() * MathF.Tau, v = speed * (0.4f + 0.6f * rng.Next()), up = speed * (0.45f + 0.75f * rng.Next()), s = rng.Next();
            var p = Radial(a, 0.1f + up * age - 4.9f * age * age, from * MathF.Sqrt(rng.Next()) + v * age);
            if (p.Y < -0.1f) continue;
            rocks.Emit(Tumble(p, size * (0.5f + s), s, age, 7), new Color(s, glow * MathF.Exp(-3 * age), 1, 0));
        }
    }

    /// <summary>Tàn sáng bay xoáy lên quanh trục, từ mặt đất tới height.</summary>
    protected void Swirl(SparkBatch sparks, int count, float inner, float outer, float height, float t, float turn, Color a, Color b, float gain, float size = 0.022f)
    {
        var rng = new VfxStream(Seed, 229);
        for (int i = 0; i < count; i++)
        {
            float k = (rng.Next() + t * (0.25f + 0.3f * rng.Next())) % 1, ang = rng.Next() * MathF.Tau + t * turn + k * 2.2f, r = Mathf.Lerp(inner, outer, MathF.Sqrt(rng.Next())) * (1 - 0.25f * k);
            var dir = new Vector3(-MathF.Sin(ang) * turn, 1.4f, MathF.Cos(ang) * turn);
            sparks.Emit(Radial(ang, 0.05f + height * k, r), dir, size, size * 5, i % 3 == 0 ? a : b, 1.7f * gain * MathF.Sin(k * MathF.PI));
        }
    }
}
