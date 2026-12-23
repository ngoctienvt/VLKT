using System;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Phần chung của các hình bất lợi theo loại trạng thái (không gắn với chiêu nào).</summary>
public abstract class AfflictionPreset : BodyPreset
{
    /// <summary>Tỉ lệ so với người cao 2,1 m.</summary>
    protected float K => BodyHeight / 2.1f;
    /// <summary>Bán kính ngoài lớp áo ở độ cao h (0..1): vạt áo và tà choàng của nhân vật xoè rộng hơn thân nhiều.</summary>
    protected float Cloak(float h)
    {
        float k = h < 0.45f ? Mathf.Lerp(0.225f, 0.185f, h / 0.45f) : h < 0.78f ? 0.185f : Mathf.Lerp(0.185f, 0.1f, Sat((h - 0.78f) / 0.22f));
        return Math.Max(Girth(h) + 0.02f, k * BodyHeight);
    }

    /// <summary>Điểm ngoài lớp áo tại góc a, độ cao h (0..1), nhô thêm lift mét.</summary>
    protected Vector3 Over(float a, float h, float lift = 0) => Radial(a, h * BodyHeight, Cloak(h) + lift);

    /// <summary>1 lúc trạng thái vừa phát tác (nhịp độc, làm mới), tắt sau nửa giây.</summary>
    protected float Kick(float t) => t - ProcAt is >= 0 and < 0.5f and var s ? 1 - s / 0.5f : 0;
    /// <summary>1 lúc vừa trúng, tắt dần trong giây đầu.</summary>
    protected static float Onset(float t) => 1 - Smooth(t / 0.9f);

    /// <summary>Hình của một loại bất lợi; null khi loại đó không có hình giữ trên người.</summary>
    public static AfflictionPreset? For(BuffLook look) => look.Motif switch
    {
        BuffMotif.Stun => new StunAfflictionPreset(),
        BuffMotif.Root => new RootAfflictionPreset(),
        BuffMotif.Slow => new FrostAfflictionPreset(),
        BuffMotif.Seal => new SealAfflictionPreset(),
        BuffMotif.Confuse => new ConfuseAfflictionPreset(),
        BuffMotif.Wounded => new WoundAfflictionPreset(),
        BuffMotif.Poison => new PoisonAfflictionPreset(),
        BuffMotif.Burn => new BurnAfflictionPreset(look),
        BuffMotif.Sunder => new SunderAfflictionPreset(),
        BuffMotif.Weaken => new WeakenAfflictionPreset(),
        BuffMotif.Curse => new CurseAfflictionPreset(),
        _ => null,
    };

    /// <summary>Hiệu ứng bám trên người mang, giữ tới khi bị huỷ.</summary>
    public static MdxEffect Attach(Node3D actor, AfflictionPreset preset, float holdSeconds = -1f)
    {
        preset.Hold = holdSeconds;
        preset.Fit(actor);
        var root = new Node3D { Name = preset.GetType().Name };
        root.AddChild(preset.Root);
        var fx = MdxEffect.Custom(root, holdSeconds, preset.Life, preset.Tick, preset);
        actor.AddChild(fx);
        return fx;
    }
}

/// <summary>Choáng: khí huyết đảo lộn thành phễu khí vàng xoáy trên đầu, đốm khí bị hút vào lòng xoáy.</summary>
public sealed class StunAfflictionPreset : AfflictionPreset
{
    private static PlaneMesh? _sheet;
    private readonly SolidBatch _swirl;
    private readonly SparkBatch _motes;

    public StunAfflictionPreset()
    {
        _swirl = Shaded(1, _sheet ??= new PlaneMesh { Size = new Vector2(2, 2), SubdivideWidth = 18, SubdivideDepth = 18 }, AfflictionShaders.Swirl, "Swirl", 2);
        _motes = Dust(14);
    }

    protected override void DrawBody(float t, float shown)
    {
        float way = (Seed & 1) == 0 ? 1 : -1, r = 0.52f * K * (0.45f + 0.55f * shown) * (1 + 0.35f * Onset(t));
        var at = new Vector3(0, BodyHeight + 0.14f * K, 0);
        var tilt = new Basis(new Vector3(MathF.Cos(t * 1.3f), 0, MathF.Sin(t * 1.3f)), 0.12f);
        _swirl.Emit(new Transform3D(tilt.Scaled(Vector3.One * r), at), new Color(Seed % 97 / 97f, shown, way > 0 ? 1 : 0, 0));
        var rng = new VfxStream(Seed, 1);
        var gold = new Color("f0a020");
        for (int i = 0; i < Amount(12); i++)
        {
            float life = (t * (0.5f + 0.35f * rng.Next()) + rng.Next()) % 1, a = way * (rng.Next() * MathF.Tau + life * 6.5f), rad = r * Mathf.Lerp(1.15f, 0.12f, life);
            var flow = new Vector3(-MathF.Sin(a) * way, -0.35f, MathF.Cos(a) * way);
            _motes.Emit(at + Radial(a, r * (0.5f * (1 - life) + 0.05f), rad), flow, 0.011f * K, 0.055f * K, gold, shown * MathF.Sin(MathF.PI * life) * 1.1f);
        }
    }
}

/// <summary>Tê liệt: xích sắt phóng từ đất, quấn chéo quanh chân và thân rồi giằng chặt; người mang giãy thì xích giật và ánh lên.</summary>
public sealed class RootAfflictionPreset : AfflictionPreset
{
    private static readonly SolidLook Iron = new(new Color("8a857c"), new Color("8a857c"), new Color("ffb04a"), 0.7f, 0.35f, 4f);
    private const float Half = 0.085f;
    private readonly SolidBatch _chain;
    private readonly BillboardBatch _dust;

    public RootAfflictionPreset()
    {
        _chain = Solids(230, ElementMeshes.Link, Iron, "Chains");
        _dust = Mist(7, CorpseLooks.DustTint, CorpseLooks.DustUnder);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 2);
        float grow = Smooth(t / 0.45f) * (1 - Leaving(t));
        float strain = MathF.Pow(MathF.Max(0, MathF.Sin(t * 2.1f)), 8), glint = 0.3f + 0.7f * strain + 1.6f * Onset(t) + Kick(t);
        // Ba vòng xoắn chéo quanh thân, từ cổ chân lên ngực.
        for (int c = 0; c < 2; c++)
        {
            float start = rng.Next() * MathF.Tau, way = c == 0 ? 1 : -1;
            Run(u => Over(start + way * u * 7.4f, Mathf.Lerp(0.07f, 0.64f, u) + 0.02f * MathF.Sin(u * 17), 0.1f * K - 0.03f * strain), 4.4f * K, grow, glint, c * 0.3f);
        }
        // Bốn đầu xích ghì xuống đất.
        for (int i = 0; i < Amount(4); i++)
        {
            float a = MathF.Tau * i / 4 + rng.Next() * 0.7f, h = 0.2f + 0.3f * rng.Next(), reach = Cloak(0) + (0.45f + 0.2f * rng.Next()) * K;
            var ground = Radial(a, -0.03f, reach);
            var knot = Over(a + 0.25f, h, 0.03f * K);
            float sag = 0.06f * K * (1 - strain);
            Run(u => ground.Lerp(knot, u) + Vector3.Down * (sag * 4 * u * (1 - u)), ground.DistanceTo(knot), grow, glint, i * 0.17f);
            float puff = Sat(t / 0.8f);
            if (puff < 1) _dust.Emit(ground + Vector3.Up * (0.08f + 0.12f * puff), (0.2f + 0.45f * puff) * K, 1, new Color(i * 0.21f, 0.55f * (1 - puff), puff, 0));
        }
    }

    /// <summary>Rải mắt xích dọc đường at(0..1) dài length mét, mắt kề nhau xoay vuông góc.</summary>
    private void Run(Func<float, Vector3> at, float length, float grow, float glint, float seed)
    {
        float half = Half * K;
        int n = Math.Max(2, (int)(length / (half * 1.5f)));
        for (int i = 0; i < n; i++)
        {
            float u = (i + 0.5f) / n;
            if (u > grow) break;
            var p = at(u);
            var z = (at(Math.Min(1, u + 0.01f)) - at(Math.Max(0, u - 0.01f))).Normalized();
            var x = z.Cross(Mathf.Abs(z.Y) > 0.94f ? Vector3.Right : Vector3.Up).Normalized().Rotated(z, i % 2 == 0 ? 0.35f : 0.35f + MathF.PI / 2);
            _chain.Emit(new Transform3D(new Basis(x, z.Cross(x), z).Scaled(Vector3.One * half), p), new Color(Mathf.PosMod(seed + u, 1), glint, 1, 0));
        }
    }
}

/// <summary>Làm chậm: băng kết từ bàn chân lên quá gối, sương lạnh bò sát đất, bông tuyết xoay rơi quanh người.</summary>
public sealed class FrostAfflictionPreset : AfflictionPreset
{
    private readonly SolidBatch _ice;
    private readonly BillboardBatch _fog;
    private readonly SparkBatch _snow;

    public FrostAfflictionPreset()
    {
        _ice = Shaded(34, ElementMeshes.Spike, AfflictionShaders.Ice, "Ice", 0);
        _fog = Mist(10, new("a9c9dc"), new("e6f5fc"));
        _snow = Dust(26);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 3);
        for (int i = 0; i < Amount(30); i++)
        {
            // Cụm băng ôm hai ống chân: gốc dưới thấp to, lên cao nhỏ dần.
            float h = MathF.Pow(rng.Next(), 1.7f) * 0.34f, a = i * 2.39996f + rng.Next(), size = (0.56f - 0.95f * h) * (0.6f + 0.6f * rng.Next()) * K, seed = rng.Next();
            float born = Smooth((t - h * 1.6f - seed * 0.12f) / 0.22f) * shown;
            float lean = 0.35f + 0.55f * rng.Next();
            var up = (Vector3.Up + Radial(a, 0, 1) * lean).Normalized();
            var x = up.Cross(Radial(a + MathF.PI / 2, 0, 1)).Normalized();
            float wide = size * 0.62f * born;
            _ice.Emit(new Transform3D(new Basis(x * wide, up * size * born, x.Cross(up) * wide), Over(a, h, (-0.07f + 0.06f * seed) * K)), new Color(seed, 1, 0.8f, 0));
        }
        for (int i = 0; i < Amount(9); i++)
        {
            float life = (t * 0.28f + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 0.15f;
            _fog.Emit(Radial(a, (0.1f + 0.1f * life) * K, Cloak(0) + (0.02f + 0.4f * life) * K), (0.45f + 0.45f * life) * K, 1, new Color(rng.Next(), 0.38f * shown * MathF.Sin(MathF.PI * life), life, 0));
        }
        var white = new Color("bfe4f7");
        for (int i = 0; i < Amount(22); i++)
        {
            float life = (t * (0.22f + 0.12f * rng.Next()) + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 0.8f, spin = t * 2 + rng.Next() * 9;
            var p = Radial(a, BodyHeight * (1.02f - 0.95f * life), Cloak(0.5f) + (0.05f + 0.25f * rng.Next()) * K);
            _snow.Emit(p, new Vector3(MathF.Sin(spin), 0.4f, MathF.Cos(spin)), 0.017f * K, 0.02f * K, white, shown * MathF.Sin(MathF.PI * life) * 0.9f);
        }
    }
}

/// <summary>Phong bế: bốn đạo bùa trấn huyệt lượn quanh ngực, chữ son rực theo nhịp; hai dải khí tím khoá chéo thân, hết hiệu lực thì bùa cháy.</summary>
public sealed class SealAfflictionPreset : AfflictionPreset
{
    private const int Papers = 4;
    private static readonly QiLook Violet = new(new("1c0c33"), new("6a3cab"), new("dcc4ff"));
    private readonly SolidBatch _paper, _bind;
    private readonly BillboardBatch _haze;

    protected override float Outro => 0.8f;

    public SealAfflictionPreset()
    {
        _paper = Shaded(Papers, CorpseKit.Paper, CorpseShaders.Talisman, "Talismans", 1);
        _paper.Material.SetShaderParameter("paper", new Color("c79a3c"));
        _paper.Material.SetShaderParameter("ink", new Color("a80f08"));
        _bind = Qi(4, Violet, 0.24f, sweep: true, name: "Bind");
        _haze = Mist(5, new("2a1740"), new("7a4fb4"));
    }

    protected override void DrawBody(float t, float shown)
    {
        float leave = Leaving(t), lockIn = Smooth(t / 0.5f), pulse = MathF.Pow(0.5f + 0.5f * MathF.Sin(t * 3.2f), 3);
        float ring = Cloak(0.6f) + Mathf.Lerp(0.95f, 0.22f, lockIn) * K;
        for (int i = 0; i < Papers; i++)
        {
            float a = MathF.Tau * i / Papers + t * 0.75f + (1 - lockIn) * 2.5f;
            float y = BodyHeight * (0.62f + 0.05f * MathF.Sin(t * 1.7f + i * 1.9f));
            CorpseKit.Talisman(_paper, Radial(a, y, ring), MathF.PI / 2 - a, 0.52f * K, Sat(t / 0.15f), leave * 0.98f, 0.35f + 1.1f * pulse + Onset(t) + Kick(t), -0.12f);
        }
        for (int i = 0; i < 2; i++)
        {
            var tilt = new Basis(new Vector3(MathF.Cos(i * 2.1f + 0.4f), 0, MathF.Sin(i * 2.1f + 0.4f)), i == 0 ? 0.5f : -0.5f);
            for (int k = 0; k < 2; k++)
                Arc(_bind, new Vector3(0, BodyHeight * 0.58f, 0), tilt, (i == 0 ? 1 : -1) * t * 2.4f + k * MathF.PI, (i == 0 ? 1 : -1) * 1.9f, ring * (0.9f + 0.07f * i), 0.06f * K, 0.62f * shown, leave, i * 0.31f + k * 0.17f);
        }
        var rng = new VfxStream(Seed, 4);
        for (int i = 0; i < Amount(5); i++)
        {
            float life = (t * 0.35f + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 0.5f;
            _haze.Emit(Over(a, 0.3f + 0.4f * life, 0.05f), (0.45f + 0.3f * life) * K, 1, new Color(rng.Next(), 0.42f * shown * MathF.Sin(MathF.PI * life), life, 0));
        }
    }
}

/// <summary>Hỗn loạn: mê hồn điệp chập chờn quanh đầu, phấn hồng rắc xuống, sương mê lởn vởn trước mặt.</summary>
public sealed class ConfuseAfflictionPreset : AfflictionPreset
{
    private static readonly GuLook Dream = new(new("5a1c4a"), new("b0347e"), new("ff8fd6"), new("ee8cc6"), 0.6f, 17f);
    private readonly SolidBatch _moths;
    private readonly BillboardBatch _haze;
    private readonly SparkBatch _powder;

    public ConfuseAfflictionPreset()
    {
        _moths = Insects(6, GuMeshes.Moth, Dream, "Butterflies");
        _haze = Mist(7, new("a14d86"), new("f3b3dc"));
        _powder = Dust(24);
    }

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 5);
        float leave = Leaving(t), head = BodyHeight * 0.95f;
        var pink = new Color("e055a8");
        for (int i = 0; i < Amount(6); i++)
        {
            float ph = rng.Next() * MathF.Tau, w = (0.9f + 0.7f * rng.Next()) * (i % 2 == 0 ? 1 : -1), rad = (0.34f + 0.2f * rng.Next()) * K, wob = rng.Next() * 9;
            Vector3 P(float s)
            {
                float a = ph + s * w + 0.7f * MathF.Sin(s * 1.3f + wob);
                return Radial(a, head + (0.2f * MathF.Sin(s * 1.9f + wob) + 0.08f * MathF.Sin(s * 5.3f)) * K + 0.7f * leave, rad * (1 + 1.2f * leave));
            }
            var at = P(t);
            _moths.Emit(Pose(at, P(t + 0.05f) - at, Vector3.Up + Radial(ph + t, 0, 0.3f), (0.24f + 0.08f * rng.Next()) * K * shown), new Color(rng.Next(), 0.35f + Kick(t), 1, 0));
            for (int k = 0; k < 3; k++)
            {
                // Phấn cánh rơi lại dọc đường vừa bay.
                float age = (t * 1.1f + k / 3f + ph) % 1;
                var p = P(t - age * 0.9f) + Vector3.Down * (0.3f * age * K);
                _powder.Emit(p, Vector3.Up, 0.009f * K, 0.014f * K, pink, shown * (1 - age) * 1.0f);
            }
        }
        for (int i = 0; i < Amount(6); i++)
        {
            float life = (t * 0.3f + rng.Next()) % 1, a = rng.Next() * MathF.Tau + t * 0.6f;
            _haze.Emit(Radial(a, head + (0.12f * life - 0.05f) * K, (0.2f + 0.2f * life) * K), (0.4f + 0.35f * life) * K, 1, new Color(rng.Next(), (0.42f + 0.3f * Onset(t)) * shown * MathF.Sin(MathF.PI * life), life, 0));
        }
    }
}

/// <summary>Đánh ngã, đẩy lùi: bụi đất tung quanh chân và vài viên đá văng; chỉ hiện một lần lúc trúng.</summary>
public sealed class KnockDustPreset : AfflictionPreset
{
    public const float Span = 0.95f;
    private readonly BillboardBatch _dust;
    private readonly SolidBatch _stones;

    public KnockDustPreset()
    {
        _dust = Mist(14, CorpseLooks.DustTint, CorpseLooks.DustUnder);
        _stones = Solids(8, ElementMeshes.Rock, SolidLook.Stone, "Stones");
    }

    public override float Life => Span;

    protected override void DrawBody(float t, float shown)
    {
        var rng = new VfxStream(Seed, 6);
        float u = Sat(t / Span), run = 1 - MathF.Pow(1 - u, 3);
        for (int i = 0; i < Amount(14); i++)
        {
            float a = i * 2.39996f + rng.Next() * 0.5f, far = Cloak(0) + (0.15f + 0.6f * rng.Next()) * run * K;
            _dust.Emit(Radial(a, (0.08f + 0.3f * rng.Next() * run) * K, far), (0.25f + 0.55f * run) * K, 1, new Color(rng.Next(), 0.85f * Smooth(t / 0.05f) * (1 - u), u, 0));
        }
        for (int i = 0; i < Amount(8); i++)
        {
            float a = rng.Next() * MathF.Tau;
            Fling(_stones, Radial(a, 0.05f, Girth(0)), Radial(a, 1.6f + 1.4f * rng.Next(), 0.9f + rng.Next()) * MathF.Sqrt(K), t, (0.04f + 0.04f * rng.Next()) * K, 0, 0, rng.Next());
        }
    }
}
