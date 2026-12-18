using System.Collections.Generic;
using Godot;

namespace VLKT.Presentation;

/// <summary>
/// Hiển thị trạng thái biến thân của nhân vật (Vô Cực Phong Lôi): nâng model lên độ cao bay và thay clip đứng/chạy
/// bằng clip "Alternate" cho tới khi hết thời gian hoặc host báo kết thúc.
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
    }

    private readonly Dictionary<Node3D, Form> _forms = new();
    private readonly Dictionary<Node3D, Jump> _jumps = new();

    public void Begin(Node3D actor, float height, string anim, double seconds)
    {
        _forms[actor] = new Form { Remaining = seconds, Height = height, Anim = anim };
        if (OS.GetEnvironment("VLKT_FXDEBUG") != "") GD.Print($"[FORM] {actor.Name} h={height} anim={anim} s={seconds}");
    }

    /// <summary>Cung nhảy parabol Khinh Công theo map gốc: height = 4 × peak × u × (1 - u) (1280×u×(1-u) wc3, đỉnh 5m).</summary>
    public void BeginJump(Node3D actor, float peakHeight, double seconds)
    {
        if (peakHeight <= 0 || seconds <= 0) return;
        _jumps[actor] = new Jump { Elapsed = 0, Duration = seconds, PeakHeight = peakHeight };
    }

    public void End(Node3D actor)
    {
        if (_forms.TryGetValue(actor, out var f)) f.Remaining = 0;
    }

    /// <summary>Gọi mỗi khung cho từng actor: đặt độ cao ModelRoot và clip thay thế của animator.</summary>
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
        if (_jumps.TryGetValue(actor, out var j))
        {
            j.Elapsed += dt;
            if (j.Elapsed < j.Duration)
            {
                float u = (float)(j.Elapsed / j.Duration);
                height += 4f * j.PeakHeight * u * (1f - u);
                anim ??= "Walk";
            }
            else _jumps.Remove(actor);
        }
        if (animator != null) animator.LocoOverride = anim;
        var visual = actor.GetNodeOrNull<Node3D>("ModelRoot");
        if (visual != null && !Mathf.IsEqualApprox(visual.Position.Y, height))
            visual.Position = new Vector3(visual.Position.X, height, visual.Position.Z);
    }
}
