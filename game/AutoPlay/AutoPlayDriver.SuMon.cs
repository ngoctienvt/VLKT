using Godot;
using VLKT.Core;
using VLKT.Core.AutoPlay;
using VLKT.Net;
using VLKT.UI;

namespace VLKT.AutoPlay;

/// <summary>Việc khi treo máy: bật, tắt, chuyển việc, và nối việc Sư Môn với các nút mà người chơi vẫn bấm.</summary>
public partial class AutoPlayDriver
{
    public SuMonAutoTask SuMon { get; } = new();
    public DaTauAutoTask DaTau { get; private set; } = new();
    private StoryQuestGuide? _guide;

    public AutoTaskKind ActiveTask => AutoTaskRules.Active(Config);
    private bool KeepsThroughDeath => ActiveTask != AutoTaskKind.Stay;

    /// <summary>Bật một việc (kèm mức Treo máy); trả về false kèm thông báo khi chưa đủ điều kiện.</summary>
    public bool StartTask(AutoTaskKind task)
    {
        var s = _main.Net.LocalSession;
        if (s == null) return false;
        if (task == AutoTaskKind.SuMon && SuMonTravel.MasterOf(s.Entity.SectId) == null)
        {
            ToastService.Show("Cần gia nhập môn phái trước khi tự làm Sư Môn.", ToastKind.Warn, 3);
            return false;
        }
        if (task != AutoTaskKind.Follow) EndFollow(s);
        s.AutoPlay.Task = task;
        SuMon.Reset();
        SetTier(AutoPlayTier.Afk, silent: true);
        ToastService.Show(task switch
        {
            AutoTaskKind.DaTau => "Auto: tự làm Dã Tẩu.",
            AutoTaskKind.SuMon => "Auto: tự làm Sư Môn. Bấm chuột phải để tạm điều khiển tay.",
            AutoTaskKind.Follow => $"Auto: theo {_leaderName}.",
            _ => "Auto: Treo máy tại chỗ",
        }, ToastKind.Good, 2.6);
        return true;
    }

    public void StopTask()
    {
        var s = _main.Net.LocalSession;
        if (s == null) return;
        SetTier(AutoPlayTier.Off);
        s.AutoPlay.Task = AutoTaskKind.Stay;
        SaveConfig();
    }

    /// <summary>Gắn đúng việc vào trạng thái Auto và cập nhật dữ liệu nó cần.</summary>
    private void PrepareTask(PlayerSession s)
    {
        if (ActiveTask is AutoTaskKind.DaTau or AutoTaskKind.SuMon && _guide == null && _main.World.WorldSpawns is { } spawns)
            _guide = new StoryQuestGuide(_main.Content, spawns);
        switch (ActiveTask)
        {
            case AutoTaskKind.DaTau:

                var env = _main.Net.BuildRepeatableEnv(s);
                var goal = DaTauGoal.Resolve(env, _main.Content.NpcCatalog);
                var pos = goal.Hunt ? null : _guide?.Nearest(goal.Unit, new Vector2((float)s.Entity.X, (float)s.Entity.Z));
                DaTau.Goal = goal;
                DaTau.Quest = env.State;
                DaTau.HasSpace = env.HasFreeSlot;
                DaTau.AtNpc = pos is { } p && double.Hypot(p.X - s.Entity.X, p.Y - s.Entity.Z) <= SuMonAutoTask.MasterRange;
                State.Task = DaTau;
                break;
            case AutoTaskKind.SuMon:

                (double, double)? master = null;
                if (SuMonTravel.MasterOf(s.Entity.SectId) is { } unit
                    && _guide?.Nearest(unit, new Vector2((float)s.Entity.X, (float)s.Entity.Z)) is { } at) master = (at.X, at.Y);
                SuMon.World = new(s.Progression.Repeatable, master, _main.Net.IsHost ? _main.Net.MobCatalog : _main.Content.Sandbox?.Units);
                State.Task = SuMon;
                break;
            case AutoTaskKind.Follow:
                PrepareFollow();
                break;
            default:
                State.Task = null;
                if (State.Filter.IsTask) State.Filter = AutoTargetFilter.None;
                break;
        }
    }

    private void SendUiAction(AutoIntent intent)
    {
        // Ở host kết quả về ngay trong lúc gọi, ở client về sau; cả hai đều đi qua OnUiActionResult.
        _main.Net.DoUiAction(intent.UiKind, intent.UiArg, intent.UiArg2, intent.UiNumber);
    }

    private void OnTaskActionResult(UiActionResult r)
    {
        OnFollowActionResult(r);
        if (ActiveTask != AutoTaskKind.SuMon) return;
        if (r.Key is "su_mon_go.ok" or "su_mon_go.fail") SuMon.OnGoResult(r.Ok, NowSeconds);
    }

    private void StopWithReason(string reason)
    {
        SetTier(AutoPlayTier.Off, silent: true);
        ToastService.Show(reason, ToastKind.Warn, 8);
        GD.Print($"[Auto] dừng: {reason}");
    }
}
