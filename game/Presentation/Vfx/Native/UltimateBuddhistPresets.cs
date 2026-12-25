using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Khung cho các chiêu Phật môn: chữ Vạn, cánh sen, cột sáng vàng, chuông khí.</summary>
public abstract class DharmaPreset : UltimatePreset
{
    protected static readonly QiLook GoldQi = new(new("e08a1c"), new("ffcf66"), new("fffbe2"));

    protected BillboardBatch Vans(int capacity) => Boards(capacity, Dharma.Van, "Van", 3);
    protected SolidBatch Bells(int capacity) => Shaded(capacity, SongMeshes.Dome, Dharma.Bell, "Bell", 1);

    protected SolidBatch Curtains(int capacity, Color low, Color mid, Color high)
    {
        var s = Shaded(capacity, ElementMeshes.Tube, CanKhonShaders.Curtain, "Curtain", 1);
        s.Material.SetShaderParameter("low", low);
        s.Material.SetShaderParameter("mid", mid);
        s.Material.SetShaderParameter("high", high);
        return s;
    }

    /// <summary>Một vòng cánh sen quanh tâm at: pitch = độ dựng (rad), open 0..1 nở dần.</summary>
    protected static void Lotus(SolidBatch petals, Vector3 at, int count, float turn, float start, float length, float pitch, float open, float glow)
    {
        if (open < 0.01f) return;
        for (int i = 0; i < count; i++)
        {
            float a = turn + i * MathF.Tau / count, p = Mathf.Lerp(1.45f, pitch, open) + 0.05f * MathF.Sin(i * 2.7f), len = length * (0.35f + 0.65f * open) * (1 + 0.06f * MathF.Sin(i * 4.1f));
            var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var along = o * MathF.Cos(p) + Vector3.Up * MathF.Sin(p);
            var side = o.Cross(Vector3.Up).Normalized();
            // Bề ngang vừa đủ để cánh kề nhau chỉ gối mép, thấy rõ từng cánh.
            float wide = Math.Min(len * 1.1f, 1.5f * MathF.Tau * (start + 0.5f * len * MathF.Cos(p)) / count);
            petals.Emit(new Transform3D(new Basis(along * len, side.Cross(along) * len, side * wide), at + o * start), new Color(i * 0.13f, Math.Min(1, open * 1.4f), glow, 0));
        }
    }

    /// <summary>Lô vầng hào quang liền khối, xem <see cref="Nimbus"/>.</summary>
    protected SolidBatch Halos(Color mid, Color high)
    {
        var s = Shaded(1, Nimbus.Sheet, Nimbus.Shader, "Halo", 1);
        s.Material.SetShaderParameter("mid", mid);
        s.Material.SetShaderParameter("high", high);
        return s;
    }
}

/// <summary>Dịch Cân Kinh: pháp tướng Thiên Thủ Phật vàng hiện sau lưng, chuông khí khép quanh người, chữ Vạn dâng lên.</summary>
public sealed class ThousandHandBuddhaPreset : DharmaPreset
{
    private readonly RelicPuppet _buddha;
    private readonly SolidBatch _halo, _bell, _petals;
    private readonly BillboardBatch _van;
    private readonly OmniLight3D? _light;

    public ThousandHandBuddhaPreset()
    {
        _buddha = Puppet("TLTG_tranphai", new[] { 3, 4, 5, 6, 7, 8, 9 }, new(new("ffc65a"), 1.15f, 0.4f, 0.55f), "stand");
        _halo = Halos(new("ffb43a"), new("fff5cf"));
        _bell = Bells(1);
        _petals = Plumes(24, SongMeshes.Petal, Dharma.Lotus, "Lotus");
        _van = Vans(4);
        _light = AddLight(new("ffd27a"), 11);
        if (_light != null) _light.Position = Vector3.Up * 3;
    }

    protected override float Seconds => 3.6f;
    protected override float Outro => 0.8f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.45f), rise = Smooth(t / 0.9f);
        _buddha.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.62f), new Vector3(-1.9f, 1.2f + 0.7f * rise + 0.08f * MathF.Sin(t * 2), 0));
        _buddha.Pose(t, 1.1f, Smooth(t / 0.8f) * env, t, loop: false);
        Nimbus.Emit(_halo, new Vector3(-2.6f, 3.7f, 0), 2.7f * rise, 0.1f * t, 0.8f * env);
        for (int i = 0; i < 2; i++)
        {
            float r = (1.55f + 0.5f * i) * (0.8f + 0.2f * rise);
            if (i == 0) _bell.Emit(new Transform3D(Basis.FromScale(new Vector3(r, 2.7f + 0.4f * i, r)), Vector3.Zero), new Color(0.3f + 0.4f * i, (0.85f - 0.4f * i) * env, 0, 0));
        }
        Lotus(_petals, Vector3.Up * 0.05f, 12, 0.15f * t, 0.7f, 1.7f, 0.22f, rise * env, 0.35f);
        Lotus(_petals, Vector3.Up * 0.08f, 12, 0.26f - 0.12f * t, 0.6f, 1.25f, 0.6f, Smooth((t - 0.2f) / 0.8f) * env, 0.45f);
        for (int i = 0; i < 4; i++)
        {
            float k = (t * 0.45f + i / 4f) % 1, a = i * 2.4f + t * 1.2f;
            _van.Emit(Radial(a, 0.4f + 3.6f * k, 1.9f + 0.7f * (i % 3)), 0.55f + 0.2f * (i % 3), 1, new Color(i * 0.2f, 0.85f * env * MathF.Sin(k * MathF.PI), 0, 0));
        }
        if (_light != null) _light.LightEnergy = 1.8f * env;
    }
}

/// <summary>Mỗi giây một đạo chiến khí vàng: vòm khí nở ra đúng mép vùng, ba vệt khí chạy theo mép.</summary>
public sealed class GoldenPulsePreset : DharmaPreset
{
    private readonly float _reach;
    private readonly SolidBatch _bell, _arcs;

    public GoldenPulsePreset(float reach)
    {
        _reach = reach;
        _bell = Bells(1);
        _arcs = Qi(3, GoldQi, 0.09f, name: "Front");
    }

    protected override float Seconds => 1.05f;
    protected override float Outro => 0.3f;

    protected override void Draw(float t)
    {
        Steady();
        // Gắn ở ngực thì hạ về mặt đất.
        float ground = Root.IsInsideTree() && Root.GetParent() is Node3D p && p is BoneAttachment3D ? -1.1f : 0;
        var at = Vector3.Up * ground;
        float k = Sat(t / 0.55f), open = 1 - MathF.Pow(1 - k, 3), r = 0.8f + (_reach - 0.8f) * open;
        _bell.Emit(new Transform3D(Basis.FromScale(new Vector3(r, 1.2f + 1.3f * open, r)), at), new Color(Seed % 7 * 0.13f, 0.4f * (1 - Smooth((t - 0.2f) / 0.6f)), 0.75f * k, 0));
        for (int i = 0; i < 3; i++)
            Arc(_arcs, at + Vector3.Up * (0.2f + 0.16f * (i % 3)), new Basis(new Vector3(MathF.Cos(i * 2.2f), 0, MathF.Sin(i * 2.2f)), 0.05f), i * 2.094f + Seed % 6, 0.75f + 0.25f * (i % 3), r * (0.93f + 0.03f * (i % 3)), 0.3f, 0.8f * (1 - Smooth((t - 0.25f) / 0.5f)), 0.25f + 0.6f * k, i * 0.19f);
    }
}

/// <summary>
/// Tẩy Tủy Kinh: hộ pháp tôn giả áo đỏ đứng sau lưng, kinh văn chữ Vạn xoay thành hai tầng, tầng ngoài ở mép vùng 9,375 m, đài sen vàng.
/// </summary>
public sealed class MarrowSutraPreset : DharmaPreset
{
    private const float Reach = 9.375f;
    private readonly RelicPuppet _guard;
    private readonly SolidBatch _halo, _petals, _scrolls;
    private readonly BillboardBatch _van;
    private readonly OmniLight3D? _light;

    public MarrowSutraPreset()
    {
        _guard = Puppet("TLTT_tranphaiphat", new[] { 0, 1 }, new(new("ffc65a"), 1.15f, 0.3f, 0.3f), "Stand");
        _halo = Halos(new("ffb43a"), new("fff5cf"));
        _petals = Plumes(30, SongMeshes.Petal, Dharma.Lotus, "Lotus");
        _scrolls = Qi(3, GoldQi, 0.07f, sweep: true, name: "Scrolls");
        _van = Vans(18);
        _light = AddLight(new("ffd68a"), 11);
        if (_light != null) _light.Position = new Vector3(0, 3, 0);
    }

    protected override float Seconds => 10.6f;
    protected override float Outro => 0.8f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.5f), beat = t < 1 ? 0 : MathF.Exp(-3.5f * (t % 1)), open = Smooth(t / 1.1f) * env;
        _guard.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * (1.45f + 0.03f * beat)), new Vector3(-1.9f, 0.1f + 0.1f * MathF.Sin(t * 1.4f), 0));
        _guard.Pose(t, 0.8f + 0.9f * beat, Smooth(t / 1.0f) * env, t);
        Nimbus.Emit(_halo, new Vector3(-2.8f, 4.6f, 0), (1.9f + 0.12f * beat) * open, 0.1f * t, (0.75f + 0.25f * beat) * env);
        Lotus(_petals, Vector3.Up * 0.04f, 16, 0.1f * t, 1.2f, 2.0f, 0.18f, open, 0.05f + 0.25f * beat);
        Lotus(_petals, Vector3.Up * 0.08f, 14, -0.08f * t, 1.0f, 1.5f, 0.5f, Smooth((t - 0.3f) / 1) * env, 0.1f + 0.25f * beat);
        // Hai tầng kinh văn: tầng sát người và tầng ở mép vùng.
        for (int i = 0; i < 18; i++)
        {
            int ring = i < 6 ? 0 : 2, n = ring == 0 ? 6 : 12, k = i - (ring == 0 ? 0 : 6);
            float r = ring == 0 ? 2.4f : ring == 1 ? 5.2f : Reach * 0.95f, a = k * MathF.Tau / n + t * (ring == 1 ? -0.55f : 0.45f), y = (ring == 0 ? 2.2f : ring == 1 ? 1.5f : 1.1f) + 0.22f * MathF.Sin(t * 1.8f + i * 1.3f);
            float seen = Smooth((t - 0.15f * ring - 0.03f * k) / 0.4f) * env;
            _van.Emit(Radial(a, y, r), (0.62f + 0.16f * ring) * (1 + 0.25f * beat) * Math.Max(0.01f, seen), 1, new Color(i * 0.17f, 0.85f * seen, 0, 0));
        }
        for (int i = 0; i < 3; i++)
        {
            int ring = i % 3;
            Arc(_scrolls, Vector3.Up * (0.6f + 0.5f * ring), new Basis(new Vector3(MathF.Cos(i * 1.9f), 0, MathF.Sin(i * 1.9f)), 0.09f), t * (1.4f - 0.3f * ring) * (ring == 1 ? -1 : 1) + i * 0.9f, 1.6f, ring == 0 ? 2.4f : ring == 1 ? 5.2f : Reach * 0.95f, 0.3f, 0.6f * env, 0.2f, i * 0.12f);
        }
        if (_light != null) _light.LightEnergy = (1.2f + 0.9f * beat) * env;
    }
}

/// <summary>Như Lai hiện pháp thân: đại Phật vàng ngồi đài sen sau lưng, hào quang toả sau đầu, sen nở và Phật quang rọi xuống người xuất chưởng.</summary>
public sealed class TathagataPreset : DharmaPreset
{
    private readonly RelicPuppet _buddha;
    private readonly SolidBatch _halo, _petals, _arcs;
    private readonly BillboardBatch _van;
    private readonly OmniLight3D? _light;

    public TathagataPreset()
    {
        _buddha = Puppet("TLVT_tranphaibuddha", new[] { 0, 1, 2, 3 }, new(new("ffc65a"), 1.15f, 0.42f, 0.55f));
        _halo = Halos(new("ffb43a"), new("fff7d6"));
        _petals = Plumes(26, SongMeshes.Petal, Dharma.Lotus, "Petals");
        _arcs = Qi(2, GoldQi, 0.14f, sweep: true, name: "Aura");
        _van = Vans(1);
        _light = AddLight(new("ffd680"), 13);
        if (_light != null) _light.Position = new Vector3(-0.5f, 4, 0);
    }

    protected override float Seconds => 3.3f;
    protected override float Outro => 0.8f;

    protected override void Draw(float t)
    {
        float env = Envelope(t, 0.3f), shown = Smooth(t / 0.45f) * env, beat = 0.5f + 0.5f * MathF.Sin(t * 33);
        var seat = new Vector3(-3.4f, 0, 0);
        _buddha.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * (0.5f + 0.05f * Smooth(t / 0.6f))), seat + Vector3.Up * (0.12f * MathF.Sin(t * 1.7f)));
        _buddha.Pose(0, 1.0f + 0.35f * beat, shown, t);
        Nimbus.Emit(_halo, seat + new Vector3(-0.8f, 4.3f, 0), 2.8f * shown, 0.12f * t, 0.85f * env);
        _van.Emit(seat + new Vector3(0.7f, 6.1f, 0), 1.5f * Math.Max(0.01f, shown), 1, new Color(0.2f, env, 0, 0));
        for (int i = 0; i < 2; i++)
        {
            float k = (t * 1.1f + i / 2f) % 1;
            Arc(_arcs, Vector3.Up * (0.2f + 1.9f * k), new Basis(new Vector3(MathF.Cos(i * 1.4f), 0, MathF.Sin(i * 1.4f)), 0.13f), t * 6 + i * 2.1f, 2.4f, 1.4f + 0.7f * k, 0.25f, 0.65f * env * MathF.Sin(k * MathF.PI), 0.25f, i * 0.12f);
        }
        Lotus(_petals, Vector3.Up * 0.05f, 14, 0.15f * t, 0.8f, 1.6f, 0.22f, shown, 0.25f);
        Lotus(_petals, Vector3.Up * 0.09f, 12, 0.2f - 0.12f * t, 0.7f, 1.2f, 0.55f, Smooth((t - 0.15f) / 0.6f) * env, 0.35f);
        if (_light != null) _light.LightEnergy = 2 * env;
    }
}

/// <summary>Chưởng Như Lai bay: bàn tay Phật vàng dựng thẳng, chưởng ấn và gió vàng nén trước lòng tay. Bản lớn là chưởng cuối, tay cao 5 m.</summary>
public sealed class TathagataPalmPreset : TravelPreset
{
    protected override float Fleck => 0;
    private readonly bool _great;
    private readonly float _half, _lift, _tall;
    private readonly SolidBatch _palm, _press;
    private readonly OmniLight3D? _light;

    public TathagataPalmPreset(bool great) : base(great ? 0.8f : 0.4f)
    {
        _great = great;
        _half = great ? 4.6875f : 3.125f;
        _tall = great ? 5.2f : 2.3f;
        _lift = great ? 0.2f : 0.35f;
        _palm = Relics(1, Relic.BuddhaPalm, new("ffc24a"), 1.2f, 0.42f, 0.55f, wash: new Color(1f, 0.80f, 0.34f, 0.8f));
        _press = Qi(great ? 3 : 1, new(new("ff9a28"), new("ffcf66"), new("fffbe0")), 0.4f, name: "Pressure");
        if (!great) return;
        _light = AddLight(new("ffcf72"), 11);
        if (_light != null) _light.Position = Vector3.Up * 2.6f;
    }

    protected override void Fly(float t, float gain)
    {
        float born = Smooth(t / 0.16f), done = Since < 0 ? 1 : 1 - Smooth(Since / 0.3f), size = _tall * (0.55f + 0.45f * born), side = _great ? 0 : (Seed % 200 / 100f - 1) * _half * 0.62f;
        _palm.Emit(new Transform3D(new Basis(Vector3.Back, -0.12f).Scaled(Vector3.One * size), new Vector3(0, _lift, side)), new Color(Seed % 9 * 0.1f, 1.25f, Math.Min(born, done), 0));
        int fans = _great ? 3 : 1;
        for (int i = 0; i < fans; i++)
        {
            float u = fans == 1 ? 0 : i / (fans - 1f) * 2 - 1, r = _half * (0.8f + 0.1f * (i % 2));
            Arc(_press, new Vector3(-r * 0.7f, _lift + 0.45f * _tall, side * 0.5f), new Basis(Vector3.Right, u * 1.3f), 0, 1.7f, r, 0.2f, 0.2f * gain, 0.24f + 0.1f * MathF.Sin(t * 12 + i), i * 0.17f);
        }
        if (_light != null) _light.LightEnergy = 2 * gain;
    }
}

/// <summary>
/// Vạn Tướng Thần Công: bóng Bồ Tát ngọc trắng sau lưng, đại liên hoa lam nở dưới chân, tám đoá sen nhỏ bay quanh, vòm Phật quang trong veo che đồng đội.
/// Đài sen theo blocks/prismatic/astralBloom.js của Eteru (SunneV, Apache-2.0).
/// </summary>
public sealed class BodhisattvaLotusPreset : DharmaPreset
{
    private const float Reach = 6.25f;
    private static readonly PlumeLook BlueLotus = new(new("2f78c4"), new("4a97dc"), new("bfe6fb"), new("f4fcff"));
    private readonly RelicPuppet _spirit;
    private readonly SolidBatch _petals, _halo, _scarves;
    private readonly OmniLight3D? _light;

    public BodhisattvaLotusPreset()
    {
        _spirit = Puppet("TLVT_tranphaibuddha", new[] { 0, 1, 2, 3 }, new(new("a9dcff"), 1.3f, 0.3f, 0.2f, new Color(0.72f, 0.90f, 1f, 0.75f), Ghost: true));
        _petals = Plumes(160, SongMeshes.Petal, BlueLotus, "Lotus");
        _halo = Halos(new("6fb8f4"), new("f6fcff"));
        _scarves = Qi(10, new(new("6fb4ea"), new("bfe4fb"), new("ffffff")), 0.08f, sweep: true, name: "Scarves");
        _light = AddLight(new("bfe2ff"), 10);
        if (_light != null) _light.Position = Vector3.Up * 2.5f;
    }

    protected override float Seconds => 7.6f;
    protected override float Outro => 0.8f;

    protected override void Draw(float t)
    {
        Steady();
        float env = Envelope(t, 0.5f), beat = t < 1 ? 0 : MathF.Exp(-3 * (t % 1)), open = Smooth(t / 1.2f) * env;
        var seat = new Vector3(-2.3f, 0.35f + 0.1f * MathF.Sin(t * 1.5f), 0);
        _spirit.Node.Transform = new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.48f), seat);
        _spirit.Pose(0, 0.9f + 0.5f * beat, 0.95f * Smooth(t / 1) * env, t);
        Nimbus.Emit(_halo, seat + new Vector3(-0.6f, 3.6f, 0), 2.3f * open, 0.1f * t, 0.75f * env);
        // Đại liên hoa bốn tầng cánh, tầng ngoài nằm rạp, tầng trong dựng đứng.
        Lotus(_petals, Vector3.Up * 0.03f, 18, 0.05f * t, 2.3f, 3.2f, 0.10f, open, 0.05f + 0.2f * beat);
        Lotus(_petals, Vector3.Up * 0.06f, 16, 0.2f + 0.05f * t, 1.8f, 2.6f, 0.30f, Smooth((t - 0.15f) / 1.2f) * env, 0.08f + 0.2f * beat);
        Lotus(_petals, Vector3.Up * 0.10f, 14, 0.05f * t, 1.4f, 1.9f, 0.58f, Smooth((t - 0.3f) / 1.2f) * env, 0.12f + 0.25f * beat);
        for (int f = 0; f < 8; f++)
        {
            float a = f * MathF.PI / 4 + t * 0.7f, seen = Smooth((t - 0.4f - 0.07f * f) / 0.6f) * env;
            var at = Radial(a, 1.3f + 0.35f * MathF.Sin(t * 1.6f + f), Reach * 0.88f);
            Lotus(_petals, at, 8, t, 0.05f, 0.62f, 0.35f, seen, 0.5f);
            Lotus(_petals, at + Vector3.Up * 0.05f, 6, -t, 0.03f, 0.45f, 0.85f, seen, 0.6f);
        }
        for (int i = 0; i < 10; i++)
            Arc(_scarves, Vector3.Up * (0.7f + 0.35f * (i % 4)), new Basis(new Vector3(MathF.Cos(i * 1.9f), 0, MathF.Sin(i * 1.9f)), 0.14f), t * 1.6f * (i % 2 == 0 ? 1 : -1) + i * 1.3f, 1.9f, 2.2f + 0.42f * i, 0.3f, 0.6f * env, 0.2f, i * 0.12f);
        if (_light != null) _light.LightEnergy = (1.1f + 0.6f * beat) * env;
    }
}

/// <summary>Nhịp độ hoá mỗi giây: cánh sen lam bung ra tới mép vùng gây sát thương, giọt cam lộ sáng lan tiếp tới 12,5 m quanh đồng đội.</summary>
public sealed class LotusBreathPreset : DharmaPreset
{
    private const float Harm = 6.25f, Aid = 12.5f;
    private readonly SolidBatch _petals, _front, _rays;
    private readonly BillboardBatch _haze;
    private readonly SparkBatch _dew;

    public LotusBreathPreset()
    {
        _petals = Plumes(Budget.Count(46), SongMeshes.Petal, new(new("6fb0ea"), new("a5d6f6"), new("f4fcff"), new("ffffff")), "Petals");
        _front = Qi(9, new(new("6fb4ea"), new("bfe4fb"), new("ffffff")), 0.07f, name: "Front");
        _rays = Beams(20, new("7cc4f6"), new("ffffff"));
        _haze = Mist(12, new("a6cbe8"), new("f2fbff"));
        _dew = Dust(90);
    }

    protected override float Seconds => 1.25f;
    protected override float Outro => 0.4f;

    protected override void Draw(float t)
    {
        float k = Sat(t / 0.75f), open = 1 - MathF.Pow(1 - k, 3), fade = 1 - Smooth((t - 0.5f) / 0.7f);
        var rng = new VfxStream(Seed, 441);
        for (int i = 0, n = Budget.Count(46); i < n; i++)
        {
            float s = rng.Next(), a = rng.Next() * MathF.Tau + 0.7f * open, r = 0.6f + (Harm - 0.6f) * open * (0.6f + 0.4f * rng.Next());
            _petals.Emit(Tumble(Radial(a, 0.4f + 1.1f * s * MathF.Sin(k * MathF.PI) + 0.2f, r), 0.32f + 0.28f * s, s, t, 3), new Color(s, fade, 0.5f, 0));
        }
        for (int i = 0; i < 9; i++)
            Arc(_front, Vector3.Up * (0.15f + 0.12f * (i % 3)), Basis.Identity, i * 0.7f + Seed % 6, 0.6f + 0.2f * (i % 3), Harm * open * (0.94f + 0.03f * (i % 3)), 0.3f, 0.7f * fade, 0.2f + 0.6f * k, i * 0.15f);
        Radiate(_rays, Vector3.Up * 0.7f, Harm, 20, t / 0.6f, 0.4f, 0.5f, 21);
        Billow(_haze, 1, Harm, 12, t, 1.1f, 1.6f, 0.25f, 23);
        for (int i = 0, n = Budget.Count(90); i < n; i++)
        {
            float a = rng.Next() * MathF.Tau, r = Aid * MathF.Sqrt(rng.Next()), late = r / Aid * 0.45f, q = Sat((t - late) / 0.7f);
            if (q is <= 0 or >= 1) continue;
            _dew.Emit(Radial(a, 0.2f + 1.7f * q, r), Vector3.Up, 0.026f, 0.13f, i % 3 == 0 ? Colors.White : new Color("a5dcff"), 2 * MathF.Sin(q * MathF.PI));
        }
    }
}
