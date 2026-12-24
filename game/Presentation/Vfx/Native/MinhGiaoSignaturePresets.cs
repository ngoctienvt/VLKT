using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Đòn F giữ hình mặt đất riêng của Dương Viêm Bạo, với lõi mặt trời dựng cao thay vì các rãnh nứt của D.</summary>
public sealed class SolarDetonationPreset : FormationPreset
{
    private readonly MeshInstance3D _ground;
    private readonly BillboardBatch _flames;
    private readonly SolidBatch _shells;
    private readonly SparkBatch _sparks;

    public SolarDetonationPreset() : base(4.375f, 1f, NativePalette.Fire.Light)
    {
        _ground = AddGround(new Color("3d2115"), new Color("8f4020"), new Color("ffb43d"), .78f, .18f);
        _flames = AddBillboards(Budget.Count(32), ElementShaders.Flame, "SolarFlames", 2);
        _shells = AddShaded(6, ElementMeshes.Tube, ElementVolumeShaders.FlameShell, "SolarShells", 1);
        _sparks = AddSparks(120);
    }

    protected override void OnPlaced() => _ground.Mesh = GroundDisc(1f, .06f);

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        DrawGround(_ground, t, env, wave, age, surge);
        _flames.Clear(); _shells.Clear(); _sparks.Clear();
        _flames.Material.SetShaderParameter(Interned.Name("clock"), t + Seed % 43);
        if (env <= .002f) return;
        float rise = Smooth(t / .16f), fade = 1f - Smooth((t - .72f) / .42f), power = env * rise * fade;
        for (int i = 0; i < 6; i++)
        {
            float w = (.55f + i * .28f) * power;
            _shells.Emit(new Transform3D(Basis.FromScale(new(w, (3.8f - i * .38f) * power, w)), Vector3.Up * (.55f + i * .07f)),
                new Color(i * .13f, power, t + i * .37f, i % 2 == 0 ? 5 : -5));
        }
        for (int i = 0; i < Budget.Count(32); i++)
        {
            var rng = new VfxStream(Seed, 1200 + i);
            float a = rng.Next() * MathF.Tau + t * (.5f + rng.Next());
            float r = .35f + rng.Next() * 2.7f;
            _flames.Emit(OnGround(a, r, .08f), .55f + rng.Next() * .7f,
                (.9f + rng.Next() * 2.2f) * power, new Color(rng.Next(), power, .25f, 0));
        }
        for (int i = 0; i < Budget.Count(30); i++)
        {
            var rng = new VfxStream(Seed, 1400 + i);
            float k = (t * (.8f + rng.Next()) + rng.Next()) % 1f;
            var p = OnGround(rng.Next() * MathF.Tau, .2f + k * 2.8f); p.Y += .4f + k * 4.7f;
            _sparks.Emit(p, Vector3.Up,
                .02f, .12f, new Color("ffb238"), power * MathF.Sin(k * MathF.PI));
        }
    }

    protected override float LightEnergy(float t, float surge) => 2.2f + 1.5f * surge;
}
