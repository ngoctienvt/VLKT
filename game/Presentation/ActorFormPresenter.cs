using System.Collections.Generic;
using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Hiển thị trạng thái biến thân của nhân vật (Vô Cực Phong Lôi): nâng model lên độ cao bay và thay clip đứng/chạy
/// bằng clip "Alternate" cho tới khi hết thời gian hoặc host báo kết thúc.
/// Cũng dựng dáng bay Khinh Công: cung nhảy, ngả người, nhún lúc bật, khuỵu lúc tiếp đất và vệt gió.
/// </summary>
public sealed class ActorFormPresenter
{
    private sealed class Form
    {
        public double Remaining;
        public float Height;
        public string Anim = "";
    }

    private sealed class Jump
    {
        public double Elapsed, Duration;
        public float PeakHeight;
        public CpuParticles3D? Trail;
        /// <summary>&gt;= 0 khi đã chạm đất và đang khuỵu gối hồi lại.</summary>
        public double LandElapsed = -1;
    }

    /// <summary>Độ cao tâm xoay khi ngả người (ngực), để thân xoay quanh trọng tâm chứ không đổ từ bàn chân.</summary>
    private const float LeanPivotHeight = 0.9f;
    private const double LandRecoverSeconds = 0.2;
    private const float TakeoffPortion = 0.12f;

    private readonly Dictionary<Node3D, Form> _forms = new();
    private readonly Dictionary<Node3D, Jump> _jumps = new();

    public void Begin(Node3D actor, float height, string anim, double seconds)
    {
        _forms[actor] = new Form { Remaining = seconds, Height = height, Anim = anim };
        if (OS.GetEnvironment("VLKT_FXDEBUG") != "") GD.Print($"[FORM] {actor.Name} h={height} anim={anim} s={seconds}");
    }

    /// <summary>
    /// Bắt đầu bay Khinh Công. <paramref name="maxPeak"/> là đỉnh gốc (5m), <paramref name="distance"/> cự li lướt thật,
    /// <paramref name="hostSeconds"/> thời gian lướt của host; dáng bay xem <see cref="KhinhCongJumpArc"/>.
    /// </summary>
    public void BeginJump(Node3D actor, float maxPeak, float distance, double hostSeconds)
    {
        float peak = KhinhCongJumpArc.Peak(maxPeak, distance);
        double seconds = KhinhCongJumpArc.VisualSeconds(hostSeconds);
        if (peak <= 0 || seconds <= 0) return;
        if (_jumps.TryGetValue(actor, out var old) && old.Trail != null) KhinhCongAirTrail.Stop(old.Trail);
        var visual = actor.GetNodeOrNull<Node3D>("ModelRoot");
        _jumps[actor] = new Jump
        {
            Duration = seconds, PeakHeight = peak,
            Trail = visual != null ? KhinhCongAirTrail.Attach(visual) : null
        };
    }

    public void End(Node3D actor)
    {
        if (_forms.TryGetValue(actor, out var f)) f.Remaining = 0;
    }

    /// <summary>Gọi mỗi khung cho từng actor (sau khi đã đặt hướng ModelRoot): độ cao, dáng người và clip của animator.</summary>
    public void Apply(Node3D actor, ActorAnimator? animator, double dt)
    {
        float height = 0;
        string? anim = null;
        if (_forms.TryGetValue(actor, out var f))
        {
            f.Remaining -= dt;
            if (f.Remaining > 0) { height = f.Height; anim = f.Anim; }
            else _forms.Remove(actor);
        }

        var pose = Pose.Rest;
        float? legSpeed = null;
        if (_jumps.TryGetValue(actor, out var j)) pose = StepJump(actor, j, dt, ref legSpeed);
        height += pose.Height;

        if (animator != null)
        {
            animator.LocoOverride = anim;
            animator.AirborneLegSpeed = legSpeed;
        }
        var visual = actor.GetNodeOrNull<Node3D>("ModelRoot");
        if (visual == null) return;
        ApplyPose(visual, height, pose);
    }

    private readonly record struct Pose(float Height, float Lean, float Stretch)
    {
        public static Pose Rest => new(0, 0, 1);
    }

    private Pose StepJump(Node3D actor, Jump j, double dt, ref float? legSpeed)
    {
        if (j.LandElapsed < 0)
        {
            j.Elapsed += dt;
            if (j.Elapsed < j.Duration)
            {
                float u = (float)(j.Elapsed / j.Duration);
                legSpeed = KhinhCongJumpArc.LegSpeed(u);
                // Bật lên: người duỗi dài một chút rồi trở lại.
                float stretch = u < TakeoffPortion ? 1f + 0.08f * Mathf.Sin(Mathf.Pi * u / TakeoffPortion) : 1f;
                return new Pose(j.PeakHeight * KhinhCongJumpArc.HeightFactor(u), KhinhCongJumpArc.LeanRadians(u), stretch);
            }
            j.LandElapsed = 0;
            if (j.Trail != null) { KhinhCongAirTrail.Stop(j.Trail); j.Trail = null; }
        }
        j.LandElapsed += dt;
        if (j.LandElapsed >= LandRecoverSeconds)
        {
            _jumps.Remove(actor);
            return Pose.Rest;
        }
        // Tiếp đất: khuỵu xuống rồi đứng lên lại, thân trở về thẳng.
        float k = (float)(j.LandElapsed / LandRecoverSeconds);
        float squash = Mathf.Sin(Mathf.Pi * k);
        return new Pose(0, Mathf.Lerp(KhinhCongJumpArc.LeanRadians(1f), 0f, k), 1f - 0.12f * squash);
    }

    private static void ApplyPose(Node3D visual, float height, Pose pose)
    {
        bool posed = pose.Lean != 0 || pose.Stretch != 1f;
        if (!posed && visual.Rotation.Z == 0 && visual.Scale == Vector3.One && visual.Position.X == 0 && visual.Position.Z == 0)
        {
            if (!Mathf.IsEqualApprox(visual.Position.Y, height))
                visual.Position = new Vector3(0, height, 0);
            return;
        }
        // Model WC3 hướng mặt theo +X cục bộ: ngả về trước là xoay quanh Z âm.
        var rot = new Vector3(0, visual.Rotation.Y, -pose.Lean);
        visual.Rotation = rot;
        float side = 1f / Mathf.Sqrt(Mathf.Max(0.5f, pose.Stretch));
        visual.Scale = new Vector3(side, pose.Stretch, side);
        // Bù vị trí để thân xoay quanh ngực thay vì quanh bàn chân.
        var pivot = new Vector3(0, LeanPivotHeight * pose.Stretch, 0);
        var offset = pivot - Basis.FromEuler(rot) * pivot;
        visual.Position = new Vector3(offset.X, height + offset.Y, offset.Z);
    }
}
