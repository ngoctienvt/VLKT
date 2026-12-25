using System;
using Godot;
using VLKT.Core;

namespace VLKT.Presentation.Vfx.Native;

/// <summary>Cấu hình một trận bát quái.</summary>
/// <param name="Radius">Mép ngoài của trận, đúng bằng vùng trúng (mét).</param>
/// <param name="Seconds">Độ dài khi bước không ấn định thời gian giữ.</param>
/// <param name="Beat">Nhịp gây sát thương (giây): mỗi nhịp nét trận sáng lên; 0 = không có nhịp.</param>
/// <param name="BlastAt">Giây trận nổ: tám quẻ tách khỏi mặt đất, bung ra mép; âm = không nổ.</param>
/// <param name="From">Cỡ lúc đầu so với Radius khi trận nở ra từ một trận nhỏ hơn đang tắt.</param>
/// <param name="Turn">Góc xoay ban đầu, để khớp với trận mà nó nối tiếp.</param>
public sealed record BaguaSpec(Color Line, Color Fill, float Radius, float Seconds, float Beat = 0, float BlastAt = -1, float From = 1, float Turn = 0);

/// <summary>
/// Trận bát quái dưới chân: thái cực xoay ở tâm, khung tám cạnh và tám quẻ khắc sáng trên đất, bám địa hình.
/// Hình trận là bản sắc của chiêu nên được vẽ rõ; cố ý không kèm hạt hay tia phụ.
/// </summary>
public sealed class BaguaPreset : FormationPreset
{
    /// <summary>Tám quẻ theo vòng Tiên Thiên, mỗi bit một hào (1 = liền). Khớp bảng TRI trong shader.</summary>
    private static readonly int[] Trigrams = { 7, 3, 5, 1, 0, 4, 2, 6 };
    private readonly BaguaSpec _s;
    private readonly MeshInstance3D _disc;
    private readonly ShaderMaterial _mat;
    private readonly SolidBatch? _bars;

    public BaguaPreset(BaguaSpec spec) : base(spec.Radius, spec.Beat > 0 ? spec.Beat : 60, spec.Line)
    {
        _s = spec;
        _mat = new ShaderMaterial { Shader = NativeVfxShaders.Get(Floor), RenderPriority = 0 };
        _mat.SetShaderParameter("line", spec.Line);
        _mat.SetShaderParameter("fill", spec.Fill);
        _mat.SetShaderParameter("radius", spec.Radius);
        _disc = new MeshInstance3D { Name = "Bagua", MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        Root.AddChild(_disc);
        if (spec.BlastAt < 0) return;
        _bars = AddShaded(48, TaiChi.Bar, Bar, "Trigrams", 2);
        _bars.Material.SetShaderParameter("line", spec.Line);
    }

    public override float Life => Hold == 0 ? Math.Min(base.Life, _s.Seconds) : base.Life;

    protected override void OnPlaced() => _disc.Mesh = GroundDisc(1.02f, 0.07f);

    protected override void Draw(float t, float env, int wave, float age, float surge)
    {
        float since = _s.BlastAt < 0 ? -1 : t - _s.BlastAt, gone = _s.Beat > 0 ? 0.12f : 0.45f;
        // Trận theo nhịp tắt nhanh ngay khi hết giờ, nhường chỗ cho trận nổ nở ra từ đúng cỡ đó.
        float end = Life - (_s.Beat > 0 && Hold != 0 ? FormationTimeline.FadeSeconds - gone : 0), gain = Smooth(t / (_s.From < 1 ? 0.05f : 0.18f)) * (1 - Smooth((t - end + gone) / gone));
        float blast = since < 0 ? 0 : 1 - MathF.Exp(-4.5f * since), flash = since < 0 ? 0 : MathF.Exp(-5 * since), turn = _s.Turn + t * 0.35f;
        float grown = Mathf.Lerp(_s.From, 1, since < 0 ? 0 : blast);
        _mat.SetShaderParameter(Interned.Name("gain"), gain);
        _mat.SetShaderParameter(Interned.Name("reach"), _s.From < 1 ? 1.1f : 1.1f * Smooth(t / 0.4f));
        _mat.SetShaderParameter(Interned.Name("grown"), grown);
        _mat.SetShaderParameter(Interned.Name("turn"), turn);
        _mat.SetShaderParameter(Interned.Name("surge"), Math.Max(_s.Beat > 0 ? surge : 0, flash));
        _mat.SetShaderParameter(Interned.Name("wave_at"), since < 0 ? 9f : blast);
        if (_bars == null) return;
        _bars.Clear();
        float seen = since < 0 ? 0 : Smooth(since / 0.08f) * (1 - Smooth((since - 0.35f) / 0.45f)) * gain;
        for (int g = 0; g < 8 && seen > 0.01f; g++)
        {
            // Quẻ tách khỏi nét khắc trên đất, dựng dần lên và lướt ra tới mép vùng.
            float a = g * MathF.PI / 4 + turn, stand = 1.1f * blast;
            var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var side = new Vector3(-o.Z, 0, o.X);
            var climb = (o * MathF.Cos(stand) + Vector3.Up * MathF.Sin(stand)).Normalized();
            var foot = OnGround(a, Radius * grown * Mathf.Lerp(0.6f, 0.86f, blast), 0.12f + 0.35f * blast);
            for (int line = 0; line < 3; line++)
            {
                bool whole = (Trigrams[g] >> line & 1) == 1;
                for (int half = 0; half < (whole ? 1 : 2); half++)
                {
                    float w = Radius * (whole ? 0.30f : 0.13f), off = whole ? 0 : (half * 2 - 1) * Radius * 0.085f;
                    _bars.Emit(new Transform3D(new Basis(side * w, climb * Radius * 0.045f, side.Cross(climb) * 0.05f), foot + climb * (Radius * 0.085f * line) + side * off), new Color(0, seen, 0, 0));
                }
            }
        }
        _bars.Flush();
    }

    protected override float LightEnergy(float t, float surge) => 0.5f + 0.5f * (_s.Beat > 0 ? surge : 0);

    private const string Bar = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_back, depth_draw_never, shadows_disabled;
uniform vec3 line : source_color;
varying float power;
void vertex(){ power = INSTANCE_CUSTOM.g; }
void fragment(){ ALBEDO = mix(line, vec3(1.0), 0.45) * 1.25; ALPHA = 0.92 * power; }";

    private const string Floor = @"
shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform vec3 line : source_color;
uniform vec3 fill : source_color;
uniform float radius = 1.0;
uniform float gain = 0.0;
uniform float reach = 1.0;
uniform float grown = 1.0;
uniform float turn = 0.0;
uniform float surge = 0.0;
uniform float wave_at = 9.0;
varying vec2 at;
const int TRI[8] = { 7, 3, 5, 1, 0, 4, 2, 6 };
" + ElementShaders.Noise + TaiChi.Yang + @"
vec2 spin(vec2 p, float a){ float c = cos(a), s = sin(a); return vec2(c * p.x + s * p.y, c * p.y - s * p.x); }
float stripe(float x, float centre, float half_wide, float soft){ return 1.0 - smoothstep(half_wide, half_wide + soft, abs(x - centre)); }
void vertex(){ at = VERTEX.xz / radius; }
void fragment(){
  vec2 g = at / grown;
  float r = length(g), px = max(fwidth(r), 0.002) * 1.2;
  vec2 p = spin(g, turn);
  float sector = floor(atan(p.y, p.x) / 0.7853982 + 0.5);
  vec2 q = spin(p, sector * 0.7853982);          // q.x: khoảng cách tới cạnh bát giác, q.y: dọc theo cạnh
  int bits = TRI[int(mod(sector, 8.0))];
  float edge = stripe(q.x, 0.900, 0.006, px) + 0.6 * stripe(q.x, 0.868, 0.0015, px) + 0.8 * stripe(q.x, 0.480, 0.003, px);
  float glow = exp(-abs(q.x - 0.900) * 26.0) + 0.5 * exp(-abs(q.x - 0.480) * 30.0);
  float mark = 0.0;
  for (int i = 0; i < 3; i++){
    float bar = stripe(q.x, 0.590 + 0.080 * float(i), 0.015, px) * (1.0 - smoothstep(0.125, 0.125 + px, abs(q.y)));
    if (((bits >> i) & 1) == 0) bar *= smoothstep(0.020, 0.020 + px, abs(q.y));
    mark = max(mark, bar);
  }
  // Quẻ đã bay lên thì nét khắc dưới đất nhạt đi.
  mark *= 1.0 - 0.75 * smoothstep(0.0, 0.5, wave_at) * step(wave_at, 1.5);
  vec2 t2 = spin(g, -turn * 4.0) / 0.31;
  float core = 1.0 - smoothstep(1.0 - px * 3.0, 1.0, length(t2)), y = yang(t2, px * 2.0);
  float inside = 1.0 - smoothstep(0.90, 0.90 + px, q.x);
  float wash = fbm(g * 3.0 + turn) * 0.5 + 0.5;
  float shock = exp(-pow((q.x - wave_at * 0.92) * 9.0, 2.0)) * surge * step(wave_at, 1.5);
  float strokes = clamp(max(edge, mark), 0.0, 1.0);
  vec3 col = fill * (0.75 + 0.5 * wash);
  // Nền trong ở giữa, chỉ đậm dần về nét viền nên vẫn thấy đất.
  float alpha = inside * (0.07 + 0.10 * wash * r) + 0.30 * glow * (1.0 + surge);
  col = mix(col, line, clamp(glow, 0.0, 1.0) * 0.8);
  col = mix(col, line * (1.05 + 0.6 * surge), strokes);
  alpha = max(alpha, strokes * 0.90);
  col = mix(col, mix(vec3(0.02, 0.025, 0.04), vec3(0.96, 0.98, 1.0), y), core);
  alpha = mix(alpha, mix(0.62, 0.86, y), core);
  col = mix(col, mix(line, vec3(1.0), 0.5) * 1.3, shock * 0.8);
  alpha = max(alpha, shock * 0.45 * inside);
  ALBEDO = col;
  ALPHA = clamp(alpha * gain * (1.0 - smoothstep(reach - 0.06, reach, r * 0.94)), 0.0, 1.0);
}";
}

/// <summary>Ấn thái cực nhỏ lướt đi, một dải khí mềm theo sau: tám ấn toả ra tám hướng của Bát Quái Kiếm Khí.</summary>
public sealed class TaiChiSealFlightPreset : TravelPreset
{
    private readonly SolidBatch _disc, _tail;

    public TaiChiSealFlightPreset(Color tail) : base(0.3f)
    {
        _disc = Shaded(1, TaiChi.Disc, TaiChi.Solid, "TaiChi", 0);
        _tail = Tails(1, tail, Colors.White);
    }

    protected override void Fly(float t, float gain)
    {
        var at = Vector3.Up * 0.7f;
        Trail(_tail, at + Vector3.Right * 0.2f, Vector3.Right, Math.Min(Travelled + 0.3f, 3.2f), 1.1f, 0.55f * gain);
        _disc.Emit(new Transform3D((new Basis(Vector3.Back, 0.35f) * new Basis(Vector3.Up, t * 8)).Scaled(Vector3.One * 0.8f * Smooth(t / 0.12f)), at), new Color(0.3f, 0.8f, gain, 0));
    }
}
