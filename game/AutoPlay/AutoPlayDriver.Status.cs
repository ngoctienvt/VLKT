using VLKT.Core;
using VLKT.Core.AutoPlay;
using VLKT.Net;
using VLKT.UI;

namespace VLKT.AutoPlay;

/// <summary>Vùng nguy hiểm nghe từ trận đánh, tạm dừng, và số liệu của lượt treo máy cho bảng trạng thái.</summary>
public partial class AutoPlayDriver
{
    public AutoRunStats Stats { get; } = new();
#if DEBUG
    /// <summary>Mỗi nhịp tốn bao nhiêu mili giây với bao nhiêu quái trong tầm, để bài chạy thử đo.</summary>
    public System.Collections.Generic.List<(double Ms, int Mobs)> TickCost { get; } = new();
#endif
    public bool Paused { get; private set; }

    public void TogglePause()
    {
        Paused = !Paused;
        State.Pull.Cancel();
        State.WasMovingTowardTarget = false;
    }

    public bool PullOn => AutoPullRules.Enabled(Config);

    public void SetPull(bool on)
    {
        AutoPullRules.Switch(Config, State.Pull, on);
        State.WasMovingTowardTarget = false;
        SaveConfig();
    }

    /// <summary>Việc đang làm, một dòng, để hiện cạnh bảng nhiệm vụ.</summary>
    public string ActivityText()
    {
        if (Paused) return "Đang tạm dừng";
        if (NowSeconds - _lastManualInputSeconds < AutoTaskRules.ManualGrace(Config) && ActiveTask != AutoTaskKind.Stay) return "Nhường bạn điều khiển";
        if (State.Pull.Gathering > 0) return $"Gom {State.Pull.Gathering} con";
        return State.Task is { Status.Length: > 0 } task ? task.Status : "Luyện tại chỗ";
    }

    private void HookDangers()
    {
        _main.Net.OnDungeonTelegraph += (shape, cx, cz, sizeX, sizeZ, duration, _, danger) =>
        {
            if (danger) AddDanger(new(shape == "circle", cx, cz, sizeX, sizeZ, NowSeconds + duration));
        };
    }

    /// <summary>Cảnh báo mặt đất của chiêu quái: chỗ nổ đã chốt, còn <c>ScatterImpactDelay</c> giây.</summary>
    private void NoteGroundWarning(HitEventDto hit)
    {
        if (!hit.GroundWarning || _main.ActorInfos.Get("M_" + hit.CasterId) == null) return;   // chiêu của phe mình không hại mình
        if (!_main.Content.Skills.TryGetValue(hit.SkillId, out var skill) || (uint)hit.EffectIndex >= (uint)skill.Effects.Count) return;
        var eff = skill.Effects[hit.EffectIndex];
        AddDanger(new(true, hit.X, hit.Z, eff.Radius, eff.Radius, NowSeconds + eff.ScatterImpactDelay));
    }

    private void AddDanger(DangerZone zone)
    {
        if (Config.Tier == AutoPlayTier.Afk) State.Dangers.Add(zone);
    }

    private void TrackStats(PlayerSession s)
    {
        if (s.AutoPlay.Tier != AutoPlayTier.Afk) return;
        var (level, exp, points) = (s.Entity.Level, s.Entity.Exp, s.Progression.GetPoint("su_mon"));
        if (!Stats.Running) Stats.Start(NowSeconds, level, exp, points);
        Stats.Track(level, exp, points, !s.Entity.IsAlive || s.Death.IsDead, ProgressionState.ExpRequiredForLevel);
    }

    /// <summary>Rời mức Treo máy: báo kết quả cả lượt.</summary>
    private void FinishStats()
    {
        string summary = Stats.Summary(NowSeconds, SuMon.Completed);
        Stats.Stop();
        Paused = false;
        State.Dangers.Clear();
        if (summary.Length == 0) return;
        State.Log.Add(NowSeconds, "Tổng kết", summary, "Dừng");
        ToastService.Show(summary, ToastKind.Info, 8);
    }
}
