using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using VLKT.Core;
using VLKT.Presentation.Vfx.Mdx;

namespace VLKT.Presentation.Vfx;

/// <summary>Bối cảnh một lần thi triển để dựng hiệu ứng: người thi triển, điểm đích và (tuỳ chọn) danh sách vị trí kẻ bị trúng.</summary>
/// <summary>Dir: hướng thi triển host đã tính (Core); thiếu thì lấy từ người thi triển tới điểm đích.</summary>
public sealed record VfxCastContext(Node3D? Caster, Vector3 CasterPos, float CasterScale, Vector3 TargetPos,
    Func<IReadOnlyList<Vector3>>? HitPoints, Vector3? Dir = null, CastGeometry? Geometry = null, Func<double, double, Vector3>? Ground = null);

/// <summary>
/// Chạy chuỗi hiệu ứng của một kỹ năng đúng trình tự map gốc: gồng đứng (model gắn người thi triển + hoạt hoạ Spell),
/// rồi các bước point/ring/scatter/sweep/hit theo thời gian. Mọi hiệu ứng dùng model MDX gốc, không tô màu.
/// </summary>
public sealed class SkillVfxPlayer
{
    private readonly Node3D _host;
    private readonly VfxModelLibrary _lib;
    private readonly Random _rng = new();

    public SkillVfxPlayer(Node3D host, VfxModelLibrary lib) { _host = host; _lib = lib; }

    /// <summary>Có chuỗi hiệu ứng riêng để chạy hay không (không thì dùng cách dựng theo kiểu chiêu).</summary>
    public static bool Handles(SkillDefinition s) => s.Vfx.Steps.Count > 0 || s.Vfx.Channel != null;

    /// <summary>Một lần thi triển đang chờ: model gồng gắn trên người, các bước chờ bùng phát.</summary>
    private sealed class Cast
    {
        public SkillDefinition Skill = null!;
        public VfxCastContext Ctx = null!;
        public MdxEffect? ChannelFx;
        public bool Cancelled, Released;
    }

    private readonly Dictionary<int, Cast> _casts = new();

    /// <summary>
    /// Bắt đầu hiệu ứng một lần thi triển. Chiêu có cổng gồng (<see cref="SkillCastSpec.Gated"/>) chỉ hiện model gồng,
    /// các bước còn lại chờ <see cref="Release"/>; chiêu khác chạy các bước ngay. <paramref name="driveAnimation"/>:
    /// tự phát clip nhân vật (phòng thử, không có host báo AnimState).
    /// </summary>
    public void Begin(int castId, SkillDefinition s, VfxCastContext c, bool driveAnimation = false)
    {
        Interrupt(castId);
        var cast = new Cast { Skill = s, Ctx = c };
        _casts[castId] = cast;
        var spec = s.Cast; var ch = s.Vfx.Channel;
        if (driveAnimation && spec != null && spec.Anim != "") PlayClip(c.Caster, spec.Anim, (float)spec.AnimSpeed);
        bool gated = spec?.Gated ?? false;
        if (ch != null && !string.IsNullOrEmpty(ch.Model))
            cast.ChannelFx = Attach(ch.Model, ch.Attach, gated ? -1f : (float)ch.Seconds, c);
        if (!gated) { RunSteps(cast); Forget(castId, cast, (float)Math.Max(spec?.HoldSeconds ?? 0, ch?.Seconds ?? 0)); }
    }

    /// <summary>Gồng đủ: tắt model gồng (map gốc huỷ ở cuối kênh) và chạy các bước bùng phát.</summary>
    public void Release(int castId, bool driveAnimation = false, CastGeometry? geometry = null)
    {
        if (!_casts.TryGetValue(castId, out var cast) || cast.Released) return;
        if (geometry != null) cast.Ctx = cast.Ctx with { Geometry = geometry };
        cast.Released = true;
        StopChannelFx(cast);
        var spec = cast.Skill.Cast;
        if (driveAnimation && spec != null && spec.EndAnim != "") PlayClip(cast.Ctx.Caster, spec.EndAnim, 1f);
        RunSteps(cast);
        Forget(castId, cast, 0);
    }

    /// <summary>Gồng bị huỷ: bỏ model gồng và mọi bước chưa chạy.</summary>
    public void Interrupt(int castId)
    {
        if (!_casts.TryGetValue(castId, out var cast)) return;
        _casts.Remove(castId);
        if (cast.Released) return;
        cast.Cancelled = true;
        StopChannelFx(cast);
    }

    private static void StopChannelFx(Cast cast)
    {
        var fx = cast.ChannelFx;
        cast.ChannelFx = null;
        if (GodotObject.IsInstanceValid(fx) && !fx!.IsQueuedForDeletion()) fx.Destroy();
    }

    private void Forget(int castId, Cast cast, float after) =>
        After(after + 0.05f, () => { if (_casts.TryGetValue(castId, out var c) && c == cast) _casts.Remove(castId); });

    private void RunSteps(Cast cast)
    {
        // Tâm pulse chỉ xác định lúc host phát HitEventDto.
        foreach (var st in cast.Skill.Vfx.Steps.Where(s => s.Kind is not ("pulse" or "wave")))
            for (int k = 0; k < Math.Max(1, st.Repeat); k++)
            {
                var step = st; int idx = k;
                After((float)(st.At + k * st.Every), () => { if (!cast.Cancelled) Run(step, idx, cast); });
            }
    }

    private void Run(VfxStep st, int index, Cast cast)
    {
        var c = cast.Ctx;
        switch (st.Kind)
        {
            case "attach": Attach(st.Model, st.Anchor, (float)st.Hold, c); break;
            case "point":
                Place(st.Model, Anchor(st, c) + WorldDir(BaseDeg(c)) * (float)st.ForwardOffset + Vector3.Up * (float)st.HeightOffset,
                    st.Scale, st.Face ? BaseDeg(c) : st.Model == "BossCastPoint.mdl" ? 270f : null, (float)st.Hold);
                break;
            case "advance":
                if ((uint)st.EffectIndex >= (uint)cast.Skill.Effects.Count) break;
                var dir = WorldDir(BaseDeg(c));
                var center = SkillHitShapeResolver.WaveCenter(cast.Skill.Effects[st.EffectIndex], index,
                    c.CasterPos.X, c.CasterPos.Z, dir.X, dir.Z);
                Place(st.Model, c.Ground?.Invoke(center.X, center.Z) ?? new Vector3((float)center.X, c.CasterPos.Y, (float)center.Z), st.Scale);
                break;
            case "scatter":
                var points = c.Geometry?.Scatter;
                if (points != null && index < points.Count)
                {
                    var pt = points[index];
                    PlaceScatter(st, c.Ground?.Invoke(pt.X, pt.Z) ?? new Vector3((float)pt.X, c.TargetPos.Y, (float)pt.Z));
                }
                else
                {
                    var offset = st.Square ? new Vector3((float)(_rng.NextDouble() * 2 - 1), 0,
                        (float)(_rng.NextDouble() * 2 - 1)) * (float)st.Radius : Disc((float)st.Radius);
                    PlaceScatter(st, Anchor(st, c) + offset);
                }
                break;
            case "ring": Ring(st, c); break;
            case "sweep": Sweep(st, c, cast.Skill, index); break;
            case "converge": Converge(st, index, c); break;
            case "hit":
                if (c.HitPoints == null) break;
                foreach (var p in c.HitPoints().Take(Math.Max(1, st.Count))) Place(st.Model, p, st.Scale);
                break;
        }
    }

    private void Ring(VfxStep st, VfxCastContext c)
    {
        var centre = Anchor(st, c);
        for (int k = 0; k < st.Count; k++)
        {
            Place(st.Model, centre + WorldDir((float)(st.StartDeg + st.StepDeg * k)) * (float)st.Radius, st.Scale);
        }
        if (!string.IsNullOrEmpty(st.CentreModel)) Place(st.CentreModel, centre, st.Scale);
    }

    private void Sweep(VfxStep st, VfxCastContext c, SkillDefinition skill, int index)
    {
        float baseDeg = BaseDeg(c);
        var from = st.From == "caster" ? c.CasterPos : c.TargetPos;
        var missile = st.From == "caster" && skill.Effects.Count == 1 ? skill.Effects[0] : null;
        if (missile?.RepeatOriginRadius > 0 && c.Geometry?.MissileOrigins is { } origins && index < origins.Count)
        {
            var pt = origins[index];
            from = c.Ground?.Invoke(pt.X, pt.Z) ?? new Vector3((float)pt.X, from.Y, (float)pt.Z);
        }
        double offset = missile?.MissileStartOffset ?? st.ForwardOffset;
        double distance = offset > 0 && missile != null ? Math.Max(0, missile.Length - offset) : st.Distance;
        var angles = st.From == "target" && !st.AnglesRelative && c.Geometry?.Angles is { Count: > 0 } lanes
            ? lanes : st.Angles;
        if (OS.GetEnvironment("VLKT_FXDEBUG") != "") GD.Print($"[PLAYER] sweep {skill.Id} lanes={angles.Count}");
        foreach (var a in angles.Count > 0 ? angles : new List<double> { 0 })
        {
            float deg = (float)a + (st.AnglesRelative ? baseDeg : 0);
            var side = WorldDir(deg + 90f);
            foreach (var off in st.Offsets.Count > 0 ? st.Offsets : new List<double> { 0 })
                Launch(st, from + WorldDir(deg) * (float)offset + side * (float)off, deg, c, st.Scale, st.BranchAngles, distance);
        }
    }

    /// <summary>Đạn hội tụ (map gốc z22): đợt thứ index xuất phát trên vòng Radius quanh điểm đích ở góc StartDeg + StepDeg × index, bay qua tâm.</summary>
    private void Converge(VfxStep st, int index, VfxCastContext c)
    {
        var from = c.TargetPos + WorldDir((float)(st.StartDeg + st.StepDeg * index)) * (float)st.Radius;
        Launch(st, from, DegToward(from, c.TargetPos), c, st.Scale, new List<double>());
    }

    /// <summary>Một đạn lao thẳng; dừng khi hết quãng đường hoặc chạm điểm đích (StopRadius), rồi đặt EndModel và rẽ nhánh.</summary>
    private void Launch(VfxStep st, Vector3 from, float deg, VfxCastContext c, double scale, List<double> branch, double? distance = null)
    {
        from.Y += (float)st.HeightOffset;
        var fx = Spawn(st.Model, from, -1);
        if (OS.GetEnvironment("VLKT_FXDEBUG") != "") GD.Print($"[PLAYER] launch {st.Model} from={from} deg={deg} spawned={fx != null}");
        if (fx == null) return;
        fx.Scale = Vector3.One * (float)scale;
        fx.TimeScale = (float)st.TimeScale;
        var dir = WorldDir(deg);
        fx.Rotation = new Vector3(0, Mathf.DegToRad(deg), 0);
        float dist = (float)(distance ?? st.Distance), dur = dist / Math.Max(0.1f, (float)st.Speed);
        if (st.StopRadius > 0)
        {
            var to = c.TargetPos - from; float along = to.Dot(dir);
            if (along > 0 && (to - dir * along).Length() <= st.StopRadius) { dist = Math.Min(dist, along); dur = dist / Math.Max(0.1f, (float)st.Speed); }
        }
        var end = from + dir * dist;
        var tw = fx.CreateTween();
        tw.TweenProperty(fx, "position", end, dur);
        tw.TweenCallback(Callable.From(() =>
        {
            fx.Destroy();
            if (!string.IsNullOrEmpty(st.EndModel)) Place(st.EndModel, end, 1);
            foreach (var b in branch) Launch(st, end, deg + (float)b, c, st.BranchScale, new List<double>());
        }));
    }

    private Vector3 Anchor(VfxStep st, VfxCastContext c) => st.Anchor == "caster" || st.Anchor == "origin" ? c.CasterPos : c.TargetPos;

    private Vector3 Disc(float r)
    {
        if (r <= 0) return Vector3.Zero;
        float a = (float)(_rng.NextDouble() * Math.PI * 2), d = r * MathF.Sqrt((float)_rng.NextDouble());
        return new Vector3(MathF.Cos(a) * d, 0, MathF.Sin(a) * d);
    }

    /// <summary>
    /// Góc dữ liệu là góc WC3 (độ, ngược chiều kim đồng hồ khi nhìn từ trên, trục y WC3 = −z thế giới), cùng quy ước với Core
    /// (CombatWorld: DirX = cos, DirZ = −sin). Hướng thế giới của góc WC3 a.
    /// </summary>
    private static Vector3 WorldDir(float wc3Deg)
    {
        float r = Mathf.DegToRad(wc3Deg);
        return new Vector3(Mathf.Cos(r), 0, -Mathf.Sin(r));
    }

    /// <summary>Góc WC3 từ a tới b.</summary>
    private static float DegToward(Vector3 a, Vector3 b) => Mathf.RadToDeg(MathF.Atan2(-(b.Z - a.Z), b.X - a.X));

    /// <summary>Góc WC3 của hướng thi triển: ưu tiên hướng host đã tính (chiêu tự thân có điểm đích trùng người thi triển).</summary>
    private static float BaseDeg(VfxCastContext c) =>
        c.Dir is { } d && d.LengthSquared() > 1e-6f ? Mathf.RadToDeg(MathF.Atan2(-d.Z, d.X)) : DegToward(c.CasterPos, c.TargetPos);

    private MdxEffect? Spawn(string model, Vector3 at, float hold)
    {
        if (string.IsNullOrEmpty(model)) return null;
        var fx = _lib.SpawnEffect(model, hold);
        if (fx == null) return null;
        _host.AddChild(fx);
        fx.GlobalPosition = at;
        return fx;
    }

    private void PlaceScatter(VfxStep step, Vector3 landing)
    {
        if (step.FallSeconds <= 0) { Place(step.Model, landing, step.Scale); return; }
        var fx = Spawn(step.Model, landing + Vector3.Up * (float)step.HeightOffset, -1);
        if (fx == null) return;
        fx.Scale = Vector3.One * (float)step.Scale;
        fx.RotationDegrees = new Vector3(90, 270, 0);
        var tween = fx.CreateTween();
        tween.TweenProperty(fx, "global_position", landing, step.FallSeconds);
        tween.TweenCallback(Callable.From(fx.Destroy));
    }

    private void Place(string model, Vector3 at, double scale, float? yawWc3Deg = null, float hold = 0)
    {
        var fx = Spawn(model, at, hold);
        if (fx == null) return;
        if (Math.Abs(scale - 1) > 1e-3) fx.Scale = Vector3.One * (float)scale;
        if (yawWc3Deg is { } y) fx.Rotation = new Vector3(0, Mathf.DegToRad(y), 0);
    }

    /// <summary>Gắn model vào người thi triển tại chest/origin/overhead (xương gần nhất), giữ pha Stand trong hold giây.</summary>
    private MdxEffect? Attach(string model, string anchor, float hold, VfxCastContext c)
    {
        // Actor có thể bị thay khi chuyển phái trong lúc bước VFX đang chờ.
        if (c.Caster != null && !Live(c.Caster)) return null;
        var fx = _lib.SpawnEffect(model, hold);
        if (fx == null) return null;
        // Gắn vào ModelRoot (nếu có) để hiệu ứng ở chân/ngực đi theo cả khi model được nâng lên lúc bay.
        Node3D? body = c.Caster?.GetNodeOrNull<Node3D>("ModelRoot") ?? c.Caster;
        Node parent = c.Caster != null ? (AttachPoint(c.Caster, anchor) ?? body!) : _host;
        parent.AddChild(fx);
        if (OS.GetEnvironment("VLKT_FXDEBUG") != "") GD.Print($"[PLAYER] attach {model} anchor={anchor} parent={parent.Name} caster={c.Caster?.Name}");
        if (parent == body || parent == _host)
        {
            float lift = anchor == "overhead" ? 2.2f : anchor == "chest" ? 1.2f : 0f;
            float inv = c.Caster != null && c.Caster.Scale.X > 0.01f ? 1f / c.Caster.Scale.X : 1f;
            fx.Position = new Vector3(0, lift * c.CasterScale * inv, 0);
            fx.Scale = Vector3.One * inv;
        }
        else if (parent.GetParent() is Node3D) fx.Scale = Vector3.One * (1f / Math.Max(0.01f, c.Caster!.Scale.X));
        return fx;
    }

    public bool AttachHit(VfxStep step, Node3D actor)
    {
        if (!Live(actor)) return false;
        var ctx = new VfxCastContext(actor, actor.GlobalPosition, actor.Scale.X, actor.GlobalPosition, null);
        return Attach(step.Model, step.Anchor, (float)step.Hold, ctx) != null;
    }

    private static bool Live(Node node) => GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion() && node.IsInsideTree();

    private static Node3D? AttachPoint(Node3D caster, string anchor)
    {
        if (anchor == "origin") return null;
        var sk = FindSkeleton(caster);
        if (sk == null) return null;
        string[] want = anchor == "hand left" ? new[] { "lhand", "lefthand", "handleft", "hand_l", "hand.l" }
            : anchor == "hand right" ? new[] { "rhand", "righthand", "handright", "hand_r", "hand.r" }
            : anchor == "overhead" ? new[] { "head" } : new[] { "spine1", "chest", "spine" };
        foreach (var w in want)
            for (int i = 0; i < sk.GetBoneCount(); i++)
                if (sk.GetBoneName(i).Replace(" ", "").ToLowerInvariant().EndsWith(w))
                {
                    var bone = sk.GetBoneName(i);
                    var existing = sk.GetChildren().OfType<BoneAttachment3D>().FirstOrDefault(a => a.BoneName == bone && a.HasMeta("vlkt_fx"));
                    if (existing != null) return existing;
                    var ba = new BoneAttachment3D { BoneName = bone };
                    ba.SetMeta("vlkt_fx", true);
                    sk.AddChild(ba);
                    return ba;
                }
        return null;
    }

    private static Skeleton3D? FindSkeleton(Node n)
    {
        if (n is Skeleton3D s) return s;
        foreach (var c in n.GetChildren()) { var r = FindSkeleton(c); if (r != null) return r; }
        return null;
    }

    /// <summary>Phát đúng clip tên <paramref name="name"/> (không phân biệt hoa thường) với tốc độ gốc.</summary>
    public static void PlayClip(Node3D? actor, string name, float speed)
    {
        if (actor == null || !Live(actor)) return;
        var ap = FindPlayer(actor);
        string? clip = ap?.GetAnimationList().FirstOrDefault(a => string.Equals(a.Trim(), name, StringComparison.OrdinalIgnoreCase))
                       ?? ap?.GetAnimationList().FirstOrDefault(a => a.Contains(name, StringComparison.OrdinalIgnoreCase));
        if (ap == null || clip == null) return;
        ap.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.None;
        ap.SpeedScale = speed;
        ap.Stop();
        ap.Play(clip);
    }

    private static AnimationPlayer? FindPlayer(Node n)
    {
        if (n is AnimationPlayer ap) return ap;
        foreach (var c in n.GetChildren()) { var r = FindPlayer(c); if (r != null) return r; }
        return null;
    }

    private void After(float seconds, Action act)
    {
        if (seconds <= 0.001f) { act(); return; }
        _host.GetTree().CreateTimer(seconds).Timeout += () => { if (Live(_host)) act(); };
    }
}
